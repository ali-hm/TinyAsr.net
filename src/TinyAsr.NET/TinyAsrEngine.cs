using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using TinyAsr.NET.Native;

namespace TinyAsr.NET;

/// <summary>Reusable transcription with a fixed model or automatic language selection.</summary>
public sealed class TinyAsrEngine : IAsyncDisposable
{
    private readonly ModelHandle? model;
    private readonly TinyAsrLanguageDetector? detector;
    private readonly SemaphoreSlim capacity;
    private readonly Lock gate = new();
    private readonly HashSet<TinyAsrStream> streams = [];
    private readonly CancellationTokenSource shutdown = new();
    private readonly TaskCompletionSource drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Task? disposal;
    private int admitted;
    private int active;
    private long submittedSamples;
    private int peakAudioBufferBytes;

    public TinyAsrOptions Options { get; }
    public IReadOnlyList<string> Languages { get; }
    internal int ActiveRequests => Volatile.Read(ref active);
    internal long SubmittedSamples => Interlocked.Read(ref submittedSamples);
    internal int PeakAudioBufferBytes => Volatile.Read(ref peakAudioBufferBytes);

    private TinyAsrEngine(TinyAsrOptions options, ModelHandle model, string[] languages)
    {
        Options = options;
        this.model = model;
        Languages = Array.AsReadOnly(languages);
        capacity = new SemaphoreSlim(options.MaximumConcurrentRequests, options.MaximumConcurrentRequests);
    }

    private TinyAsrEngine(TinyAsrOptions options, TinyAsrLanguageDetector detector)
    {
        Options = options;
        this.detector = detector;
        Languages = Array.AsReadOnly(ModelCatalog.Manifest.Packs.SelectMany(p => p.Languages).Distinct().ToArray());
        capacity = new SemaphoreSlim(options.MaximumConcurrentRequests, options.MaximumConcurrentRequests);
    }

    /// <summary>Detect the language of each recording using ./models without network access.</summary>
    public static Task<TinyAsrEngine> CreateAsync() => CreateAsync(new TinyAsrOptions());

    /// <summary>Load the recognizer and VAD, downloading missing files only when explicitly enabled.</summary>
    public static Task<TinyAsrEngine> CreateAsync(TinyAsrOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        var settings = options.Validate();
        return Task.Run(async () =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (settings.Language == "auto")
            {
                NativeLibraryResolver.EnsureLoaded(settings.NativeLibraryPath);
                var detector = await TinyAsrLanguageDetector.OpenAsync(settings, cancellationToken).ConfigureAwait(false);
                return new TinyAsrEngine(settings, detector);
            }
            var validated = await settings.ResolveModelAsync(cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            var model = ModelHandle.Load(validated.ModelPath, validated.VadModelPath!, validated.NativeLibraryPath);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var languages = model.Languages();
                if (!languages.Contains(validated.Language, StringComparer.OrdinalIgnoreCase))
                    throw new TinyAsrException(TinyAsrError.UnsupportedLanguage,
                        $"Language '{validated.Language}' is unavailable. Choose {string.Join(", ", languages)}.");
                NativeMethods.tinyasr_set_threads(model, (uint)validated.Threads);
                return new TinyAsrEngine(validated, model, languages);
            }
            catch
            {
                model.Dispose();
                throw;
            }
        }, cancellationToken);
    }

    /// <summary>Read a PCM WAV in bounded blocks. Excess requests wait for capacity.</summary>
    public Task<TinyAsrResult> TranscribeFileAsync(string audioFilePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(audioFilePath);
        var path = Path.GetFullPath(audioFilePath);
        if (detector != null) return TranscribeAutomaticallyAsync(path, cancellationToken);
        return RunAsync(token =>
        {
            try
            {
                using var reader = new AudioFileReader(path);
                return Recognize(reader.SampleRate, reader.Duration, converter =>
                {
                    lock (gate)
                        peakAudioBufferBytes = Math.Max(peakAudioBufferBytes, reader.BufferBytes + converter.BufferBytes);
                    reader.Read(converter.Push, token);
                }, token);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new TinyAsrException(TinyAsrError.InvalidAudio, $"Cannot read WAV '{path}'. {ex.Message}", ex);
            }
        }, cancellationToken);
    }

    private async Task<TinyAsrResult> TranscribeAutomaticallyAsync(string path, CancellationToken token)
    {
        var interval = (await detector!.TranscribeFileAsync(path, cancellationToken: token).ConfigureAwait(false)).Single();
        return interval.Transcript ?? throw TinyAsrLanguageDetector.RecognitionError(interval.Decision);
    }

    /// <summary>Recognize mono samples in [-1, 1]. Keep the input unchanged until the task completes.</summary>
    public Task<TinyAsrResult> TranscribeAsync(ReadOnlyMemory<float> samples, int sampleRate,
        CancellationToken cancellationToken = default)
    {
        if (samples.IsEmpty || sampleRate is < 8000 or > 192000)
            throw new TinyAsrException(TinyAsrError.InvalidAudio, "Expected nonempty mono audio at 8–192 kHz.");
        if (detector != null) return detector.TranscribeAsync(samples, sampleRate, cancellationToken);
        var duration = TimeSpan.FromSeconds((double)samples.Length / sampleRate);
        return RunAsync(token => Recognize(sampleRate, duration, converter => converter.Push(samples), token),
            cancellationToken);
    }

    /// <summary>Reserve one request slot for a live session. Dispose the session when finished.</summary>
    public Task<TinyAsrStream> StartStreamingAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            lock (gate)
            {
                ObjectDisposedException.ThrowIf(disposal != null, this);
                cancellationToken.ThrowIfCancellationRequested();
                if (detector != null)
                    throw new InvalidOperationException("Live streaming requires an explicit language before audio starts.");
                if (!capacity.Wait(0))
                    throw new InvalidOperationException("No free session slot. Finish a request or increase the engine limit.");
                try
                {
                    var stream = new TinyAsrStream(this, SessionHandle.Create(model!, Options.Language));
                    streams.Add(stream);
                    Interlocked.Increment(ref active);
                    return stream;
                }
                catch
                {
                    capacity.Release();
                    throw;
                }
            }
        }, cancellationToken);
    }

    internal void CloseStream(TinyAsrStream stream)
    {
        lock (gate)
        {
            if (streams.Remove(stream))
            {
                Interlocked.Decrement(ref active);
                capacity.Release();
            }
        }
    }

    private async Task<TinyAsrResult> RunAsync(Func<CancellationToken, TinyAsrResult> work, CancellationToken token)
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
            Interlocked.Increment(ref active);
            try
            {
                return await Task.Run(() => work(linked.Token), linked.Token).ConfigureAwait(false);
            }
            finally
            {
                Interlocked.Decrement(ref active);
                capacity.Release();
            }
        }
        finally
        {
            lock (gate)
            {
                if (--admitted == 0 && disposal != null)
                    drained.TrySetResult();
            }
        }
    }

    private TinyAsrResult Recognize(int rate, TimeSpan duration, Action<AudioConverter> read, CancellationToken token)
    {
        var clock = Stopwatch.StartNew();
        using var file = FileHandle.Create(model!, Options.Language);
        var words = new List<TinyAsrSegment>();
        var converter = new AudioConverter(rate, Push);
        read(converter);
        converter.Finish();
        token.ThrowIfCancellationRequested();
        NativeMethods.tinyasr_file_finish(file);
        Drain();
        return new TinyAsrResult(TinyAsrResult.ComposeText(words), words.AsReadOnly(),
            Options.Language, clock.Elapsed, duration);

        unsafe void Push(ReadOnlyMemory<float> samples)
        {
            token.ThrowIfCancellationRequested();
            fixed (float* pcm = samples.Span)
                NativeMethods.tinyasr_file_push(file, pcm, (nuint)samples.Length);
            Interlocked.Add(ref submittedSamples, samples.Length);
            Drain();
        }

        void Drain()
        {
            while (true)
            {
                token.ThrowIfCancellationRequested();
                var result = NativeMethods.tinyasr_file_next(file);
                if (result == 0)
                    return;
                var json = Marshal.PtrToStringUTF8(result)!;
                try
                {
                    using var document = JsonDocument.Parse(json);
                    foreach (var word in document.RootElement.EnumerateArray())
                    {
                        words.Add(TinyAsrResult.ReadWord(word));
                    }
                }
                catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException)
                {
                    throw new TinyAsrException(TinyAsrError.TranscriptionFailed, "Invalid native word data.", ex);
                }
            }
        }
    }

    /// <summary>Cancel pending requests and wait for native calls to return before releasing the model.</summary>
    public ValueTask DisposeAsync()
    {
        lock (gate)
        {
            if (disposal == null)
            {
                if (admitted == 0)
                    drained.TrySetResult();
                disposal = DisposeCoreAsync();
            }
            return new ValueTask(disposal);
        }
    }

    private async Task DisposeCoreAsync()
    {
        await shutdown.CancelAsync().ConfigureAwait(false);
        TinyAsrStream[] sessions;
        lock (gate) sessions = streams.ToArray();
        foreach (var session in sessions)
            await session.DisposeAsync().ConfigureAwait(false);
        await drained.Task.ConfigureAwait(false);
        if (detector != null) await detector.DisposeAsync().ConfigureAwait(false);
        model?.Dispose();
        capacity.Dispose();
        shutdown.Dispose();
    }
}
