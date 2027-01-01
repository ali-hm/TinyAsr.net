using System.Collections.Concurrent;
using TinyAsr.NET.Native;

namespace TinyAsr.NET;

public enum LanguageStatus { Identified, NoSpeech, Uncertain, Unavailable }

public sealed record LanguageDecision(LanguageStatus Status, string? Language, float Confidence,
    TimeSpan AnalyzedDuration, string? ModelPath);

public sealed record LanguageInterval(TimeSpan Start, TimeSpan End, LanguageDecision Decision,
    TinyAsrResult? Transcript);

/// <summary>Fixed interval length, or adaptive growth from eight seconds to a 40- or 60-second cap.</summary>
public sealed record TinyAsrWindowOptions(int WindowSeconds = 8, bool Adaptive = false, int? MaxWindowSeconds = null)
{
    internal int Limit => Adaptive ? MaxWindowSeconds ?? 40 : WindowSeconds;

    public void Validate()
    {
        if (WindowSeconds is < 1 or > 60)
            throw new ArgumentOutOfRangeException(nameof(WindowSeconds), "Use 1–60 whole seconds.");
        if (Adaptive && WindowSeconds != 8)
            throw new ArgumentException("Adaptive mode starts at eight seconds.");
        if (!Adaptive && MaxWindowSeconds.HasValue)
            throw new ArgumentException("A maximum window requires adaptive mode.");
        if (MaxWindowSeconds is not (null or 40 or 60))
            throw new ArgumentOutOfRangeException(nameof(MaxWindowSeconds), "Use 40 or 60 seconds.");
    }

    internal int NextSeconds(int current) => Math.Min(current + 5, Limit);
}

/// <summary>Opt-in offline detection. A detector owns its VAD and reuses recognizers by language.</summary>
public sealed class TinyAsrLanguageDetector : IAsyncDisposable
{
    private const int Rate = 16000;
    private const int WindowSize = 8 * Rate;
    private const int SpeechLimit = 30 * Rate;
    private readonly string[] roots;
    private readonly bool downloadMissingModels;
    private readonly float threshold;
    private readonly DetectorHandle handle;
    private readonly ConcurrentDictionary<string, string> verifiedPaths = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, TinyAsrEngine> engines = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim creation = new(1, 1);
    private readonly SemaphoreSlim capacity;
    private readonly int threads;
    private readonly int maxRequests;
    private readonly CancellationTokenSource shutdown = new();
    private readonly Lock gate = new();
    private readonly TaskCompletionSource drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int admitted;
    private Task? disposal;

    private TinyAsrLanguageDetector(string[] roots, float threshold, DetectorHandle handle, bool downloadMissingModels,
        int threads, int maxRequests)
    {
        this.roots = roots;
        this.downloadMissingModels = downloadMissingModels;
        this.threshold = threshold;
        this.threads = threads;
        this.maxRequests = maxRequests;
        capacity = new(maxRequests, maxRequests);
        this.handle = handle;
    }

    /// <summary>Use ./models in the current working directory.</summary>
    public static Task<TinyAsrLanguageDetector> CreateAsync(bool downloadMissingModels = false,
        CancellationToken cancellationToken = default) =>
        CreateAsync(TinyAsrOptions.DefaultModelRoot, downloadMissingModels, cancellationToken: cancellationToken);

    public static Task<TinyAsrLanguageDetector> CreateAsync(string modelRoot, float threshold = 0.60f,
        CancellationToken cancellationToken = default)
    {
        return CreateAsync([modelRoot], threshold, cancellationToken);
    }

    public static Task<TinyAsrLanguageDetector> CreateAsync(string modelRoot, bool downloadMissingModels,
        float threshold = 0.60f, CancellationToken cancellationToken = default) =>
        CreateAsync([modelRoot], threshold, cancellationToken, downloadMissingModels);

    /// <summary>Search ordered directories for the detector and language packs independently.</summary>
    public static Task<TinyAsrLanguageDetector> CreateAsync(IReadOnlyList<string> modelRoots, float threshold = 0.60f,
        CancellationToken cancellationToken = default, bool downloadMissingModels = false)
    {
        if (!float.IsFinite(threshold) || threshold is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(threshold));
        var roots = ModelCatalog.ValidateRoots(modelRoots);
        return OpenAsync(roots, threshold, downloadMissingModels, 4, 2, cancellationToken);
    }

    /// <summary>Configure automatic transcription, including the thread count used by cached recognizers.</summary>
    public static Task<TinyAsrLanguageDetector> CreateForTranscriptionAsync(TinyAsrOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        var settings = options.Validate();
        if (settings.Language != "auto") throw new ArgumentException("Expected automatic language selection.");
        NativeLibraryResolver.EnsureLoaded(settings.NativeLibraryPath);
        return OpenAsync(settings, cancellationToken);
    }

    internal static Task<TinyAsrLanguageDetector> OpenAsync(TinyAsrOptions options, CancellationToken token) =>
        OpenAsync(options.ModelRoots!.ToArray(), 0.60f, options.DownloadMissingModels,
            options.Threads, options.MaximumConcurrentRequests, token);

    private static Task<TinyAsrLanguageDetector> OpenAsync(string[] roots, float threshold, bool downloadMissingModels,
        int threads, int maxRequests, CancellationToken cancellationToken)
    {
        return Task.Run(async () =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            DetectorHandle detector;
            try { detector = LoadDetector(roots, cancellationToken); }
            catch (TinyAsrException ex) when (downloadMissingModels && ex.Error == TinyAsrError.ModelNotFound)
            {
                var path = await ModelDownloads.Installer().InstallDetectorAsync(roots[0], cancellationToken)
                    .ConfigureAwait(false);
                detector = DetectorHandle.Load(Path.GetDirectoryName(path)!);
            }
            if (cancellationToken.IsCancellationRequested)
            {
                detector.Dispose();
                cancellationToken.ThrowIfCancellationRequested();
            }
            return new TinyAsrLanguageDetector(roots, threshold, detector, downloadMissingModels, threads, maxRequests);
        }, cancellationToken);
    }

    private static DetectorHandle LoadDetector(string[] roots, CancellationToken token)
    {
        TinyAsrException? invalid = null;
        foreach (var root in roots)
        {
            foreach (var directory in new[] { Path.Combine(root, "lid"), root })
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    var folder = ModelCatalog.ActiveDirectory(directory);
                    if (File.Exists(Path.Combine(folder, "tinylid.bin"))) return DetectorHandle.Load(folder);
                }
                catch (TinyAsrException ex) when (ex.Error is TinyAsrError.ModelNotFound or TinyAsrError.InvalidModel)
                {
                    if (ex.Error == TinyAsrError.InvalidModel) invalid = ex;
                }
            }
        }
        throw invalid ?? new TinyAsrException(TinyAsrError.ModelNotFound,
            "No TinyLID and Silero VAD pair in the supplied directories.");
    }

    public Task<LanguageDecision> DetectAsync(ReadOnlyMemory<float> samples, int sampleRate,
        CancellationToken cancellationToken = default)
    {
        if (samples.IsEmpty) throw new TinyAsrException(TinyAsrError.InvalidAudio, "Expected nonempty audio.");
        return RunAsync(token => Task.FromResult(Identify(Windows([samples], sampleRate, token), token)), cancellationToken);
    }

    public Task<LanguageDecision> DetectFileAsync(string path, CancellationToken cancellationToken = default) =>
        RunAsync(token => Task.FromResult(Identify(FileWindows(path, token), token)), cancellationToken);

    internal Task<TinyAsrResult> TranscribeAsync(ReadOnlyMemory<float> samples, int sampleRate, CancellationToken token) =>
        RunAsync(async ct =>
        {
            var decision = Identify(Windows([samples], sampleRate, ct), ct);
            decision = await EnsureRecognizerAsync(decision, ct).ConfigureAwait(false);
            var engine = await ResolveEngineAsync(decision, ct).ConfigureAwait(false);
            if (engine == null) throw RecognitionError(decision);
            return await engine.TranscribeAsync(samples, sampleRate, ct).ConfigureAwait(false);
        }, token);

    internal static TinyAsrException RecognitionError(LanguageDecision decision) => decision.Status switch
    {
        LanguageStatus.NoSpeech => new(TinyAsrError.NoSpeech, "No speech was detected."),
        LanguageStatus.Uncertain => new(TinyAsrError.LanguageUncertain, "Language uncertain. Specify a known language."),
        LanguageStatus.Unavailable when !ModelCatalog.Supports(decision.Language!) =>
            new(TinyAsrError.UnsupportedLanguage, $"No supported model for '{decision.Language}'."),
        _ => new(TinyAsrError.ModelNotFound, $"No verified model and VAD for '{decision.Language}'.")
    };

    /// <summary>Use one decision for the file or the default eight-second segmented mode.</summary>
    public Task<IReadOnlyList<LanguageInterval>> TranscribeFileAsync(string path, bool segmented = false,
        CancellationToken cancellationToken = default)
    {
        if (segmented) return TranscribeFileAsync(path, new TinyAsrWindowOptions(), cancellationToken);
        return RunAsync<IReadOnlyList<LanguageInterval>>(async token =>
        {
            using var reader = new AudioFileReader(path);
            var decision = Identify(Windows(reader.ReadBlocks(token), reader.SampleRate, token), token);
            decision = await EnsureRecognizerAsync(decision, token).ConfigureAwait(false);
            var engine = await ResolveEngineAsync(decision, token).ConfigureAwait(false);
            var result = engine == null ? null : await engine.TranscribeFileAsync(path, token).ConfigureAwait(false);
            return [new(TimeSpan.Zero, reader.Duration, decision, result)];
        }, cancellationToken);
    }

    /// <summary>Classify successive source intervals without loading recognizers. Transcripts are null.</summary>
    public Task<IReadOnlyList<LanguageInterval>> DetectIntervalsAsync(string path, TinyAsrWindowOptions windows,
        CancellationToken cancellationToken = default) =>
        ProcessIntervalsAsync(path, windows, transcribe: false, cancellationToken);

    /// <summary>Transcribe successive intervals with a fixed or adaptive window policy.</summary>
    public Task<IReadOnlyList<LanguageInterval>> TranscribeFileAsync(string path, TinyAsrWindowOptions windows,
        CancellationToken cancellationToken = default) =>
        ProcessIntervalsAsync(path, windows, transcribe: true, cancellationToken);

    private Task<IReadOnlyList<LanguageInterval>> ProcessIntervalsAsync(string path, TinyAsrWindowOptions windows,
        bool transcribe, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(windows);
        windows.Validate();
        return RunAsync<IReadOnlyList<LanguageInterval>>(async token =>
        {
            var results = new List<LanguageInterval>();
            long position = 0;
            foreach (var (window, detected) in ReadIntervals(path, windows, token))
            {
                var start = TimeSpan.FromSeconds((double)position / Rate);
                position += window.Length;
                var end = TimeSpan.FromSeconds((double)position / Rate);
                var decision = transcribe ? await EnsureRecognizerAsync(detected, token).ConfigureAwait(false) : detected;
                var engine = transcribe ? await ResolveEngineAsync(decision, token).ConfigureAwait(false) : null;
                TinyAsrResult? result = null;
                if (engine != null)
                {
                    var local = await engine.TranscribeAsync(window, Rate, token).ConfigureAwait(false);
                    var words = local.Segments.Select(w => w with { Start = w.Start + start, End = w.End + start });
                    result = local with { Segments = Array.AsReadOnly(words.ToArray()) };
                }
                results.Add(new(start, end, decision, result));
            }
            return results.AsReadOnly();
        }, cancellationToken);
    }

    // Reuse the buffers once the caller finishes each interval. Keep the unconsumed block tail.
    private IEnumerable<(ReadOnlyMemory<float> Audio, LanguageDecision Decision)> ReadIntervals(
        string path, TinyAsrWindowOptions windows, CancellationToken token)
    {
        using var blocks = FileWindows(path, token).GetEnumerator();
        var remaining = ReadOnlyMemory<float>.Empty;
        var audio = new float[windows.Limit * Rate];
        var speech = new float[audio.Length];
        while (true)
        {
            int length = 0;
            int seconds = windows.WindowSeconds;
            LanguageDecision? decision = null;
            while (true)
            {
                int target = seconds * Rate;
                int previous = length;
                while (length < target)
                {
                    token.ThrowIfCancellationRequested();
                    if (remaining.IsEmpty)
                    {
                        if (!blocks.MoveNext()) break;
                        remaining = blocks.Current;
                    }
                    int count = Math.Min(remaining.Length, target - length);
                    remaining[..count].CopyTo(audio.AsMemory(length));
                    remaining = remaining[count..];
                    length += count;
                }
                if (length == 0) yield break;
                if (length == previous) break;
                int found = handle.Speech(audio.AsSpan(0, length), speech);
                decision = Predict(speech.AsSpan(0, found), token);
                if (decision.Status != LanguageStatus.Uncertain || seconds == windows.Limit || length < target)
                    break;
                seconds = windows.NextSeconds(seconds);
            }
            yield return (audio.AsMemory(0, length), decision!);
        }
    }

    internal async Task<LanguageDecision> EnsureRecognizerAsync(LanguageDecision decision, CancellationToken token)
    {
        if (!downloadMissingModels || decision.Status != LanguageStatus.Unavailable) return decision;
        var path = await ModelDownloads.ResolveAsync(roots, decision.Language!, true, token).ConfigureAwait(false);
        if (path == null) return decision;
        verifiedPaths[decision.Language!] = path;
        return decision with { Status = LanguageStatus.Identified, ModelPath = path };
    }

    private async Task<TinyAsrEngine?> ResolveEngineAsync(LanguageDecision decision, CancellationToken token)
    {
        if (decision.Status != LanguageStatus.Identified) return null;
        await creation.WaitAsync(token).ConfigureAwait(false);
        try
        {
            var language = decision.Language!;
            if (engines.TryGetValue(language, out var existing)) return existing;
            var engine = await TinyAsrEngine.CreateAsync(new()
            {
                Language = language, ModelPath = decision.ModelPath!, MaximumConcurrentRequests = maxRequests, Threads = threads
            }, token).ConfigureAwait(false);
            engines.Add(language, engine);
            return engine;
        }
        finally { creation.Release(); }
    }

    private LanguageDecision Identify(IEnumerable<ReadOnlyMemory<float>> windows, CancellationToken token)
    {
        var speech = new float[SpeechLimit];
        var scratch = new float[WindowSize];
        int total = 0;
        foreach (var window in windows)
        {
            token.ThrowIfCancellationRequested();
            int found = handle.Speech(window.Span, scratch);
            int count = Math.Min(found, SpeechLimit - total);
            scratch.AsSpan(0, count).CopyTo(speech.AsSpan(total));
            total += count;
            if (total == SpeechLimit) break;
        }
        return Predict(speech.AsSpan(0, total), token);
    }

    private LanguageDecision Predict(ReadOnlySpan<float> speech, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (speech.IsEmpty) return new(LanguageStatus.NoSpeech, null, 0, TimeSpan.Zero, null);
        var duration = TimeSpan.FromSeconds((double)speech.Length / Rate);
        var (language, confidence) = handle.Predict(speech, token);
        token.ThrowIfCancellationRequested();
        if (language == "nospeech") return new(LanguageStatus.NoSpeech, null, confidence, duration, null);
        if (language == "other" || confidence < threshold)
            return new(LanguageStatus.Uncertain, null, confidence, duration, null);
        if (!verifiedPaths.TryGetValue(language, out var path))
        {
            path = ModelCatalog.VerifiedPack(roots, language);
            if (path != null) verifiedPaths.TryAdd(language, path);
        }
        return new(path == null ? LanguageStatus.Unavailable : LanguageStatus.Identified,
            language, confidence, duration, path);
    }

    internal static IEnumerable<ReadOnlyMemory<float>> FileWindows(string path, CancellationToken token)
    {
        using var reader = new AudioFileReader(path);
        foreach (var block in Windows(reader.ReadBlocks(token), reader.SampleRate, token))
            yield return block;
    }

    // One window plus the converter's bounded blocks. Never retain the complete WAV.
    private static IEnumerable<ReadOnlyMemory<float>> Windows(IEnumerable<ReadOnlyMemory<float>> input,
        int rate, CancellationToken token)
    {
        var pending = new Queue<ReadOnlyMemory<float>>();
        var window = new float[WindowSize];
        int written = 0;
        var converter = new AudioConverter(rate, block =>
        {
            while (!block.IsEmpty)
            {
                int count = Math.Min(block.Length, window.Length - written);
                block[..count].CopyTo(window.AsMemory(written));
                written += count;
                block = block[count..];
                if (written == window.Length)
                {
                    pending.Enqueue(window);
                    window = new float[WindowSize];
                    written = 0;
                }
            }
        });
        foreach (var block in input)
        {
            for (int i = 0; i < block.Length; i += AudioConverter.BlockSize)
            {
                token.ThrowIfCancellationRequested();
                converter.Push(block.Slice(i, Math.Min(AudioConverter.BlockSize, block.Length - i)));
                while (pending.TryDequeue(out var complete)) yield return complete;
            }
        }
        converter.Finish();
        while (pending.TryDequeue(out var complete)) yield return complete;
        if (written != 0) yield return window.AsMemory(0, written);
    }

    private async Task<T> RunAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken token)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposal != null, this);
            admitted++;
        }
        try
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, shutdown.Token);
            await capacity.WaitAsync(linked.Token).ConfigureAwait(false);
            try
            {
                return await Task.Run(() => operation(linked.Token), linked.Token).ConfigureAwait(false);
            }
            finally { capacity.Release(); }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new TinyAsrException(TinyAsrError.InvalidAudio, ex.Message, ex);
        }
        finally
        {
            lock (gate)
            {
                if (--admitted == 0 && disposal != null) drained.TrySetResult();
            }
        }
    }

    public ValueTask DisposeAsync()
    {
        lock (gate)
        {
            if (disposal == null)
            {
                if (admitted == 0) drained.TrySetResult();
                disposal = DisposeCoreAsync();
            }
            return new ValueTask(disposal);
        }
    }

    private async Task DisposeCoreAsync()
    {
        await shutdown.CancelAsync().ConfigureAwait(false);
        await drained.Task.ConfigureAwait(false);
        foreach (var engine in engines.Values) await engine.DisposeAsync().ConfigureAwait(false);
        handle.Dispose();
        creation.Dispose();
        capacity.Dispose();
        shutdown.Dispose();
    }
}
