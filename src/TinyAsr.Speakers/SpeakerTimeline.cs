namespace TinyAsr.NET.Speakers;

public sealed record SpeakerTurn(string Speaker, TimeSpan Start, TimeSpan End,
    LanguageDecision? Decision = null, TinyAsrResult? Transcript = null);

internal static class SpeakerTimeline
{
    internal static IReadOnlyList<SpeakerTurn> Build(SpeakerAnalysis analysis, int? speakerCount, CancellationToken token)
        => Build(analysis, speakerCount, token, out _);

    internal static IReadOnlyList<SpeakerTurn> Build(SpeakerAnalysis analysis, int? speakerCount,
        CancellationToken token, out float[][] centers)
    {
        centers = SpeakerClustering.Fit(analysis, speakerCount, token);
        if (centers.Length == 0) return [];
        var windows = analysis.Windows;
        int frames = windows[^1].FirstFrame + windows[^1].Activity.Length;
        var votes = new byte[frames, centers.Length];
        var counts = new byte[frames];
        var totals = new byte[frames];
        foreach (var window in windows)
        {
            token.ThrowIfCancellationRequested();
            int[] labels = SpeakerClustering.Assign(window, centers);
            for (int i = 0; i < window.Activity.Length; i++)
            {
                int frame = window.FirstFrame + i;
                int mask = window.Activity[i];
                counts[frame]++;
                for (int slot = 0; slot < labels.Length; slot++)
                {
                    if ((mask & (1 << slot)) == 0) continue;
                    totals[frame]++;
                    if (labels[slot] >= 0) votes[frame, labels[slot]]++;
                }
            }
        }

        var starts = new int[centers.Length];
        Array.Fill(starts, -1);
        var turns = new List<SpeakerTurn>();
        for (int frame = 0; frame <= frames; frame++)
        {
            token.ThrowIfCancellationRequested();
            int first = -1, second = -1;
            if (frame < frames && counts[frame] > 0)
            {
                int active = (totals[frame] + counts[frame] / 2) / counts[frame];
                for (int label = 0; label < centers.Length && active > 0; label++)
                {
                    if (votes[frame, label] == 0) continue;
                    if (first < 0 || votes[frame, label] > votes[frame, first])
                    {
                        second = first;
                        first = label;
                    }
                    else if (second < 0 || votes[frame, label] > votes[frame, second]) second = label;
                }
                if (active < 2) second = -1;
            }
            for (int label = 0; label < starts.Length; label++)
            {
                if (label == first || label == second)
                {
                    if (starts[label] < 0) starts[label] = frame;
                }
                else if (starts[label] >= 0)
                {
                    var start = TimeAt(starts[label]);
                    var end = TimeAt(frame);
                    if (end > start) turns.Add(new($"S{label + 1}", start, end));
                    starts[label] = -1;
                }
            }
        }
        // Join short pauses only when no other voice occupies the gap. This avoids
        // sending isolated phonemes to language identification while preserving overlap.
        var ordered = turns.Where(t => t.End - t.Start >= TimeSpan.FromMilliseconds(80))
            .OrderBy(t => t.Start).ThenBy(t => t.Speaker).ToArray();
        var merged = new List<SpeakerTurn>();
        foreach (var turn in ordered)
        {
            if (merged.Count > 0 && merged[^1].Speaker == turn.Speaker &&
                turn.Start - merged[^1].End <= TimeSpan.FromMilliseconds(350))
            {
                merged[^1] = merged[^1] with { End = turn.End };
            }
            else merged.Add(turn);
        }
        return merged.AsReadOnly();

        TimeSpan TimeAt(int frame)
        {
            long sample = frame == frames ? analysis.Samples :
                (long)frame * SpeakerSegmentation.Stride + SpeakerSegmentation.Center - SpeakerSegmentation.Stride / 2;
            return TimeSpan.FromSeconds(Math.Min(sample, analysis.Samples) / (double)SpeakerAudio.Rate);
        }
    }
}
