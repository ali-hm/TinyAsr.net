namespace TinyAsr.NET.Speakers;

// Serialize native calls and keep models alive until accepted requests finish.
internal sealed class SpeakerSession
{
    private readonly SemaphoreSlim capacity = new(1, 1);
    private readonly CancellationTokenSource shutdown = new();
    private readonly Lock gate = new();
    private readonly TaskCompletionSource drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int admitted;
    private Task? disposal;

    internal async Task<T> RunAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken)
    {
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
            try { return await Task.Run(() => work(token), token).ConfigureAwait(false); }
            finally { capacity.Release(); }
        }
        finally
        {
            lock (gate)
            {
                if (--admitted == 0 && disposal != null) drained.TrySetResult();
            }
        }
    }

    internal ValueTask DisposeAsync(Func<Task> release)
    {
        lock (gate)
        {
            if (disposal == null)
            {
                if (admitted == 0) drained.TrySetResult();
                disposal = DisposeCoreAsync(release);
            }
            return new ValueTask(disposal);
        }
    }

    private async Task DisposeCoreAsync(Func<Task> release)
    {
        await shutdown.CancelAsync().ConfigureAwait(false);
        await drained.Task.ConfigureAwait(false);
        try { await release().ConfigureAwait(false); }
        finally
        {
            capacity.Dispose();
            shutdown.Dispose();
        }
    }
}
