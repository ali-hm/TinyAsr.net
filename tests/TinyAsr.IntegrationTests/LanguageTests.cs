using System.Buffers.Binary;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using TinyAsr.NET;
using TinyAsr.NET.Native;

internal static class LanguageTests
{
    private const string Root = "tests/fixtures/speech";
    private const string Persian = Root + "/fa/neyshekar_054756.wav";
    private const string English = Root + "/en/jfk.wav";
    private const string Interview = Root + "/fa/wikimedia-advocacy-interview.wav";
    private const string Report = "specs/009-tinylid-language-detection/detection.json";

    internal static async Task RunWindowsAsync(Action<string, byte[], int, int, int> writeWav)
    {
        const string meeting = Root + "/en/ami-es2002a-full.wav";
        await using var detector = await TinyAsrLanguageDetector.CreateAsync("models");
        var before = ModelHandle.Loads;
        var fixedWindows = await detector.DetectIntervalsAsync(meeting, new(30));
        CheckIntervals(fixedWindows, TimeSpan.FromSeconds(1272.64));
        Check(fixedWindows.Count == 43 && fixedWindows[^1].Start == TimeSpan.FromSeconds(1260), "Final partial window");
        Check(fixedWindows.Count(x => x.Decision.Language == "en") == 33 &&
            fixedWindows.Count(x => x.Decision.Status == LanguageStatus.Uncertain) == 10, "Meeting baseline");
        Check(fixedWindows.All(x => x.Transcript == null) && ModelHandle.Loads == before, "Detection loaded a recognizer");
        Console.WriteLine("PASS 30-second meeting detection, 33 English and 10 uncertain intervals");

        var adaptive = new TinyAsrWindowOptions(Adaptive: true);
        var shortSpeech = await detector.DetectIntervalsAsync(Persian, adaptive);
        Check(shortSpeech.Single().Decision.Language == "fa" && shortSpeech[0].End == TimeSpan.FromSeconds(6.78),
            "Partial input");
        var transcript = await detector.TranscribeFileAsync(English, new TinyAsrWindowOptions(30));
        CheckIntervals(transcript, TimeSpan.FromSeconds(11));
        Check(transcript.Single().Transcript?.Text.Contains("Americans") == true, "Fixed transcription");

        var temp = Directory.CreateTempSubdirectory("TinyLidWindows-");
        try
        {
            var path = Path.Combine(temp.FullName, "windows.wav");
            var pcm = new byte[8 * 16000 * 2];
            writeWav(path, pcm, 16000, 1, 2);
            var silence = await detector.DetectIntervalsAsync(path, adaptive);
            Check(silence.Count == 2 && silence.All(x => x.Decision.Status == LanguageStatus.NoSpeech), "Silence grew");

            var samples = Samples(Persian);
            for (int i = 0; i < samples.Length; i++)
                BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i * 2), (short)(samples[i] * 32768));
            writeWav(path, pcm, 16000, 1, 8);
            await using var strict = await TinyAsrLanguageDetector.CreateAsync("models", threshold: 1);
            foreach (int limit in new[] { 40, 60 })
            {
                var policy = limit == 40 ? adaptive : adaptive with { MaxWindowSeconds = 60 };
                var intervals = await strict.DetectIntervalsAsync(path, policy);
                CheckIntervals(intervals, TimeSpan.FromSeconds(64));
                Check(intervals.Count == 2 && intervals[0].End == TimeSpan.FromSeconds(limit), "Adaptive limit");
                Check(intervals.All(x => x.Decision.Status == LanguageStatus.Uncertain), "Unexpected fallback");
                Check(intervals[0].Decision.AnalyzedDuration > TimeSpan.FromSeconds(30), "Truncated speech");
                Console.WriteLine($"PASS {limit}s cap and EOF, analyzed {intervals[0].Decision.AnalyzedDuration}");
            }
            using var cancel = new CancellationTokenSource();
            var active = strict.DetectIntervalsAsync(path, adaptive, cancel.Token);
            cancel.Cancel();
            await Reject<OperationCanceledException>(active);
            Check((await strict.DetectIntervalsAsync(Persian, adaptive)).Count == 1, "Reuse after cancellation");
        }
        finally { temp.Delete(true); }
    }

    internal static async Task RunAsync(Action<string, byte[], int, int, int> writeWav)
    {
        var temp = Directory.CreateTempSubdirectory("TinyLidTests-");
        try
        {
            await VerifyErrorsAsync(temp.FullName);
            await VerifyAutomaticEngineAsync();
            await using var detector = await TinyAsrLanguageDetector.CreateAsync("models");
            var decisions = new List<object>();
            var errors = new Dictionary<string, int>();
            foreach (var language in new[] { "fa", "en", "ar", "de", "it" })
            {
                var files = Directory.GetFiles(Path.Combine(Root, language), "*.wav")
                    .Where(p => File.Exists(Path.ChangeExtension(p, ".txt")) || language == "ar" ||
                        Path.GetFileName(p) is "ami-es2002a.wav" or "ami-es2002b.wav")
                    .Order(StringComparer.Ordinal).ToArray();
                int missed = 0;
                foreach (var file in files)
                {
                    var decision = await detector.DetectFileAsync(file);
                    if (decision.Language != language) missed++;
                    decisions.Add(new { file = Path.GetFileName(file), expected = language, decision.Status,
                        decision.Language, decision.Confidence, decision.AnalyzedDuration });
                }
                errors.Add(language, missed);
                Console.WriteLine($"{language} {files.Length} clips, {missed} missed");
            }
            Check(decisions.Count == 33, "Missing language fixtures");
            Check(errors["fa"] == 1 && errors.Values.Sum() == 1, "Changed language baseline");
            var uncertain = await detector.DetectFileAsync(Root + "/fa/neyshekar_010274.wav");
            Check(uncertain.Status == LanguageStatus.Uncertain && uncertain.Language == null, "Incorrect fallback");
            var silence = await detector.DetectAsync(new float[16000], 16000);
            Check(silence.Status == LanguageStatus.NoSpeech && silence.AnalyzedDuration == TimeSpan.Zero, "Silence");
            var samples = Samples(Persian);
            var pair = await Task.WhenAll(detector.DetectAsync(samples, 16000), detector.DetectFileAsync(English));
            Check(pair[0].Language == "fa" && pair[1].Language == "en" && DetectorHandle.Live == 1, "Parallel detections");
            var longSamples = Enumerable.Repeat(samples, 8).SelectMany(x => x).ToArray();
            var cap = await detector.DetectAsync(longSamples, 16000);
            Check(cap.AnalyzedDuration == TimeSpan.FromSeconds(30), "Speech cap");
            var mixed = Path.Combine(temp.FullName, "mixed.wav");
            var pcm = new byte[32 * 16000 * 2];
            Copy(Persian, 0);
            Copy(English, 8);
            Copy(Root + "/fa/neyshekar_056004.wav", 24);
            writeWav(mixed, pcm, 16000, 1, 1);
            var before = ModelHandle.Loads;
            var turns = await detector.TranscribeFileAsync(mixed, segmented: true);
            Check(turns.Select(x => x.Decision.Language).SequenceEqual(["fa", "en", "en", "fa"]), "Mixed language order");
            Check(turns[0].Transcript!.Text == File.ReadAllText(Path.ChangeExtension(Persian, ".txt")).Trim(), "Persian words");
            Check(turns[1].Transcript!.Text.Contains("Americans") && turns[2].Transcript!.Text.Contains("country"), "English words");
            Check(turns[3].Transcript!.Text.Contains("شهرزاد"), "Last Persian turn");
            CheckIntervals(turns, TimeSpan.FromSeconds(32));
            Check(ModelHandle.Loads - before == 2, "Engine reuse");
            var interview = await detector.TranscribeFileAsync(Interview, segmented: true);
            using var reader = new AudioFileReader(Interview);
            CheckIntervals(interview, reader.Duration);
            Check(interview.Any(x => x.Decision.Language == "en") && interview.Any(x => x.Decision.Language == "fa"), "Interview");
            Check(ModelHandle.Loads - before == 2, "Interview reloaded a model");
            var single = await detector.TranscribeFileAsync(Persian);
            Check(single.Single().Transcript?.Text == turns[0].Transcript?.Text, "Single-language routing");
            var settings = new JsonSerializerOptions
            {
                WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                Converters = { new JsonStringEnumConverter() }
            };
            var report = new { revision = ModelCatalog.Revision, threshold = 0.60, decisions, errors,
                controlled = Summarize(turns), interview = Summarize(interview) };
            await File.WriteAllTextAsync(Report, JsonSerializer.Serialize(report, settings) + Environment.NewLine);
            Console.WriteLine($"PASS controlled turns and {interview.Count} real interview intervals");

            var active = detector.TranscribeFileAsync(Interview, segmented: true);
            await Task.Delay(100);
            await Task.WhenAll(detector.DisposeAsync().AsTask(), detector.DisposeAsync().AsTask());
            await Reject<OperationCanceledException>(active);
            await Reject<ObjectDisposedException>(detector.DetectFileAsync(Persian));
            Check(DetectorHandle.Live == 0 && ModelHandle.Loads == ModelHandle.Releases, "Unreleased resources");
            Console.WriteLine("PASS disposal during recognition and balanced handles");

            void Copy(string file, int seconds)
            {
                var input = Samples(file);
                for (int i = 0; i < input.Length; i++)
                    BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(2 * (seconds * 16000 + i)), (short)(input[i] * 32768));
            }
        }
        finally { temp.Delete(true); }
    }

    private static object Summarize(IEnumerable<LanguageInterval> intervals) =>
        intervals.Select(x => new { x.Start, x.End, x.Decision.Status, x.Decision.Language, x.Decision.Confidence,
            x.Decision.AnalyzedDuration, x.Transcript?.Text, FirstWord = x.Transcript?.Segments.FirstOrDefault()?.Start,
            LastWord = x.Transcript?.Segments.LastOrDefault()?.End }).ToArray();

    private static void CheckIntervals(IEnumerable<LanguageInterval> intervals, TimeSpan duration)
    {
        var prior = TimeSpan.Zero;
        foreach (var interval in intervals)
        {
            Check(interval.Start == prior && interval.Start < interval.End, "Invalid source time");
            Check(interval.Transcript == null || interval.Transcript.Segments.All(w => w.Start >= interval.Start &&
                w.End <= interval.End && w.End >= w.Start), "Word outside its source interval");
            prior = interval.End;
        }
        Check(prior == duration, "Incomplete recording");
    }

    private static async Task VerifyAutomaticEngineAsync()
    {
        int initial = ModelHandle.Loads;
        await using var engine = await TinyAsrEngine.CreateAsync(new() { Language = "auto", MaximumConcurrentRequests = 2 });
        Check(ModelHandle.Loads == initial, "Eager model loading");
        var files = await Task.WhenAll(engine.TranscribeFileAsync(Persian), engine.TranscribeFileAsync(English));
        Check(files[0].Language == "fa" && files[0].Text.Contains("آرمان"), "Automatic Persian");
        Check(files[1].Language == "en" && files[1].Text.Contains("Americans"), "Automatic English");
        var pcm = await engine.TranscribeAsync(Samples(English), 16000);
        Check(pcm.Text == files[1].Text && ModelHandle.Loads == initial + 2, "Cached recognizers and PCM");
        await ExpectError(engine.TranscribeAsync(new float[16000], 16000), TinyAsrError.NoSpeech);
        await ExpectError(engine.TranscribeFileAsync(Root + "/fa/neyshekar_010274.wav"), TinyAsrError.LanguageUncertain);
        await Reject<InvalidOperationException>(engine.StartStreamingAsync());
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();
        await Reject<OperationCanceledException>(engine.TranscribeFileAsync(English, cancel.Token));
        await engine.DisposeAsync();
        await Reject<ObjectDisposedException>(engine.TranscribeFileAsync(English));
        Check(DetectorHandle.Live == 0 && ModelHandle.Loads == ModelHandle.Releases, "Automatic engine cleanup");
        Console.WriteLine("PASS automatic files, samples, model reuse, uncertainty, cancellation and cleanup");

        static async Task ExpectError(Task task, TinyAsrError expected)
        {
            try { await task; }
            catch (TinyAsrException ex) when (ex.Error == expected) { return; }
            throw new Exception($"Expected {expected}");
        }
    }

    private static async Task VerifyErrorsAsync(string root)
    {
        await Reject<TinyAsrException>(TinyAsrLanguageDetector.CreateAsync(root));
        var folder = Directory.CreateDirectory(Path.Combine(root, "lid"));
        File.Copy("models/lid/tinylid.bin", Path.Combine(folder.FullName, "tinylid.bin"));
        File.Copy("models/lid/silero_vad.onnx", Path.Combine(folder.FullName, "silero_vad.onnx"));
        await using var detector = await TinyAsrLanguageDetector.CreateAsync(root);
        var missing = await detector.DetectFileAsync(English);
        Check(missing.Status == LanguageStatus.Unavailable && missing.Language == "en" && missing.ModelPath == null, "Missing pack");
        using var cancel = new CancellationTokenSource();
        var run = detector.DetectFileAsync(Interview, cancel.Token);
        cancel.Cancel();
        await Reject<OperationCanceledException>(run);
        Check((await detector.DetectFileAsync(Persian)).Language == "fa", "Reuse after cancellation");
        await Reject<TinyAsrException>(detector.DetectAsync(new[] { float.NaN }, 16000));
        File.WriteAllText(Path.Combine(folder.FullName, "tinylid.bin"), "corrupt");
        await Reject<TinyAsrException>(TinyAsrLanguageDetector.CreateAsync(root));
        Console.WriteLine("PASS missing detector, unavailable pack, cancellation, invalid input and damaged detector");
    }

    private static float[] Samples(string path)
    {
        using var audio = new AudioFileReader(path);
        var samples = new List<float>();
        audio.Read(block => samples.AddRange(block.ToArray()), default);
        return samples.ToArray();
    }

    private static async Task Reject<T>(Task operation) where T : Exception
    {
        try { await operation; }
        catch (T) { return; }
        throw new Exception($"Expected {typeof(T).Name}");
    }

    private static void Check(bool success, string message)
    {
        if (!success) throw new Exception(message);
    }
}
