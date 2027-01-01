using System.Globalization;
using TinyAsr.NET.Speakers;

internal static class SpeakerScore
{
    internal sealed record Score(double ReferenceSeconds, double Missed, double FalseAlarm, double Confusion,
        double ErrorPercent, double OverlapSeconds, Dictionary<string, string> Mapping);

    internal static Score Measure(IReadOnlyList<SpeakerTurn> turns, double start, double end)
    {
        const string reference = "tests/fixtures/speech/en/ami-es2002a-full.tsv";
        var events = new List<(double Time, string Label, bool Reference, int Change)>();
        foreach (var line in File.ReadLines(reference).Skip(1))
        {
            var fields = line.Split('\t');
            Add(double.Parse(fields[0], CultureInfo.InvariantCulture), double.Parse(fields[1], CultureInfo.InvariantCulture),
                fields[2], true);
        }
        foreach (var turn in turns) Add(turn.Start.TotalSeconds, turn.End.TotalSeconds, turn.Speaker, false);
        var referenceLabels = events.Where(e => e.Reference).Select(e => e.Label).Distinct().Order().ToArray();
        var labels = events.Where(e => !e.Reference).Select(e => e.Label).Distinct().Order().ToArray();
        var overlaps = new double[referenceLabels.Length, labels.Length];
        var actual = new Dictionary<string, int>();
        var predicted = new Dictionary<string, int>();
        double previous = start, missed = 0, falseAlarm = 0, speakerTime = 0, shared = 0, overlap = 0;
        foreach (var item in events.OrderBy(e => e.Time))
        {
            double duration = item.Time - previous;
            if (duration > 0)
            {
                speakerTime += actual.Count * duration;
                missed += Math.Max(0, actual.Count - predicted.Count) * duration;
                falseAlarm += Math.Max(0, predicted.Count - actual.Count) * duration;
                shared += Math.Min(actual.Count, predicted.Count) * duration;
                if (predicted.Count > 1) overlap += duration;
                foreach (var referenceLabel in actual.Keys)
                    foreach (var predictedLabel in predicted.Keys)
                        overlaps[Array.IndexOf(referenceLabels, referenceLabel), Array.IndexOf(labels, predictedLabel)] += duration;
            }
            previous = item.Time;
            var active = item.Reference ? actual : predicted;
            var count = active.GetValueOrDefault(item.Label) + item.Change;
            if (count == 0) active.Remove(item.Label);
            else active[item.Label] = count;
        }

        // AMI has four reference speakers. Maximize total matched seconds across the entire recording.
        var assignment = new int[referenceLabels.Length];
        var best = new int[referenceLabels.Length];
        double bestTime = -1;
        Match(0, 0);
        double confusion = shared - bestTime;
        var mapping = referenceLabels.Select((label, i) => (label, i))
            .ToDictionary(x => x.label, x => best[x.i] < 0 ? "" : labels[best[x.i]]);
        return new(speakerTime, missed, falseAlarm, confusion,
            (missed + falseAlarm + confusion) / speakerTime * 100, overlap, mapping);

        void Match(int index, double time)
        {
            if (index == assignment.Length)
            {
                if (time > bestTime)
                {
                    bestTime = time;
                    assignment.CopyTo(best, 0);
                }
                return;
            }
            for (int i = 0; i < labels.Length; i++)
            {
                if (assignment.AsSpan(0, index).Contains(i)) continue;
                assignment[index] = i;
                Match(index + 1, time + overlaps[index, i]);
            }
            if (labels.Length < referenceLabels.Length)
            {
                assignment[index] = -1;
                Match(index + 1, time);
            }
        }

        void Add(double a, double b, string label, bool isReference)
        {
            a = Math.Max(start, a);
            b = Math.Min(end, b);
            if (b <= a) return;
            events.Add((a, label, isReference, 1));
            events.Add((b, label, isReference, -1));
        }
    }
}
