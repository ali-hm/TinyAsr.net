using System.Numerics;

namespace TinyAsr.NET.Speakers;

// WeSpeaker's 16 kHz Kaldi-compatible log-mel features with utterance mean normalization.
internal static class SpeakerFeatures
{
    private const int Frame = 400;
    private const int Hop = 160;
    private const int Fft = 512;
    private const int Bands = 80;
    private static readonly float[] Window = Enumerable.Range(0, Frame)
        .Select(i => 0.54f - 0.46f * MathF.Cos(2 * MathF.PI * i / (Frame - 1))).ToArray();
    private static readonly Complex[] Roots = Enumerable.Range(0, Fft / 2)
        .Select(i => Complex.FromPolarCoordinates(1, -2 * Math.PI * i / Fft)).ToArray();
    private static readonly (int First, float[] Weights)[] Filters = BuildFilters();

    private static (int First, float[] Weights)[] BuildFilters()
    {
        static float Mel(float frequency) => 1127 * MathF.Log(1 + frequency / 700);
        float low = Mel(20);
        float step = (Mel(8000) - low) / (Bands + 1);
        var weights = new float[Bands, Fft / 2];
        for (int bin = 0; bin < Fft / 2; bin++)
        {
            float position = (Mel(bin * 16000f / Fft) - low) / step;
            for (int band = 0; band < Bands; band++)
                weights[band, bin] = Math.Max(0, 1 - Math.Abs(position - band - 1));
        }
        var filters = new (int, float[])[Bands];
        for (int band = 0; band < Bands; band++)
        {
            int first = 0;
            while (first < Fft / 2 && weights[band, first] == 0) first++;
            var values = new List<float>();
            for (int bin = first; bin < Fft / 2 && weights[band, bin] > 0; bin++)
                values.Add(weights[band, bin]);
            filters[band] = (first, values.ToArray());
        }
        return filters;
    }

    internal static float[] Extract(ReadOnlySpan<float> samples, CancellationToken token)
    {
        int count = 1 + (samples.Length - Frame) / Hop;
        var features = new float[count * Bands];
        var fft = new Complex[Fft];
        var power = new float[Fft / 2];
        var mean = new double[Bands];
        for (int t = 0; t < count; t++)
        {
            token.ThrowIfCancellationRequested();
            var input = samples.Slice(t * Hop, Frame);
            float dc = 0;
            foreach (float sample in input) dc += sample;
            dc /= Frame;
            float previous = input[0] - dc;
            for (int i = 0; i < Frame; i++)
            {
                float value = input[i] - dc;
                fft[i] = (value - 0.97f * previous) * Window[i] * 32768;
                previous = value;
            }
            Array.Clear(fft, Frame, Fft - Frame);
            Transform(fft);
            for (int bin = 0; bin < power.Length; bin++)
                power[bin] = (float)(fft[bin].Real * fft[bin].Real + fft[bin].Imaginary * fft[bin].Imaginary);

            for (int band = 0; band < Bands; band++)
            {
                float energy = 0;
                var (first, weights) = Filters[band];
                for (int bin = 0; bin < weights.Length; bin++)
                    energy += power[first + bin] * weights[bin];
                float log = MathF.Log(Math.Max(energy, 1.1920929e-7f));
                features[t * Bands + band] = log;
                mean[band] += log;
            }
        }
        for (int i = 0; i < features.Length; i++)
            features[i] -= (float)(mean[i % Bands] / count);
        return features;
    }

    private static void Transform(Complex[] data)
    {
        for (int i = 1, j = 0; i < Fft; i++)
        {
            int bit = Fft / 2;
            while ((j & bit) != 0) { j ^= bit; bit /= 2; }
            j ^= bit;
            if (i < j) (data[i], data[j]) = (data[j], data[i]);
        }
        for (int width = 2; width <= Fft; width *= 2)
        {
            for (int start = 0; start < Fft; start += width)
            {
                for (int j = 0; j < width / 2; j++)
                {
                    int left = start + j, right = left + width / 2;
                    var a = data[left];
                    var b = data[right] * Roots[j * Fft / width];
                    data[left] = a + b;
                    data[right] = a - b;
                }
            }
        }
    }
}
