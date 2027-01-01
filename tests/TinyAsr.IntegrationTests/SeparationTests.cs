using System.Buffers.Binary;
using System.Text.Json;
using TinyAsr.NET;
using TinyAsr.NET.Speakers;

internal static class SeparationTests
{
    private const string Meeting = "tests/fixtures/speech/en/ami-es2002a-full.wav";
    private const string Interview = "tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav";
    private const string Persian = "tests/fixtures/speech/fa/neyshekar_054756.wav";
    private const string English = "tests/fixtures/speech/en/jfk.wav";

    internal static async Task RunAsync(Action<string, byte[], int, int, int> writeWav)
    {
        var temp = Directory.CreateTempSubdirectory("TinyAsrSeparate-");
        try
        {
            await Reject<TinyAsrException>(() => SpeakerSeparator.CreateAsync(temp.FullName));
            var folder = Directory.CreateDirectory(Path.Combine(temp.FullName, "speakers"));
            File.WriteAllText(Path.Combine(folder.FullName, "separation.onnx"), "bad");
            await Reject<TinyAsrException>(() => SpeakerSeparator.CreateAsync(temp.FullName));
            await using var separator = await SpeakerSeparator.CreateAsync("models");
            var output = Path.Combine(temp.FullName, "pair");
            await Reject<ArgumentException>(() => separator.SeparateFileAsync(Meeting, output, new(Speakers: 3)));
            await Reject<ArgumentException>(() => separator.SeparateFileAsync(Meeting, output,
                new(TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(30))));
            await Reject<TinyAsrException>(() => separator.SeparateFileAsync("models/fa/model.tzf", output));
            var silence = Path.Combine(temp.FullName, "silence.wav");
            writeWav(silence, new byte[16001 * 2], 16000, 1, 1);
            var silent = await separator.SeparateFileAsync(silence, output);
            Check(silent.Silent && silent.Tracks.All(t => Read(t.Path).All(x => x == 0)), "Silence");
            Verify(silent, 16001);
            await Reject<IOException>(() => separator.SeparateFileAsync(silence, output));
            Console.WriteLine("PASS invalid assets and recording, unsupported count, silence and output collision");

            var uneven = await Measure(separator, temp.FullName, writeWav, "peak", Persian, English, false);
            var balanced = await Measure(separator, temp.FullName, writeWav, "balanced", Persian, English, true);
            var persian = await Measure(separator, temp.FullName, writeWav, "persian", Persian,
                "tests/fixtures/speech/fa/mana-48-76.wav", true);

            await Reject<TinyAsrException>(() => separator.SeparateFileAsync(Persian,
                Path.Combine(temp.FullName, "failed-recognition"), new(Language: "unknown")));
            Check(!Directory.Exists(Path.Combine(temp.FullName, "failed-recognition")), "Partial recognition output");

            var meeting = await separator.SeparateFileAsync(Meeting, Path.Combine(temp.FullName, "meeting"),
                new(TimeSpan.FromSeconds(552), TimeSpan.FromSeconds(560), "en"));
            Verify(meeting, 128000);
            Check(meeting.Tracks.All(t => t.Transcript?.Segments.Count > 0), "Missing meeting words");
            var interview = await separator.SeparateFileAsync(Interview, Path.Combine(temp.FullName, "interview"),
                new(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(18)));
            Verify(interview, 128000);
            Check(interview.Tracks.Any(t => t.Decision?.Language == "fa" && t.Transcript?.Segments.Count > 0),
                "Missing Persian interview words");
            var longRun = await separator.SeparateFileAsync(Meeting, Path.Combine(temp.FullName, "long"),
                new(TimeSpan.FromSeconds(510), TimeSpan.FromSeconds(570.63), Language: null));
            Verify(longRun, 970080);
            Console.WriteLine($"PASS meeting and interview intervals, long run {longRun.Frames} frames");
            var report = new { uneven, balanced, persian, meeting = Summary(meeting),
                interview = Summary(interview), longRun = Summary(longRun) };
            await File.WriteAllTextAsync("specs/011-speaker-separation/separation.json",
                JsonSerializer.Serialize(report, new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                    Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
                }) + Environment.NewLine);
            using var cancel = new CancellationTokenSource();
            var interrupted = Path.Combine(temp.FullName, "interrupted");
            var active = separator.SeparateFileAsync(Meeting, interrupted, cancellationToken: cancel.Token);
            await Task.Delay(100);
            cancel.Cancel();
            await Reject<OperationCanceledException>(() => active);
            Check(!Directory.Exists(interrupted) && !Directory.EnumerateDirectories(temp.FullName, ".separation-*").Any(),
                "Partial output");
            await Task.WhenAll(separator.DisposeAsync().AsTask(), separator.DisposeAsync().AsTask());
            await Reject<ObjectDisposedException>(() => separator.SeparateFileAsync(Meeting, interrupted));
            Check(SpeakerModel.Live == 0, "Leaked model");
            Console.WriteLine("PASS cancellation, atomic cleanup and disposal");
        }
        finally { temp.Delete(true); }
    }

    private static async Task<object> Measure(SpeakerSeparator separator, string directory,
        Action<string, byte[], int, int, int> writeWav, string name, string first, string second, bool matchEnergy)
    {
        var a = Read(first);
        var b = Read(second)[..a.Length];
        if (matchEnergy)
        {
            double ratio = Math.Sqrt(a.Sum(x => (double)x * x) / b.Sum(x => (double)x * x));
            for (int i = 0; i < b.Length; i++) b[i] *= (float)ratio;
            var gain = 0.9f / (a.Max(MathF.Abs) + b.Max(MathF.Abs));
            for (int i = 0; i < a.Length; i++)
            {
                a[i] *= gain;
                b[i] *= gain;
            }
        }
        else
        {
            Normalize(a);
            Normalize(b);
        }
        var signal = new byte[a.Length * 2];
        for (int i = 0; i < a.Length; i++)
            BinaryPrimitives.WriteInt16LittleEndian(signal.AsSpan(i * 2), (short)Math.Round((a[i] + b[i]) * 32768));
        var mix = Path.Combine(directory, name + ".wav");
        writeWav(mix, signal, 16000, 1, 1);
        var pair = await separator.SeparateFileAsync(mix, Path.Combine(directory, name), new(Language: null));
        Verify(pair, a.Length);
        var quality = SeparationScore.Measure(a, b, Read(mix), Read(pair.Tracks[0].Path), Read(pair.Tracks[1].Path));
        Console.WriteLine($"{name} {JsonSerializer.Serialize(quality)}");
        Check(quality.ImprovementDb > 0, $"No measured improvement over the {name} mixture");
        return new { quality, output = Summary(pair) };
    }

    private static object Summary(SeparationResult result) => new
    {
        result.Start, result.End, result.Frames, result.AmbiguousJoins, result.Silent,
        Tracks = result.Tracks.Select(t => new { Name = Path.GetFileName(t.Path), t.Decision?.Status,
            t.Decision?.Language, t.Decision?.Confidence, t.Transcript?.Text, Words = t.Transcript?.Segments.Count })
    };

    private static void Normalize(float[] audio)
    {
        var peak = audio.Max(x => Math.Abs(x));
        for (int i = 0; i < audio.Length; i++) audio[i] *= 0.45f / peak;
    }

    private static float[] Read(string path)
    {
        using var audio = new AudioFileReader(path);
        var samples = new List<float>();
        audio.Read(block => samples.AddRange(block.ToArray()), default);
        return samples.ToArray();
    }

    private static void Verify(SeparationResult result, int frames)
    {
        Check(result.Frames == frames && result.Tracks.Count == 2, "Track count and duration");
        foreach (var track in result.Tracks)
        {
            using var file = new AudioFileReader(track.Path);
            Check(file.SampleRate == 16000 && file.Duration == TimeSpan.FromSeconds(frames / 16000d), "File duration");
            Check(track.Transcript == null || track.Transcript.Segments.All(w => w.Start >= result.Start &&
                w.End <= result.End && w.End >= w.Start), "Original clock");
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
