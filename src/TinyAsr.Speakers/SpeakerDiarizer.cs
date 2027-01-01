namespace TinyAsr.NET.Speakers;

/// <summary>Offline, recording-local speaker labels. A diarizer serializes requests and reuses both models.</summary>
public sealed class SpeakerDiarizer : IAsyncDisposable
{
    private readonly SpeakerModel segmentation;
    private readonly SpeakerModel embedding;
    private readonly string[] roots;
    private readonly bool downloadMissingModels;
    private readonly int threads;
    private SpeakerModel? separator;
    private readonly SpeakerSession requests = new();
    private readonly Dictionary<string, TinyAsrEngine> engines = new(StringComparer.OrdinalIgnoreCase);
    private TinyAsrLanguageDetector? detector;

    private SpeakerDiarizer(string[] roots, int threads, bool downloadMissingModels, SpeakerModel segmentation, SpeakerModel embedding)
    {
        this.roots = roots;
        this.downloadMissingModels = downloadMissingModels;
        this.threads = threads;
        this.segmentation = segmentation;
        this.embedding = embedding;
    }

    /// <summary>Use ./models in the current working directory.</summary>
    public static Task<SpeakerDiarizer> CreateAsync(bool downloadMissingModels = false,
        CancellationToken cancellationToken = default) =>
        CreateAsync(TinyAsrOptions.DefaultModelRoot, downloadMissingModels, cancellationToken: cancellationToken);

    public static Task<SpeakerDiarizer> CreateAsync(string modelRoot, int threads = 4,
        CancellationToken cancellationToken = default)
    {
        return CreateAsync([modelRoot], threads, cancellationToken);
    }

    public static Task<SpeakerDiarizer> CreateAsync(string modelRoot, bool downloadMissingModels, int threads = 4,
        CancellationToken cancellationToken = default) =>
        CreateAsync([modelRoot], threads, cancellationToken, downloadMissingModels);

    /// <summary>Find speaker, language and recognition assets across ordered model directories.</summary>
    public static Task<SpeakerDiarizer> CreateAsync(IReadOnlyList<string> modelRoots, int threads = 4,
        CancellationToken cancellationToken = default, bool downloadMissingModels = false)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(threads, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(threads, 256);
        var roots = ModelCatalog.ValidateRoots(modelRoots);
        return Task.Run(async () =>
        {
            var segmentation = await SpeakerModel.OpenAsync(roots, "segmentation", threads, "x", "y",
                [-1, 1, -1], [-1, -1, 7], downloadMissingModels, cancellationToken).ConfigureAwait(false);
            try
            {
                var embedding = await SpeakerModel.OpenAsync(roots, "embedding", threads, "feats", "embs",
                    [-1, -1, 80], [-1, 256], downloadMissingModels, cancellationToken).ConfigureAwait(false);
                return new SpeakerDiarizer(roots, threads, downloadMissingModels, segmentation, embedding);
            }
            catch
            {
                segmentation.Dispose();
                throw;
            }
        }, cancellationToken);
    }

    /// <summary>Set language to auto for TinyLID, a specific code for TinyASR, or null for a timeline only.</summary>
    public async Task<IReadOnlyList<SpeakerTurn>> DiarizeFileAsync(string path, int? speakerCount = null,
        string? language = "auto", CancellationToken cancellationToken = default)
    {
        Validate(path, speakerCount);
        if (language != null) ArgumentException.ThrowIfNullOrWhiteSpace(language);
        if (string.Equals(language, "auto", StringComparison.OrdinalIgnoreCase)) language = "auto";
        return await requests.RunAsync(async token =>
        {
            var (turns, _) = Analyze(path, speakerCount, token);
            if (language == null || turns.Count == 0) return turns;
            var result = await RecognizeAsync(path, turns, language, null, null, token).ConfigureAwait(false);
            return result.Turns;
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Transcribe a recording with automatic speaker counting, language selection and overlap handling.</summary>
    public static async Task<IReadOnlyList<MeetingTurn>> TranscribeMeetingFileAsync(string path,
        bool downloadMissingModels = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        await using var diarizer = await CreateAsync(downloadMissingModels, cancellationToken).ConfigureAwait(false);
        return await diarizer.TranscribeMeetingAsync(path, new() { UseRecordingLanguage = true }, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Combine speaker turns, local overlap separation, language detection and timed text.</summary>
    public Task<IReadOnlyList<MeetingTurn>> TranscribeMeetingAsync(string path, MeetingOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        options ??= new();
        Validate(path, options.SpeakerCount);
        if (options.Language != null) ArgumentException.ThrowIfNullOrWhiteSpace(options.Language);
        var names = options.Names?.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal);
        if (names != null && names.Any(x => string.IsNullOrWhiteSpace(x.Value) || x.Value.Any(char.IsControl)))
            throw new ArgumentException("Provide nonempty, single-line speaker names.", nameof(options));
        return requests.RunAsync<IReadOnlyList<MeetingTurn>>(async token =>
        {
            var (turns, profiles) = Analyze(path, options.SpeakerCount, token);
            if (names != null && names.Keys.Any(key => !turns.Any(t => t.Speaker == key)))
                throw new ArgumentException("A supplied speaker label does not occur in the recording.", nameof(options));
            if (turns.Count == 0) return [];
            separator ??= await SpeakerSeparator.OpenModelAsync(roots, threads, downloadMissingModels, token).ConfigureAwait(false);
            var overlap = new MeetingOverlap(separator, new SpeakerSegmentation(segmentation, embedding), profiles);
            var language = options.Language ?? "auto";
            if (language.Equals("auto", StringComparison.OrdinalIgnoreCase)) language = "auto";
            var result = await RecognizeAsync(path, turns, language, overlap, names, token, options.UseRecordingLanguage)
                .ConfigureAwait(false);
            return result.Meeting;
        }, cancellationToken);
    }

    private static void Validate(string path, int? speakerCount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (speakerCount is < 1 or > 16) throw new ArgumentOutOfRangeException(nameof(speakerCount));
    }

    private (IReadOnlyList<SpeakerTurn>, float[][]) Analyze(string path, int? count, CancellationToken token)
    {
        try
        {
            var analysis = new SpeakerSegmentation(segmentation, embedding).Analyze(path, token);
            var turns = SpeakerTimeline.Build(analysis, count, token, out var profiles);
            return (turns, profiles);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new TinyAsrException(TinyAsrError.InvalidAudio, ex.Message, ex);
        }
    }

    private async Task<(IReadOnlyList<SpeakerTurn> Turns, IReadOnlyList<MeetingTurn> Meeting)> RecognizeAsync(
        string path, IReadOnlyList<SpeakerTurn> turns, string language, MeetingOverlap? overlap,
        IReadOnlyDictionary<string, string>? names, CancellationToken token, bool useRecordingLanguage = false)
    {
        const int rate = SpeakerAudio.Rate;
        const int limit = 30 * rate;
        int context = overlap == null ? 0 : MeetingOverlap.Context;
        if (language == "auto" || overlap != null) detector ??= await TinyAsrLanguageDetector.CreateAsync(roots, cancellationToken: token, downloadMissingModels: downloadMissingModels)
            .ConfigureAwait(false);
        LanguageDecision? recording = null;
        var pieces = new List<SpeakerTurn>();
        foreach (var turn in turns)
        {
            for (var start = turn.Start; start < turn.End; start += TimeSpan.FromSeconds(30))
                pieces.Add(turn with { Start = start, End = Min(turn.End, start + TimeSpan.FromSeconds(30)) });
        }
        var result = new List<SpeakerTurn>();
        var meeting = new List<MeetingTurn>();
        var explicitPath = language == "auto" ? null : await ModelDownloads.ResolveAsync(roots, language, downloadMissingModels, token).ConfigureAwait(false);
        using var audio = new SpeakerAudio(path, token);
        var buffer = new float[limit + 2 * context];
        long position = 0;
        int available = 0;
        var ordered = pieces.OrderBy(x => x.Start).ThenBy(x => x.Speaker).ToArray();
        var active = new List<SpeakerTurn>();
        int next = 0;
        foreach (var turn in ordered)
        {
            token.ThrowIfCancellationRequested();
            long start = Math.Max(0, MeetingOverlap.Frame(turn.Start) - context);
            int length = (int)(MeetingOverlap.Frame(turn.End) - start);
            while (position < start)
            {
                int skip = (int)Math.Min(start - position, limit);
                if (skip < available)
                {
                    buffer.AsSpan(skip, available - skip).CopyTo(buffer);
                    available -= skip;
                }
                else
                {
                    int discard = skip - available;
                    if (audio.Read(buffer.AsSpan(0, discard)) != discard) throw new InvalidDataException("Short audio.");
                    available = 0;
                }
                position += skip;
            }
            int required = length + context;
            if (available < required) available += audio.Read(buffer.AsSpan(available, required - available));
            if (available < length) throw new InvalidDataException("Short audio.");
            ReadOnlyMemory<float> samples = buffer.AsMemory(0, length);
            var source = MeetingAudio.Original;
            if (overlap != null)
            {
                active.RemoveAll(x => x.End <= turn.Start);
                while (next < ordered.Length && ordered[next].Start < turn.End) active.Add(ordered[next++]);
                (samples, source) = overlap.Apply(turn, active, buffer.AsMemory(0, available), position, token);
            }
            var detection = detector != null && (language == "auto" || overlap != null)
                ? await detector.DetectAsync(samples, rate, token).ConfigureAwait(false) : null;
            var selected = detection;
            if (useRecordingLanguage && language == "auto" && detection?.Status == LanguageStatus.Uncertain)
            {
                recording ??= await detector!.DetectFileAsync(path, token).ConfigureAwait(false);
                if (recording.Status == LanguageStatus.Identified ||
                    (recording.Status == LanguageStatus.Unavailable && downloadMissingModels && ModelCatalog.Supports(recording.Language!)))
                    selected = recording;
            }
            var decision = language == "auto"
                ? await detector!.EnsureRecognizerAsync(selected!, token).ConfigureAwait(false)
                : new LanguageDecision(explicitPath == null ? LanguageStatus.Unavailable : LanguageStatus.Identified,
                    language, 1, turn.End - turn.Start, explicitPath);
            TinyAsrResult? transcript = null;
            if (decision.Status == LanguageStatus.Identified)
            {
                var code = decision.Language!;
                if (!engines.TryGetValue(code, out var engine))
                {
                    engine = await TinyAsrEngine.CreateAsync(new() { ModelPath = decision.ModelPath!, Language = code, Threads = 4 }, token)
                        .ConfigureAwait(false);
                    engines.Add(code, engine);
                }
                var local = await engine.TranscribeAsync(samples, rate, token).ConfigureAwait(false);
                transcript = local with { Segments = local.Segments.Select(w => w with
                {
                    Start = w.Start + turn.Start, End = w.End + turn.Start
                }).ToArray() };
            }
            if (overlap == null)
                result.Add(turn with { Decision = language == "auto" || transcript == null ? decision : null, Transcript = transcript });
            else
                meeting.Add(new(turn.Speaker, names?.GetValueOrDefault(turn.Speaker) ?? turn.Speaker,
                    turn.Start, turn.End, decision.Language, language != "auto", detection!.Status, detection.Language,
                    detection.Confidence, source, transcript?.Text, transcript?.Segments ?? [])
                {
                    UsedRecordingLanguage = selected != detection && decision.Status == LanguageStatus.Identified
                });
        }
        return (result.AsReadOnly(), meeting.AsReadOnly());

        static TimeSpan Min(TimeSpan a, TimeSpan b) => a < b ? a : b;
    }

    public ValueTask DisposeAsync() => requests.DisposeAsync(async () =>
    {
        foreach (var engine in engines.Values) await engine.DisposeAsync().ConfigureAwait(false);
        if (detector != null) await detector.DisposeAsync().ConfigureAwait(false);
        separator?.Dispose();
        embedding.Dispose();
        segmentation.Dispose();
    });
}
