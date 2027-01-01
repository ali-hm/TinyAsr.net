namespace TinyAsr.NET.Speakers;

internal static class SeparationAlignment
{
    // Match overlapping tails to heads. Absolute correlation handles phase reversals.
    internal static bool Align(float[] previous, float[] current, int hop)
    {
        int length = 2 * hop;
        var aa = Correlation(previous.AsSpan(hop, hop), current.AsSpan(0, hop));
        var ab = Correlation(previous.AsSpan(hop, hop), current.AsSpan(length, hop));
        var ba = Correlation(previous.AsSpan(length + hop, hop), current.AsSpan(0, hop));
        var bb = Correlation(previous.AsSpan(length + hop, hop), current.AsSpan(length, hop));
        float straight = Math.Abs(aa) + Math.Abs(bb);
        float swapped = Math.Abs(ab) + Math.Abs(ba);
        bool ambiguous = Math.Max(straight, swapped) < 0.3f || Math.Abs(straight - swapped) < 0.1f;
        if (!ambiguous && swapped > straight)
        {
            for (int i = 0; i < length; i++)
                (current[i], current[i + length]) = (current[i + length], current[i]);
            (aa, bb) = (ab, ba);
        }
        if (aa < -0.3f) Invert(current.AsSpan(0, length));
        if (bb < -0.3f) Invert(current.AsSpan(length, length));
        for (int i = 0; i < hop; i++)
        {
            float weight = 0.5f - 0.5f * MathF.Cos(MathF.PI * i / (hop - 1));
            current[i] = previous[hop + i] * (1 - weight) + current[i] * weight;
            current[length + i] = previous[length + hop + i] * (1 - weight) + current[length + i] * weight;
        }
        return ambiguous;

        static void Invert(Span<float> samples)
        {
            for (int i = 0; i < samples.Length; i++) samples[i] = -samples[i];
        }
    }

    private static float Correlation(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        double product = 0, left = 0, right = 0;
        for (int i = 0; i < a.Length; i++)
        {
            product += a[i] * b[i];
            left += a[i] * a[i];
            right += b[i] * b[i];
        }
        return left < 1e-8 || right < 1e-8 ? 0 : (float)(product / Math.Sqrt(left * right));
    }
}
