namespace TinyAsr.NET.Speakers;

/// <summary>Offline, recording-local speaker labels. A diarizer serializes requests and reuses both models.</summary>
public sealed class SpeakerDiarizer : IAsyncDisposable
{
    private readonly SpeakerModel segmentation;
    private readonly SpeakerModel embedding;
    private readonly string root;
    private readonly SemaphoreSlim capacity = new(1, 1);
    private readonly CancellationTokenSource shutdown = new();
    private readonly Lock gate = new();
    private readonly TaskCompletionSource drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Dictionary<string, TinyAsrEngine> engines = new(StringComparer.OrdinalIgnoreCase);
    private TinyAsrLanguageDetector? detector;
    private int admitted;
    private Task? disposal;

    private SpeakerDiarizer(string root, int threads)
    {
        this.root = root;
        segmentation = new SpeakerModel(root, "segmentation", threads, "x", "y", [-1, 1, -1], [-1, -1, 7]);
        try
        {
            embedding = new SpeakerModel(root, "embedding", threads, "feats", "embs", [-1, -1, 80], [-1, 256]);
        }
        catch
        {
            segmentation.Dispose();
            throw;
        }
    }

    public static Task<SpeakerDiarizer> CreateAsync(string modelRoot, int threads = 4,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelRoot);
        ArgumentOutOfRangeException.ThrowIfLessThan(threads, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(threads, 256);
        var root = Path.GetFullPath(modelRoot);
        return Task.Run(() => new SpeakerDiarizer(root, threads), cancellationToken);
    }

    /// <summary>Set language to auto for TinyLID, a specific code for TinyASR, or null for a timeline only.</summary>
    public async Task<IReadOnlyList<SpeakerTurn>> DiarizeFileAsync(string path, int? speakerCount = null,
        string? language = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (speakerCount is < 1 or > 16) throw new ArgumentOutOfRangeException(nameof(speakerCount));
        if (language != null) ArgumentException.ThrowIfNullOrWhiteSpace(language);
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposal != null, this);
            admitted++;
        }
        try
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, shutdown.Token);
            var token = linked.Token;
            await capacity.WaitAsync(token).ConfigureAwait(false);
            try
            {
                return await Task.Run<IReadOnlyList<SpeakerTurn>>(async () =>
                {
                    var analysis = new SpeakerSegmentation(segmentation, embedding).Analyze(path, token);
                    var turns = SpeakerTimeline.Build(analysis, speakerCount, token);
                    return language == null ? turns : await RecognizeAsync(path, turns, language, token).ConfigureAwait(false);
                }, token).ConfigureAwait(false);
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

    private async Task<IReadOnlyList<SpeakerTurn>> RecognizeAsync(string path, IReadOnlyList<SpeakerTurn> turns,
        string language, CancellationToken token)
    {
        const int rate = SpeakerAudio.Rate;
        const int limit = 30 * rate;
        if (language == "auto") detector ??= await TinyAsrLanguageDetector.CreateAsync(root, cancellationToken: token)
            .ConfigureAwait(false);
        var pieces = new List<SpeakerTurn>();
        foreach (var turn in turns)
        {
            for (var start = turn.Start; start < turn.End; start += TimeSpan.FromSeconds(30))
                pieces.Add(turn with { Start = start, End = Min(turn.End, start + TimeSpan.FromSeconds(30)) });
        }
        var result = new List<SpeakerTurn>();
        var explicitPath = language == "auto" ? null : ModelCatalog.VerifiedPack(root, language);
        using var audio = new SpeakerAudio(path, token);
        var buffer = new float[limit];
        long position = 0;
        int available = 0;
        foreach (var turn in pieces.OrderBy(x => x.Start))
        {
            token.ThrowIfCancellationRequested();
            long start = (long)Math.Round(turn.Start.TotalSeconds * rate);
            int length = (int)Math.Round((turn.End - turn.Start).TotalSeconds * rate);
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
            if (available < length) available += audio.Read(buffer.AsSpan(available, length - available));
            if (available < length) throw new InvalidDataException("Short audio.");
            var samples = buffer.AsMemory(0, length);
            var decision = language == "auto"
                ? await detector!.DetectAsync(samples, rate, token).ConfigureAwait(false)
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
            result.Add(turn with { Decision = language == "auto" || transcript == null ? decision : null, Transcript = transcript });
        }
        return result.AsReadOnly();

        static TimeSpan Min(TimeSpan a, TimeSpan b) => a < b ? a : b;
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
        if (detector != null) await detector.DisposeAsync().ConfigureAwait(false);
        embedding.Dispose();
        segmentation.Dispose();
        capacity.Dispose();
        shutdown.Dispose();
    }
}
