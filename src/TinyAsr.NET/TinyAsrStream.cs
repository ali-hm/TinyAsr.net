using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using TinyAsr.NET.Native;

namespace TinyAsr.NET;

/// <summary>A live TinyASR session. Await each operation before sending the next chunk.</summary>
public sealed class TinyAsrStream : IAsyncDisposable
{
    private readonly TinyAsrEngine engine;
    private readonly SessionHandle session;
    private readonly SemaphoreSlim operation = new(1, 1);
    private readonly TinyAsrTranscript transcript = new();
    private readonly Stopwatch processing = new();
    private long samplesReceived;
    private bool closed;

    internal TinyAsrStream(TinyAsrEngine engine, SessionHandle session)
    {
        this.engine = engine;
        this.session = session;
    }

    /// <summary>Feed normalized mono 16 kHz audio. Keep the memory unchanged until completion.</summary>
    public Task<IReadOnlyList<TinyAsrUpdate>> ProcessAudioAsync(ReadOnlyMemory<float> samples,
        int sampleRate = 16000, CancellationToken cancellationToken = default)
    {
        if (sampleRate != AudioConverter.NativeRate || samples.IsEmpty)
            throw new TinyAsrException(TinyAsrError.InvalidAudio, "Expected nonempty mono 16 kHz audio.");
        return ExecuteAsync(() =>
        {
            foreach (var value in samples.Span)
                if (!float.IsFinite(value) || value is < -1 or > 1)
                    throw new TinyAsrException(TinyAsrError.InvalidAudio, "Samples must be finite and within [-1, 1].");

            var updates = new List<TinyAsrUpdate>();
            while (!samples.IsEmpty)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int count = Math.Min(samples.Length, AudioConverter.BlockSize);
                updates.AddRange(ReadEvents(Push(samples[..count])));
                samplesReceived += count;
                samples = samples[count..];
            }
            return (IReadOnlyList<TinyAsrUpdate>)updates.AsReadOnly();
        }, cancellationToken);
    }

    private unsafe nint Push(ReadOnlyMemory<float> samples)
    {
        fixed (float* pcm = samples.Span)
            return NativeMethods.tinyasr_session_push(session, pcm, (nuint)samples.Length);
    }

    /// <summary>Finish once and return the committed transcript and the last batch of events.</summary>
    public Task<TinyAsrResult> StopStreamingAsync(CancellationToken cancellationToken = default) =>
        ExecuteAsync(() =>
        {
            if (samplesReceived == 0)
                throw new InvalidOperationException("Send audio before finishing the session.");
            var updates = ReadEvents(NativeMethods.tinyasr_session_finish(session));
            var words = transcript.FinalWords;
            Close();
            return new TinyAsrResult(TinyAsrResult.ComposeText(words), words, engine.Options.Language,
                processing.Elapsed, TimeSpan.FromSeconds((double)samplesReceived / AudioConverter.NativeRate))
                { FinalUpdates = updates };
        }, cancellationToken);

    private IReadOnlyList<TinyAsrUpdate> ReadEvents(nint borrowed)
    {
        var json = Marshal.PtrToStringUTF8(borrowed)
            ?? throw new TinyAsrException(TinyAsrError.TranscriptionFailed, "Missing streaming response.");
        try
        {
            var updates = TinyAsrUpdate.Parse(json);
            foreach (var update in updates)
                transcript.Apply(update);
            return updates;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new TinyAsrException(TinyAsrError.TranscriptionFailed, "Invalid native streaming data.", ex);
        }
    }

    private async Task<T> ExecuteAsync<T>(Func<T> work, CancellationToken token)
    {
        if (!operation.Wait(0))
            throw new InvalidOperationException("Await the previous session operation first.");
        try
        {
            ObjectDisposedException.ThrowIf(closed, this);
            processing.Start();
            token.ThrowIfCancellationRequested();
            var value = await Task.Run(work, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            return value;
        }
        catch (Exception ex) when (ex is OperationCanceledException or TinyAsrException { Error: TinyAsrError.TranscriptionFailed })
        {
            Close();
            throw;
        }
        finally
        {
            processing.Stop();
            operation.Release();
        }
    }

    private void Close()
    {
        if (closed) return;
        closed = true;
        session.Dispose();
        engine.CloseStream(this);
    }

    public async ValueTask DisposeAsync()
    {
        await operation.WaitAsync().ConfigureAwait(false);
        try { Close(); }
        finally { operation.Release(); }
    }
}
