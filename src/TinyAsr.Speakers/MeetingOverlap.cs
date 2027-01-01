namespace TinyAsr.NET.Speakers;

// Match tracks to the two local voice profiles. A track index has no meaning outside its window.
internal sealed class MeetingOverlap(SpeakerModel separator, SpeakerSegmentation voices, float[][] profiles)
{
    internal const int Context = 2 * SpeakerAudio.Rate;
    private const int Window = SpeakerSeparator.Window;
    private readonly float[] input = new float[Window];
    private readonly Dictionary<(long Start, int Length, string A, string B), float[]?> pending = new();

    internal (ReadOnlyMemory<float> Samples, MeetingAudio Source) Apply(SpeakerTurn turn,
        IEnumerable<SpeakerTurn> others, ReadOnlyMemory<float> context, long baseFrame, CancellationToken token)
    {
        long start = Frame(turn.Start), end = Frame(turn.End);
        var original = context.Slice((int)(start - baseFrame), (int)(end - start));
        float[]? edited = null;
        bool mixed = false;
        foreach (var other in others)
        {
            if (other.Speaker == turn.Speaker) continue;
            long from = Math.Max(start, Frame(other.Start)), to = Math.Min(end, Frame(other.End));
            if (to <= from) continue;
            bool first = turn.Start < other.Start || turn.Start == other.Start &&
                string.CompareOrdinal(turn.Speaker, other.Speaker) < 0;
            var a = first ? turn.Speaker : other.Speaker;
            var b = first ? other.Speaker : turn.Speaker;
            // Balance the chunks so a short tail cannot invalidate an otherwise good match.
            int blocks = (int)((to - from + Context - 1) / Context);
            for (int block = 0; block < blocks; block++)
            {
                token.ThrowIfCancellationRequested();
                long pos = from + (to - from) * block / blocks;
                int count = (int)(from + (to - from) * (block + 1) / blocks - pos);
                var key = (pos, count, a, b);
                if (!pending.Remove(key, out var pair))
                {
                    pair = Match(context.Span, (int)(pos - baseFrame), count, a, b, token);
                    if (first) pending.Add(key, pair);
                }
                if (pair == null)
                {
                    mixed = true;
                    continue;
                }
                edited ??= original.ToArray();
                var part = pair.AsSpan(first ? 0 : count, count);
                var target = edited.AsSpan((int)(pos - start), count);
                for (int i = 0; i < count; i++)
                {
                    float fade = Math.Min(1f, Math.Min(i, count - i - 1) / 160f);
                    target[i] += fade * (part[i] - target[i]);
                }
            }
        }
        return (edited ?? original, mixed ? MeetingAudio.Mixed : edited == null ? MeetingAudio.Original : MeetingAudio.Separated);
    }

    private float[]? Match(ReadOnlySpan<float> context, int start, int count,
        string a, string b, CancellationToken token)
    {
        if (count < SpeakerAudio.Rate / 4) return null;
        int offset = (Window - count) / 2;
        int left = Math.Min(start, offset);
        int right = Math.Min(context.Length - start, Window - offset);
        Array.Clear(input);
        context.Slice(start - left, left + right).CopyTo(input.AsSpan(offset - left));
        var pair = SpeakerSeparator.SeparateWindow(separator, input, token);
        var track1 = pair.AsSpan(offset, count);
        var track2 = pair.AsSpan(Window + offset, count);
        // Include surrounding speech when scoring short overlaps. Only replace the overlap.
        int padding = Math.Min(SpeakerAudio.Rate, Math.Min(left, right - count));
        int size = count + 2 * padding;
        var x = voices.Embed(pair.AsSpan(offset - padding, size), token);
        var y = voices.Embed(pair.AsSpan(Window + offset - padding, size), token);
        if (x == null || y == null) return null;
        var p = profiles[int.Parse(a.AsSpan(1)) - 1];
        var q = profiles[int.Parse(b.AsSpan(1)) - 1];
        float aa = SpeakerSegmentation.TensorDot(x, p), bb = SpeakerSegmentation.TensorDot(y, q);
        float ab = SpeakerSegmentation.TensorDot(x, q), ba = SpeakerSegmentation.TensorDot(y, p);
        float margin = aa + bb - ab - ba;
        if (Math.Abs(margin) < 0.15f || (margin > 0 ? Math.Min(aa, bb) : Math.Min(ab, ba)) < 0.25f)
            return null;
        var result = new float[2 * count];
        track1.CopyTo(result.AsSpan(margin > 0 ? 0 : count));
        track2.CopyTo(result.AsSpan(margin > 0 ? count : 0));
        return result;
    }

    internal static long Frame(TimeSpan time) => (long)Math.Round(time.TotalSeconds * SpeakerAudio.Rate);
}
