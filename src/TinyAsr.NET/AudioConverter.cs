namespace TinyAsr.NET;

/// <summary>One converter per request. Keep integer phase and filter history across input blocks.</summary>
internal sealed class AudioConverter
{
    internal const int BlockSize = 4096;
    internal const int NativeRate = 16000;
    private const int Radius = 32;
    private const int Phases = 256;
    private readonly int rate;
    private readonly Action<ReadOnlyMemory<float>> output;
    private readonly float[]? filter;
    private readonly float[]? window;
    private readonly float[]? block;
    private long frames;
    private long next;
    private int used;
    private int written;

    internal int BufferBytes => ((filter?.Length ?? 0) + (window?.Length ?? 0) + (block?.Length ?? 0)) * sizeof(float);

    internal AudioConverter(int rate, Action<ReadOnlyMemory<float>> output)
    {
        if (rate is < 8000 or > 192000)
            throw new TinyAsrException(TinyAsrError.InvalidAudio, "Expected a sample rate between 8 and 192 kHz.");
        this.rate = rate;
        this.output = output;
        if (rate == NativeRate)
            return;

        window = new float[BlockSize + 2 * Radius];
        block = new float[BlockSize];
        filter = CreateFilter(rate);
    }

    private static float[] CreateFilter(int rate)
    {
        // Windowed sinc with a lower cutoff for downsampling to avoid folding high frequencies into speech.
        var coefficients = new float[Phases * 2 * Radius];
        double cutoff = Math.Min(1.0, (double)NativeRate / rate);
        for (int phase = 0; phase < Phases; phase++)
        {
            var taps = coefficients.AsSpan(phase * 2 * Radius, 2 * Radius);
            double sum = 0;
            for (int i = 0; i < taps.Length; i++)
            {
                double x = i - Radius + 1 - (double)phase / Phases;
                double arg = Math.PI * cutoff * x;
                double sinc = arg == 0 ? 1 : Math.Sin(arg) / arg;
                taps[i] = (float)(sinc * (0.5 + 0.5 * Math.Cos(Math.PI * x / Radius)));
                sum += taps[i];
            }
            for (int i = 0; i < taps.Length; i++)
                taps[i] /= (float)sum;
        }
        return coefficients;
    }

    internal void Push(ReadOnlyMemory<float> samples)
    {
        while (!samples.IsEmpty)
        {
            int length = Math.Min(BlockSize, samples.Length);
            var input = samples[..length];
            samples = samples[length..];
            foreach (float sample in input.Span)
                if (!float.IsFinite(sample) || sample is < -1 or > 1)
                    throw new TinyAsrException(TinyAsrError.InvalidAudio, "Samples must be finite and within [-1, 1].");

            if (window == null)
            {
                output(input);
                continue;
            }

            input.Span.CopyTo(window.AsSpan(used));
            used += length;
            frames += length;
            Produce(final: false);
        }
    }

    internal void Finish()
    {
        if (window != null)
        {
            Produce(final: true);
            if (written > 0)
                output(block!.AsMemory(0, written));
        }
    }

    private void Produce(bool final)
    {
        var input = window!;
        long start = frames - used;
        while (next < frames * NativeRate)
        {
            long center = next / NativeRate;
            if (!final && center + Radius >= frames)
                break;
            int phase = (int)(next % NativeRate * Phases / NativeRate);
            int first = (int)(center - start) - Radius + 1;
            var taps = filter!.AsSpan(phase * 2 * Radius, 2 * Radius);
            float value = 0;
            for (int i = 0; i < taps.Length; i++)
                value += input[Math.Clamp(first + i, 0, used - 1)] * taps[i];
            block![written++] = Math.Clamp(value, -1, 1);
            next += rate;
            if (written == BlockSize)
            {
                output(block);
                written = 0;
            }
        }

        // Retain only the samples needed by the next output, including its left context.
        int discard = (int)Math.Clamp(next / NativeRate - Radius + 1 - start, 0, used);
        input.AsSpan(discard, used - discard).CopyTo(input);
        used -= discard;
    }
}
