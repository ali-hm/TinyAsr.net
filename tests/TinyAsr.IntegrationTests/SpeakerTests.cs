using System.Text.Json;
using TinyAsr.NET;
using TinyAsr.NET.Speakers;

internal static class SpeakerTests
{
    private const string Meeting = "tests/fixtures/speech/en/ami-es2002a-full.wav";
    private const string Interview = "tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav";
    private const string Persian = "tests/fixtures/speech/fa/neyshekar_054756.wav";

    internal static async Task RunAsync(Action<string, byte[], int, int, int> writeWav)
    {
        var temp = Directory.CreateTempSubdirectory("TinyAsrSpeakers-");
        try
        {
            await Reject<TinyAsrException>(SpeakerDiarizer.CreateAsync(temp.FullName));
            var folder = Directory.CreateDirectory(Path.Combine(temp.FullName, "speakers"));
            File.Copy("models/speakers/segmentation.onnx", Path.Combine(folder.FullName, "segmentation.onnx"));
            File.WriteAllText(Path.Combine(folder.FullName, "embedding.onnx"), "damaged");
            await Reject<TinyAsrException>(SpeakerDiarizer.CreateAsync(temp.FullName));
            Check(SpeakerModel.Live == 0, "Failed initialization leaked a model");
            var silence = Path.Combine(temp.FullName, "silence.wav");
            writeWav(silence, new byte[16000 * 2], 16000, 1, 2);
            await using var diarizer = await SpeakerDiarizer.CreateAsync("models");
            Check((await diarizer.DiarizeFileAsync(silence)).Count == 0, "Silence");
            await Reject<TinyAsrException>(diarizer.DiarizeFileAsync("models/fa/model.tzf"));
            await Reject<ArgumentOutOfRangeException>(diarizer.DiarizeFileAsync(Persian, 0));
            var first = await diarizer.DiarizeFileAsync(Persian, 1, "fa");
            Check(first.Any(t => t.Transcript?.Text.Contains("آرمان") == true), "Persian recognition");
            var second = await diarizer.DiarizeFileAsync(Persian, 1, language: null);
            Check(second.All(t => t.Transcript == null && t.Decision == null), "Labels only");
            Check(first.Select(t => (t.Start, t.End, t.Speaker)).SequenceEqual(second.Select(t => (t.Start, t.End, t.Speaker))),
                "Inconsistent labels");
            Check(SpeakerModel.Live == 2, "Unexpected model count");
            Console.WriteLine("PASS verified assets, invalid audio, silence, Persian recognition and reuse");

            var meeting = await diarizer.DiarizeFileAsync(Meeting, 4, language: null);
            Verify(meeting, TimeSpan.FromSeconds(1272.64));
            var full = SpeakerScore.Measure(meeting, 0, 1272.64);
            var annotated = SpeakerScore.Measure(meeting, 50.42, 1109.45);
            Check(meeting.Select(t => t.Speaker).Distinct().Count() == 4 && full.OverlapSeconds > 0, "Speaker labels");
            Console.WriteLine($"AMI {meeting.Count} intervals. {JsonSerializer.Serialize(full)}");
            Console.WriteLine($"Annotated span {JsonSerializer.Serialize(annotated)}");

            var interview = await diarizer.DiarizeFileAsync(Interview, 2);
            Verify(interview, TimeSpan.FromSeconds(291.92775));
            var languages = interview.GroupBy(t => t.Decision?.Language ?? t.Decision!.Status.ToString())
                .ToDictionary(g => g.Key, g => g.Count());
            Check(interview.Any(t => t.Transcript?.Language == "fa") && interview.Any(t => t.Transcript?.Language == "en"),
                "Interview recognition");
            Console.WriteLine($"Interview {interview.Count} intervals. {JsonSerializer.Serialize(languages)}");
            var report = new { full, annotated, meeting, interview, languages };
            await File.WriteAllTextAsync("specs/010-speaker-diarization/diarization.json",
                JsonSerializer.Serialize(report, new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                    Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
                }) + Environment.NewLine);
            var active = diarizer.DiarizeFileAsync(Meeting);
            await Task.Delay(100);
            await Task.WhenAll(diarizer.DisposeAsync().AsTask(), diarizer.DisposeAsync().AsTask());
            await Reject<OperationCanceledException>(active);
            await Reject<ObjectDisposedException>(diarizer.DiarizeFileAsync(Persian));
            Check(SpeakerModel.Live == 0, "Leaked speaker models");
            Console.WriteLine("PASS cancellation and disposal");
        }
        finally { temp.Delete(true); }
    }

    private static void Verify(IReadOnlyList<SpeakerTurn> turns, TimeSpan duration)
    {
        var previous = TimeSpan.Zero;
        foreach (var turn in turns)
        {
            Check(turn.Start >= previous && turn.Start < turn.End && turn.End <= duration, "Source time");
            Check(turn.Transcript == null || turn.Transcript.Segments.All(w => w.Start >= turn.Start && w.End <= turn.End),
                "Word outside turn");
            previous = turn.Start;
        }
    }

    private static async Task Reject<T>(Task task) where T : Exception
    {
        try { await task; }
        catch (T) { return; }
        throw new Exception($"Expected {typeof(T).Name}");
    }

    private static void Check(bool success, string message)
    {
        if (!success) throw new Exception(message);
    }
}
