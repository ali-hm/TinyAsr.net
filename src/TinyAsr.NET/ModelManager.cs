namespace TinyAsr.NET;

/// <summary>Switch an application's active engine while accepted requests finish on their original model.</summary>
public sealed class ModelManager : IAsyncDisposable
{
    private sealed class Selection(TinyAsrEngine engine)
    {
        internal readonly TinyAsrEngine Engine = engine;
        internal readonly TaskCompletionSource Drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal int Requests;
    }

    private readonly Lock gate = new();
    private readonly SemaphoreSlim changes = new(1, 1);
    private Selection? selected;
    private bool disposed;

    public TinyAsrOptions? Current
    {
        get { lock (gate) return selected?.Engine.Options; }
    }

    public async Task SwitchAsync(TinyAsrOptions options, CancellationToken cancellationToken = default)
    {
        await changes.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            var engine = await TinyAsrEngine.CreateAsync(options, cancellationToken).ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested)
            {
                await engine.DisposeAsync().ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
            }
            await ReplaceAsync(new Selection(engine)).ConfigureAwait(false);
        }
        finally
        {
            changes.Release();
        }
    }

    public async Task UnloadAsync(CancellationToken cancellationToken = default)
    {
        await changes.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            await ReplaceAsync(null).ConfigureAwait(false);
        }
        finally
        {
            changes.Release();
        }
    }

    public Task<TinyAsrResult> TranscribeFileAsync(string path, CancellationToken cancellationToken = default) =>
        UseAsync(engine => engine.TranscribeFileAsync(path, cancellationToken));

    public Task<TinyAsrResult> TranscribeAsync(ReadOnlyMemory<float> samples, int sampleRate,
        CancellationToken cancellationToken = default) =>
        UseAsync(engine => engine.TranscribeAsync(samples, sampleRate, cancellationToken));

    private async Task<TinyAsrResult> UseAsync(Func<TinyAsrEngine, Task<TinyAsrResult>> request)
    {
        Selection current;
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            current = selected ?? throw new TinyAsrException(TinyAsrError.ModelNotFound, "Load a model first.");
            current.Requests++;
        }
        try
        {
            return await request(current.Engine).ConfigureAwait(false);
        }
        finally
        {
            lock (gate)
            {
                if (--current.Requests == 0 && current != selected)
                    current.Drained.TrySetResult();
            }
        }
    }

    private async Task ReplaceAsync(Selection? replacement)
    {
        Selection? previous;
        lock (gate)
        {
            previous = selected;
            selected = replacement;
            if (previous == null)
                return;
            if (previous.Requests == 0)
                previous.Drained.TrySetResult();
        }
        await previous.Drained.Task.ConfigureAwait(false);
        await previous.Engine.DisposeAsync().ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        await changes.WaitAsync().ConfigureAwait(false);
        try
        {
            lock (gate) disposed = true;
            await ReplaceAsync(null).ConfigureAwait(false);
        }
        finally
        {
            changes.Release();
        }
    }
}
