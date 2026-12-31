using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using TinyAsr.NET.Native;

namespace TinyAsr.NET;

/// <summary>One loaded model shared by independent transcription requests.</summary>
public sealed class TinyAsrEngine : IAsyncDisposable
{
    private readonly ModelHandle model;
    private readonly SemaphoreSlim capacity;
    private readonly Lock gate = new();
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

    /// <summary>Load the local recognizer and required VAD companion. No network access is performed.</summary>
    public static Task<TinyAsrEngine> CreateAsync(TinyAsrOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        var validated = options.Validate();
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var path in new[] { validated.ModelPath, validated.VadModelPath! })
                if (!File.Exists(path))
                    throw new TinyAsrException(TinyAsrError.ModelNotFound, $"Required model file not found: {path}");

            NativeLibraryResolver.EnsureLoaded(validated.NativeLibraryPath);
            var model = ModelHandle.Load(validated.ModelPath, validated.VadModelPath!);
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

    /// <summary>Recognize mono samples in [-1, 1]. Keep the input unchanged until the task completes.</summary>
    public Task<TinyAsrResult> TranscribeAsync(ReadOnlyMemory<float> samples, int sampleRate,
        CancellationToken cancellationToken = default)
    {
        if (samples.IsEmpty || sampleRate is < 8000 or > 192000)
            throw new TinyAsrException(TinyAsrError.InvalidAudio, "Expected nonempty mono audio at 8–192 kHz.");
        var duration = TimeSpan.FromSeconds((double)samples.Length / sampleRate);
        return RunAsync(token => Recognize(sampleRate, duration, converter => converter.Push(samples), token),
            cancellationToken);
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
        using var file = FileHandle.Create(model, Options.Language);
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
                        words.Add(new TinyAsrSegment(word.GetProperty("text").GetString()!,
                            TimeSpan.FromSeconds(word.GetProperty("start").GetDouble()),
                            TimeSpan.FromSeconds(word.GetProperty("end").GetDouble()),
                            word.TryGetProperty("join", out var join) && join.GetBoolean()));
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
        await drained.Task.ConfigureAwait(false);
        model.Dispose();
        capacity.Dispose();
        shutdown.Dispose();
    }
}
