namespace TinyAsr.NET.Speakers;

// Read the SDK's converted mono PCM sequentially. The unconsumed tail stays available
// until the next block is requested, including across overlapping analysis windows.
internal sealed class SpeakerAudio : IDisposable
{
    internal const int Rate = 16000;
    private readonly IEnumerator<ReadOnlyMemory<float>> blocks;
    private readonly CancellationToken token;
    private ReadOnlyMemory<float> remaining;

    internal SpeakerAudio(string path, CancellationToken token)
    {
        this.token = token;
        blocks = TinyAsrLanguageDetector.FileWindows(path, token).GetEnumerator();
    }

    internal int Read(Span<float> destination)
    {
        int written = 0;
        while (!destination.IsEmpty)
        {
            token.ThrowIfCancellationRequested();
            if (remaining.IsEmpty)
            {
                if (!blocks.MoveNext()) break;
                remaining = blocks.Current;
            }
            int count = Math.Min(remaining.Length, destination.Length);
            remaining.Span[..count].CopyTo(destination);
            remaining = remaining[count..];
            written += count;
            destination = destination[count..];
        }
        return written;
    }

    public void Dispose() => blocks.Dispose();
}
