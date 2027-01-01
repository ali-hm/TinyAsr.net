namespace TinyAsr.NET.Speakers;

internal static class SpeakerClustering
{
    private const int MaxProfiles = 768;
    private const float MinimumSimilarity = 0.42f;

    internal static float[][] Fit(SpeakerAnalysis analysis, int? speakerCount, CancellationToken token)
    {
        var candidates = new List<float[]>();
        var all = new List<float[]>();
        foreach (var window in analysis.Windows)
        {
            for (int slot = 0; slot < window.Embeddings.Length; slot++)
            {
                if (window.Embeddings[slot] is not { } vector) continue;
                all.Add(vector);
                if (window.Activity.Count(x => x == 1 << slot) >= 60) candidates.Add(vector);
            }
        }
        if (candidates.Count < (speakerCount ?? 1)) candidates = all;
        int n = Math.Min(MaxProfiles, candidates.Count);
        if (n == 0) return [];
        var centers = new float[n][];
        var sizes = new int[n];
        var pairs = new PriorityQueue<(int First, int Second, int Size), float>();
        for (int i = 0; i < n; i++)
        {
            token.ThrowIfCancellationRequested();
            centers[i] = (float[])candidates[(int)((long)i * candidates.Count / n)].Clone();
            sizes[i] = 1;
            for (int j = 0; j < i; j++) AddPair(j, i);
        }

        // The dot product of two mean vectors equals mean pairwise cosine similarity.
        // Each queue entry is stale once either cluster has absorbed another cluster.
        int remaining = n;
        while (remaining > (speakerCount ?? 1) && pairs.TryDequeue(out var pair, out var cost))
        {
            token.ThrowIfCancellationRequested();
            int a = pair.First, b = pair.Second;
            if (sizes[a] == 0 || sizes[b] == 0 || sizes[a] + sizes[b] != pair.Size) continue;
            if (speakerCount == null && -cost < MinimumSimilarity) break;
            for (int k = 0; k < centers[a].Length; k++)
                centers[a][k] = (centers[a][k] * sizes[a] + centers[b][k] * sizes[b]) / pair.Size;
            sizes[a] += sizes[b];
            sizes[b] = 0;
            remaining--;
            for (int j = 0; j < n; j++)
                if (sizes[j] > 0 && j != a) AddPair(a, j);
        }

        var groups = Enumerable.Range(0, n).Where(i => sizes[i] > 0).OrderByDescending(i => sizes[i]).ToArray();
        if (speakerCount == null && groups.Length > 1)
        {
            // Discard isolated outliers and reassign their windows to the closest established voice.
            int minimum = Math.Max(2, n / 100);
            groups = groups.Where(i => sizes[i] >= minimum).DefaultIfEmpty(groups[0]).ToArray();
        }
        var result = groups.Select(i => centers[i]).ToArray();
        foreach (var center in result)
        {
            float norm = MathF.Sqrt(SpeakerSegmentation.TensorDot(center, center));
            if (norm > 0)
                for (int k = 0; k < center.Length; k++) center[k] /= norm;
        }
        return result;

        void AddPair(int a, int b)
        {
            float similarity = SpeakerSegmentation.TensorDot(centers[a], centers[b]);
            pairs.Enqueue((a, b, sizes[a] + sizes[b]), -similarity);
        }
    }

    internal static int[] Assign(SpeakerWindow window, float[][] centers)
    {
        var labels = new[] { -1, -1, -1 };
        var options = new List<(int Slot, int Label, float Score)>();
        for (int slot = 0; slot < 3; slot++)
        {
            if (window.Embeddings[slot] is not { } voice) continue;
            for (int label = 0; label < centers.Length; label++)
                options.Add((slot, label, SpeakerSegmentation.TensorDot(voice, centers[label])));
        }
        foreach (var match in options.OrderByDescending(x => x.Score))
            if (labels[match.Slot] == -1 && !labels.Contains(match.Label))
                labels[match.Slot] = match.Label;
        return labels;
    }
}
