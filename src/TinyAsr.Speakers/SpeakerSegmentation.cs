using System.Numerics;

namespace TinyAsr.NET.Speakers;

internal sealed record SpeakerWindow(int FirstFrame, byte[] Activity, float[]?[] Embeddings);
internal sealed record SpeakerAnalysis(List<SpeakerWindow> Windows, long Samples);

internal sealed class SpeakerSegmentation(SpeakerModel segmentation, SpeakerModel embedding)
{
    internal const int Stride = 270;
    internal const int Center = 495;
    private const int Length = 160000;
    private const int HopFrames = 148;
    private const int Hop = HopFrames * Stride;
    private const int Frames = 589;
    private static readonly byte[] Masks = [0, 1, 2, 4, 3, 5, 6];

    internal SpeakerAnalysis Analyze(string path, CancellationToken token)
    {
        using var audio = new SpeakerAudio(path, token);
        var windows = new List<SpeakerWindow>();
        var samples = new float[Length];
        int count = audio.Read(samples);
        long total = count;
        while (count > 0)
        {
            token.ThrowIfCancellationRequested();
            var scores = segmentation.Run(samples, [1, 1, Length], token);
            if (scores.Length != Frames * Masks.Length)
                throw new TinyAsrException(TinyAsrError.TranscriptionFailed, "Unexpected speaker activity dimensions.");
            int valid = Math.Min(Frames, Math.Max(0, (count - Center + Stride - 1) / Stride));
            var activity = new byte[valid];
            for (int i = 0; i < valid; i++)
            {
                var values = scores.AsSpan(i * Masks.Length, Masks.Length);
                int best = 0;
                for (int j = 1; j < values.Length; j++)
                    if (values[j] > values[best]) best = j;
                activity[i] = Masks[best];
            }
            var embeddings = new float[]?[3];
            for (int slot = 0; slot < embeddings.Length; slot++)
                embeddings[slot] = Embed(samples, activity, 1 << slot, token);
            windows.Add(new(windows.Count * HopFrames, activity, embeddings));
            if (count < Length) break;
            samples.AsSpan(Hop).CopyTo(samples);
            int next = audio.Read(samples.AsSpan(Length - Hop));
            if (next == 0) break;
            total += next;
            count = Length - Hop + next;
            Array.Clear(samples, count, Length - count);
        }
        return new(windows, total);
    }

    private float[]? Embed(float[] samples, byte[] activity, int mask, CancellationToken token)
    {
        int alone = activity.Count(x => x == mask);
        int active = activity.Count(x => (x & mask) != 0);
        if (active < 12) return null;
        bool clean = alone >= 30;
        var speech = new float[(clean ? alone : active) * Stride];
        int offset = 0;
        for (int i = 0; i < activity.Length; i++)
        {
            if (clean ? activity[i] != mask : (activity[i] & mask) == 0) continue;
            int start = Center + i * Stride - Stride / 2;
            samples.AsSpan(start, Stride).CopyTo(speech.AsSpan(offset));
            offset += Stride;
        }
        return Embed(speech, token);
    }

    internal float[]? Embed(ReadOnlySpan<float> speech, CancellationToken token)
    {
        if (speech.Length < 3200) return null;
        var features = SpeakerFeatures.Extract(speech, token);
        var vector = embedding.Run(features, [1, features.Length / 80, 80], token);
        if (vector.Length != 256) throw new TinyAsrException(TinyAsrError.TranscriptionFailed, "Unexpected embedding size.");
        float norm = MathF.Sqrt(TensorDot(vector, vector));
        if (norm <= 0 || !float.IsFinite(norm)) return null;
        for (int i = 0; i < vector.Length; i++) vector[i] /= norm;
        return vector;
    }

    internal static float TensorDot(float[] left, float[] right)
    {
        var sum = Vector<float>.Zero;
        for (int i = 0; i < left.Length; i += Vector<float>.Count)
            sum += new Vector<float>(left, i) * new Vector<float>(right, i);
        return Vector.Sum(sum);
    }
}
