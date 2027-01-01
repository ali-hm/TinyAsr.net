using System.Text.Json;
using System.Text.Json.Serialization;
using TinyAsr.NET;
using TinyAsr.NET.Speakers;

internal static class MeetingTests
{
    private const string Meeting = "tests/fixtures/speech/en/ami-es2002a-full.wav";
    private const string Interview = "tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav";
    private const string Persian = "tests/fixtures/speech/fa/neyshekar_054756.wav";

    internal static async Task RunAsync()
    {
        var automatic = await SpeakerDiarizer.TranscribeMeetingFileAsync("tests/fixtures/speech/en/jfk.wav");
        Check(automatic.Any(t => t.Language == "en" && !string.IsNullOrEmpty(t.Text)) &&
            automatic.All(t => t.Speaker == t.Name && !t.LanguageSupplied), "Automatic meeting");
        Check(SpeakerModel.Live == 0, "One-call speaker cleanup");
        await using var diarizer = await SpeakerDiarizer.CreateAsync("models");
        var first = await diarizer.TranscribeMeetingAsync(Persian, new(1, Language: "fa"));
        Check(first.All(t => t.Name == t.Speaker && t.LanguageSupplied) &&
            first.Any(t => t.Text?.Contains("آرمان") == true), "Anonymous label or Persian text");
        await Reject<ArgumentException>(() => diarizer.TranscribeMeetingAsync(Persian,
            new(1, new Dictionary<string, string> { ["S1"] = " " })));
        var interview = await diarizer.TranscribeMeetingAsync(Interview, new(2,
            new Dictionary<string, string> { ["S1"] = "Mohsen Salek", ["S2"] = "Anass Sedrati" }));
        Verify(interview, 291.92775, 2);
        Check(interview.Any(t => t.Name == "Mohsen Salek" && t.Language == "fa" && t.Text?.Contains("محسن") == true),
            "Persian self-introduction");
        Check(interview.Any(t => t.Name == "Anass Sedrati" && t.Language == "en" && !string.IsNullOrEmpty(t.Text)),
            "English interview");
        Check(interview.Where(t => t.Detection != LanguageStatus.Identified).All(t => t.Text == null),
            "Unresolved language produced text");
        await Save("intMeet", interview);
        Console.WriteLine($"PASS interview {interview.Count} turns");

        var meeting = await diarizer.TranscribeMeetingAsync(Meeting, new(4,
            new Dictionary<string, string> { ["S1"] = "Laura", ["S2"] = "Andrew", ["S3"] = "David", ["S4"] = "Craig" }, "en"));
        Verify(meeting, 1272.64, 4);
        Check(meeting.All(t => t.Language == "en" && t.LanguageSupplied), "Explicit language");
        Check(meeting.Any(t => t.Audio == MeetingAudio.Separated), "No matched overlap");
        Check(meeting.Any(t => t.Audio == MeetingAudio.Mixed), "No unresolved overlap");
        Check(meeting.Any(t => t.Name == "Laura" && t.Audio == MeetingAudio.Separated && t.Text?.Contains("regions") == true) &&
            meeting.Any(t => t.Name == "Andrew" && t.Text?.Contains("frequencies") == true), "Overlap attribution");
        await Save("amiMeet", meeting);
        Console.WriteLine($"PASS AMI {meeting.Count} turns");
        Check(SpeakerModel.Live == 3, "Model reuse");
        using var cancel = new CancellationTokenSource(100);
        await Reject<OperationCanceledException>(() => diarizer.TranscribeMeetingAsync(Meeting, cancellationToken: cancel.Token));
        await diarizer.DisposeAsync();
        Check(SpeakerModel.Live == 0, "Model disposal");
        await Reject<ObjectDisposedException>(() => diarizer.TranscribeMeetingAsync(Persian));
        Console.WriteLine("PASS labels, timestamps, model reuse, cancellation and disposal");
    }

    private static Task Save(string name, IReadOnlyList<MeetingTurn> turns)
    {
        Directory.CreateDirectory("obj");
        var settings = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            Converters = { new JsonStringEnumConverter() }
        };
        return File.WriteAllTextAsync($"obj/{name}.json", JsonSerializer.Serialize(turns, settings));
    }

    private static void Verify(IReadOnlyList<MeetingTurn> turns, double duration, int count)
    {
        Check(turns.Select(t => t.Name).Distinct().Count() == count, "Speaker names");
        TimeSpan previous = TimeSpan.Zero;
        foreach (var t in turns)
        {
            Check(t.Start >= previous && t.End > t.Start && t.End <= TimeSpan.FromSeconds(duration), "Turn clock");
            Check(t.Words.All(w => w.Start >= t.Start && w.End <= t.End && w.End >= w.Start), "Word clock");
            Check(t.Words.SequenceEqual(t.Words.OrderBy(w => w.Start)), "Word order");
            previous = t.Start;
        }
    }

    private static async Task Reject<T>(Func<Task> run) where T : Exception
    {
        try { await run(); }
        catch (T) { return; }
        throw new Exception($"Expected {typeof(T).Name}");
    }

    private static void Check(bool success, string message)
    {
        if (!success) throw new Exception(message);
    }
}
