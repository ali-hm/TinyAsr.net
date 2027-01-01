namespace TinyAsr.NET.Speakers;

public sealed record SeparationOptions(TimeSpan Start = default, TimeSpan? End = null,
    string? Language = "auto", int Speakers = 2);

public sealed record SeparatedTrack(string Path, LanguageDecision? Decision, TinyAsrResult? Transcript);

/// <summary>Track indices are local to the requested interval. They do not identify people.</summary>
public sealed record SeparationResult(TimeSpan Start, TimeSpan End, long Frames, int AmbiguousJoins,
    bool Silent, IReadOnlyList<SeparatedTrack> Tracks);

/// <summary>Separates at most two simultaneous voices using a reusable offline CPU model.</summary>
public sealed class SpeakerSeparator : IAsyncDisposable
{
    private const int Rate = SpeakerAudio.Rate;
    private const int Hop = 2 * Rate;
    internal const int Window = 2 * Hop;
    private readonly SpeakerSession requests = new();
    private readonly SpeakerModel model;
    private readonly string[] roots;
    private readonly bool downloadMissingModels;
    private readonly int threads;
    private TinyAsrLanguageDetector? detector;
    private readonly Dictionary<string, TinyAsrEngine> engines = new(StringComparer.OrdinalIgnoreCase);

    private SpeakerSeparator(string[] roots, int threads, bool downloadMissingModels, SpeakerModel model)
    {
        this.roots = roots;
        this.downloadMissingModels = downloadMissingModels;
        this.threads = threads;
        this.model = model;
    }

    internal static Task<SpeakerModel> OpenModelAsync(string[] roots, int threads, bool download, CancellationToken token) =>
        SpeakerModel.OpenAsync(roots, "separation", threads, "mixture", "sources", [-1, -1], [-1, -1, -1], download, token);

    /// <summary>Use ./models in the current working directory.</summary>
    public static Task<SpeakerSeparator> CreateAsync(bool downloadMissingModels = false,
        CancellationToken cancellationToken = default) =>
        CreateAsync(TinyAsrOptions.DefaultModelRoot, downloadMissingModels, cancellationToken: cancellationToken);

    public static Task<SpeakerSeparator> CreateAsync(string modelRoot, int threads = 4,
        CancellationToken cancellationToken = default)
    {
        return CreateAsync([modelRoot], threads, cancellationToken);
    }

    public static Task<SpeakerSeparator> CreateAsync(string modelRoot, bool downloadMissingModels, int threads = 4,
        CancellationToken cancellationToken = default) =>
        CreateAsync([modelRoot], threads, cancellationToken, downloadMissingModels);

    /// <summary>Find speaker, language and recognition assets across ordered model directories.</summary>
    public static Task<SpeakerSeparator> CreateAsync(IReadOnlyList<string> modelRoots, int threads = 4,
        CancellationToken cancellationToken = default, bool downloadMissingModels = false)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(threads, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(threads, 256);
        var roots = ModelCatalog.ValidateRoots(modelRoots);
        return Task.Run(async () =>
        {
            var model = await OpenModelAsync(roots, threads, downloadMissingModels, cancellationToken).ConfigureAwait(false);
            return new SpeakerSeparator(roots, threads, downloadMissingModels, model);
        }, cancellationToken);
    }

    /// <summary>Publish two WAVs in a new directory. By default use the input stem plus -tracks in the working directory.</summary>
    public Task<SeparationResult> SeparateFileAsync(string path, string? outputDirectory = null,
        SeparationOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        outputDirectory ??= Path.GetFileNameWithoutExtension(path) + "-tracks";
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
        options ??= new();
        if (options.Speakers != 2) throw new ArgumentOutOfRangeException(nameof(options), "Only two sources are supported.");
        if (options.Start < TimeSpan.Zero || options.End <= options.Start)
            throw new ArgumentException("Expected a nonnegative start and an end after the start.");
        if (options.Language != null) ArgumentException.ThrowIfNullOrWhiteSpace(options.Language);
        string destination = Path.TrimEndingDirectorySeparator(Path.GetFullPath(outputDirectory));
        return requests.RunAsync(token => SeparateAsync(path, destination, options, token), cancellationToken);
    }

    private async Task<SeparationResult> SeparateAsync(string path, string destination, SeparationOptions options,
        CancellationToken token)
    {
        if (Directory.Exists(destination) || File.Exists(destination))
            throw new IOException($"Choose a new output directory. {destination} already exists.");
        using var source = new AudioFileReader(path);
        var end = options.End ?? source.Duration;
        if (end > source.Duration || options.Start >= source.Duration)
            throw new ArgumentException("The selected interval exceeds the audio duration.");
        long first = SampleIndex(options.Start);
        long frames = SampleIndex(end) - first;
        if (frames <= 0) throw new ArgumentException("The interval contains no samples.");
        var parent = Path.GetDirectoryName(destination)!;
        Directory.CreateDirectory(parent);
        var stage = Path.Combine(parent, ".separation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        try
        {
            var names = new[] { "track-1.wav", "track-2.wav" };
            int ambiguous;
            bool silent;
            using (var audio = new SpeakerAudio(path, token))
            using (var left = new SeparationWave(Path.Combine(stage, names[0])))
            using (var right = new SeparationWave(Path.Combine(stage, names[1])))
            {
                (ambiguous, silent) = Process(audio, first, frames, left, right, token);
                left.Finish();
                right.Finish();
            }
            var tracks = new List<SeparatedTrack>();
            foreach (var name in names)
            {
                var track = new SeparatedTrack(Path.Combine(destination, name), null, null);
                if (options.Language != null && !silent)
                    track = await RecognizeAsync(track, Path.Combine(stage, name), options.Language, options.Start, token)
                        .ConfigureAwait(false);
                tracks.Add(track);
            }
            token.ThrowIfCancellationRequested();
            Directory.Move(stage, destination);
            return new(options.Start, end, frames, ambiguous, silent, tracks.AsReadOnly());
        }
        catch
        {
            Directory.Delete(stage, recursive: true);
            throw;
        }

        static long SampleIndex(TimeSpan time) => (long)Math.Round(time.TotalSeconds * Rate);
    }

    private (int Ambiguous, bool Silent) Process(SpeakerAudio audio, long first, long frames,
        SeparationWave left, SeparationWave right, CancellationToken token)
    {
        var input = new float[Window];
        while (first > 0)
        {
            int skip = (int)Math.Min(first, Window);
            ReadExactly(input.AsSpan(0, skip));
            first -= skip;
        }
        int valid = (int)Math.Min(Window, frames);
        ReadExactly(input.AsSpan(0, valid));
        Array.Clear(input, valid, Window - valid);
        long remaining = frames;
        float[]? previous = null;
        int ambiguous = 0;
        bool silent = true;
        while (remaining > 0)
        {
            token.ThrowIfCancellationRequested();
            bool quiet = input.AsSpan(0, valid).IndexOfAnyExcept(0f) < 0;
            silent &= quiet;
            var pair = quiet ? new float[Window * 2] : SeparateWindow(model, input, token);
            if (previous != null && SeparationAlignment.Align(previous, pair, Hop)) ambiguous++;
            int count = (int)Math.Min(Hop, remaining);
            left.Write(pair.AsSpan(0, count));
            right.Write(pair.AsSpan(Window, count));
            remaining -= count;
            if (remaining <= Hop)
            {
                left.Write(pair.AsSpan(Hop, (int)remaining));
                right.Write(pair.AsSpan(Window + Hop, (int)remaining));
                break;
            }
            previous = pair;
            input.AsSpan(Hop, Hop).CopyTo(input);
            int next = (int)Math.Min(Hop, remaining - Hop);
            ReadExactly(input.AsSpan(Hop, next));
            valid = Hop + next;
            Array.Clear(input, valid, Window - valid);
        }
        return (ambiguous, silent);

        void ReadExactly(Span<float> samples)
        {
            if (audio.Read(samples) != samples.Length)
                throw new TinyAsrException(TinyAsrError.InvalidAudio, "Unexpected end of converted audio.");
        }
    }

    internal static float[] SeparateWindow(SpeakerModel model, float[] input, CancellationToken token)
    {
        var pair = model.Run(input, [1, Window], token);
        MatchLevel(input, pair);
        return pair;
    }

    // The export has arbitrary output gain. Preserve the relative level of the
    // two estimates and limit their shared peak before converting to PCM16.
    private static void MatchLevel(float[] input, float[] pair)
    {
        double sourceEnergy = 0, outputEnergy = 0;
        float peak = 0;
        for (int i = 0; i < input.Length; i++)
        {
            sourceEnergy += (double)input[i] * input[i];
            float a = pair[i], b = pair[i + input.Length];
            outputEnergy += (double)a * a + (double)b * b;
            peak = Math.Max(peak, Math.Max(Math.Abs(a), Math.Abs(b)));
        }
        if (peak == 0) return;
        var gain = (float)Math.Min(Math.Sqrt(sourceEnergy / outputEnergy), 0.999 / peak);
        for (int i = 0; i < pair.Length; i++) pair[i] *= gain;
    }

    private async Task<SeparatedTrack> RecognizeAsync(SeparatedTrack track, string path, string language,
        TimeSpan offset, CancellationToken token)
    {
        LanguageDecision? decision = null;
        TinyAsrResult? transcript;
        if (language.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            detector ??= await TinyAsrLanguageDetector.CreateAsync(roots, cancellationToken: token, downloadMissingModels: downloadMissingModels).ConfigureAwait(false);
            var interval = (await detector.TranscribeFileAsync(path, cancellationToken: token).ConfigureAwait(false)).Single();
            decision = interval.Decision;
            transcript = interval.Transcript;
        }
        else
        {
            if (!engines.TryGetValue(language, out var engine))
            {
                var modelPath = await ModelDownloads.ResolveAsync(roots, language, downloadMissingModels, token).ConfigureAwait(false)
                    ?? throw new TinyAsrException(TinyAsrError.ModelNotFound, $"No verified pack for {language}.");
                engine = await TinyAsrEngine.CreateAsync(new() { ModelPath = modelPath, Language = language, Threads = threads }, token)
                    .ConfigureAwait(false);
                engines.Add(language, engine);
            }
            transcript = await engine.TranscribeFileAsync(path, token).ConfigureAwait(false);
        }
        if (transcript != null)
            transcript = transcript with { Segments = transcript.Segments.Select(w => w with
            {
                Start = w.Start + offset, End = w.End + offset
            }).ToArray() };
        return track with { Decision = decision, Transcript = transcript };
    }

    public ValueTask DisposeAsync() => requests.DisposeAsync(async () =>
    {
        foreach (var engine in engines.Values) await engine.DisposeAsync().ConfigureAwait(false);
        if (detector != null) await detector.DisposeAsync().ConfigureAwait(false);
        model.Dispose();
    });
}
