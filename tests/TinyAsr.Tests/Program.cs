using TinyAsr.NET;
using TinyAsr.NET.Speakers;

static void Check(bool success, string name)
{
    if (!success) throw new Exception(name);
}

static void Reject<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new Exception($"Expected {typeof(T).Name}");
}

var options = new TinyAsrOptions { ModelPath = "models/fa/model.tzf" };
Check(options.Validate().VadModelPath == Path.GetFullPath("models/fa/silero_vad.onnx"), "VAD path");
Reject<ArgumentException>(() => (options with { Language = "fa,en" }).Validate());
Reject<ArgumentOutOfRangeException>(() => (options with { Threads = 0 }).Validate());
Reject<ArgumentOutOfRangeException>(() => (options with { MaximumConcurrentRequests = 0 }).Validate());
Reject<ArgumentException>(() => (options with { ModelPath = " " }).Validate());
var defaults = new TinyAsrOptions().Validate();
Check(defaults.ModelRoots!.Single() == Path.GetFullPath("models") && !defaults.DownloadMissingModels && defaults.Language == "auto",
    "Default model root and offline behavior");
var cache = new TinyAsrOptions { DownloadMissingModels = true }.Validate();
Check(cache.ModelRoots!.Single() == Path.GetFullPath("models") && cache.DownloadMissingModels,
    "Download into the default model root");
Check(options.Validate().Language == "fa", "Explicit model language");
Reject<ArgumentException>(() => (options with { Language = "auto" }).Validate());
Reject<ArgumentException>(() => (options with { DownloadMissingModels = true }).Validate());
Reject<ArgumentException>(() => (options with { ModelRoot = "models" }).Validate());
Reject<ArgumentException>(() => new TinyAsrOptions { ModelRoots = [] }.Validate());
Reject<ArgumentException>(() => new TinyAsrOptions { ModelRoot = "models", ModelRoots = ["other"] }.Validate());
Reject<ArgumentException>(() => new TinyAsrOptions { ModelRoots = ["models", " "] }.Validate());
Console.WriteLine("PASS options and paths");

var catalog = Directory.CreateTempSubdirectory("TinyAsrCatalog-");
try
{
    var root = catalog.FullName;
    var primary = Directory.CreateDirectory(Path.Combine(root, "en-ru-uk")).FullName;
    var alternate = Directory.CreateDirectory(Path.Combine(root, "en-es-it-pt")).FullName;
    var id = Guid.NewGuid().ToString("N");
    var active = Directory.CreateDirectory(Path.Combine(alternate, ".versions", id)).FullName;
    var preferred = Path.Combine(primary, "model.tzf");
    var fallback = Path.Combine(active, "model.tzf");

    void ExpectFailure(string code, TinyAsrError expected)
    {
        try { ModelCatalog.ResolvePath(root, code); }
        catch (TinyAsrException ex) when (ex.Error == expected) { return; }
        throw new Exception($"Expected {expected} for {code}");
    }

    ExpectFailure("unknown", TinyAsrError.UnsupportedLanguage);
    ExpectFailure("en", TinyAsrError.ModelNotFound);
    File.WriteAllText(Path.Combine(primary, "current"), "invalid");
    ExpectFailure("en", TinyAsrError.InvalidModel);
    Check(ModelCatalog.VerifiedPack([root], "en") == null, "Automatic lookup must tolerate damaged packs");
    File.Delete(Path.Combine(primary, "current"));

    foreach (var name in new[] { "model.tzf", "silero_vad.onnx" })
        File.Copy(Path.Combine("models/en-es-it-pt", name), Path.Combine(active, name));
    File.WriteAllText(Path.Combine(alternate, "current"), id);
    var detector = Directory.CreateDirectory(Path.Combine(root, "lid", ".versions", id));
    File.WriteAllText(Path.Combine(root, "lid", "current"), id);
    File.WriteAllBytes(Path.Combine(detector.FullName, "tinylid.bin"), []);
    Check(ModelCatalog.List(root).Single().ModelPath == fallback, "Detector cache is not a recognizer");
    Check(ModelCatalog.ResolvePath(root, "EN") == fallback, "English in alternate versioned pack");
    Check(ModelCatalog.ResolvePath(root, "it") == fallback, "Italian in alternate pack");

    File.Copy("models/en-ru-uk/model.tzf", preferred);
    Check(ModelCatalog.ResolvePath(root, "en") == fallback, "Missing preferred VAD");
    var vad = Path.Combine(primary, "silero_vad.onnx");
    File.Copy("models/en-ru-uk/silero_vad.onnx", vad);
    Check(ModelCatalog.ResolvePath(root, "en") == preferred, "Preferred English pack");
    Check(ModelCatalog.ResolvePath([alternate, primary], "en") == fallback, "Root order takes priority");
    Check(ModelCatalog.ResolvePath([Path.Combine(root, "missing"), primary], "en") == preferred, "Skip missing root");
    var renamed = Path.Combine(active, "external.tzf");
    File.Move(fallback, renamed);
    Check(ModelCatalog.ResolvePath(active, "en") == renamed, "Direct named model");
    File.Move(renamed, fallback);
    foreach (var path in new[] { preferred, vad })
    {
        using (var stream = File.Open(path, FileMode.Open, FileAccess.ReadWrite))
        {
            var firstByte = stream.ReadByte();
            stream.Position = 0;
            stream.WriteByte((byte)(firstByte ^ 1));
        }
        Check(ModelCatalog.ResolvePath(root, "en") == fallback, "Invalid preferred asset");
        File.Copy(Path.Combine("models/en-ru-uk", Path.GetFileName(path)), path, overwrite: true);
    }
    File.WriteAllText(Path.Combine(primary, "current"), "invalid");
    Check(ModelCatalog.ResolvePath(root, "en") == fallback, "Damaged preferred pointer");
    Check(ModelCatalog.VerifiedPack([root], "en") == fallback, "Automatic and manual resolution agree");
    Console.WriteLine("PASS installed model priority, versioned fallback, missing assets and corrupt pairs");
}
finally { catalog.Delete(recursive: true); }

using (var audio = new SpeakerAudio("tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav", default))
using (var source = new AudioFileReader("tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav"))
{
    var block = new float[39960];
    int total = 0;
    int count;
    while ((count = audio.Read(block)) > 0) total += count;
    Check(total == (int)Math.Round(source.Duration.TotalSeconds * 16000), "Complete speaker input");
}
Console.WriteLine("PASS speaker audio block boundaries");

float[] firstPair = [0, 1, 0, 1, 1, 0, 1, 0];
float[] swappedPair = [-1, 0, -1, 0, 0, 1, 0, 1];
Check(!SeparationAlignment.Align(firstPair, swappedPair, 2), "Confident track match");
Check(swappedPair.SequenceEqual(firstPair), "Track permutation and polarity");
Check(SeparationAlignment.Align(new float[8], new float[8], 2), "Ambiguous silence");
Console.WriteLine("PASS separation alignment and ambiguity");

var fixedWindow = new TinyAsrWindowOptions();
Check(fixedWindow.WindowSeconds == 8 && !fixedWindow.Adaptive, "Default window");
new TinyAsrWindowOptions(30).Validate();
new TinyAsrWindowOptions(60).Validate();
Reject<ArgumentOutOfRangeException>(() => new TinyAsrWindowOptions(0).Validate());
Reject<ArgumentOutOfRangeException>(() => new TinyAsrWindowOptions(61).Validate());
Reject<ArgumentException>(() => new TinyAsrWindowOptions(30, Adaptive: true).Validate());
Reject<ArgumentException>(() => new TinyAsrWindowOptions(MaxWindowSeconds: 60).Validate());
Reject<ArgumentOutOfRangeException>(() => new TinyAsrWindowOptions(Adaptive: true, MaxWindowSeconds: 45).Validate());
foreach (var limit in new[] { 40, 60 })
{
    var adaptive = new TinyAsrWindowOptions(Adaptive: true, MaxWindowSeconds: limit);
    adaptive.Validate();
    int seconds = adaptive.WindowSeconds;
    var sizes = new List<int> { seconds };
    while (seconds < limit)
    {
        seconds = adaptive.NextSeconds(seconds);
        sizes.Add(seconds);
    }
    int[] expected = limit == 40 ? [8, 13, 18, 23, 28, 33, 38, 40] :
        [8, 13, 18, 23, 28, 33, 38, 43, 48, 53, 58, 60];
    Check(sizes.SequenceEqual(expected), $"Adaptive growth to {limit}");
}
Console.WriteLine("PASS fixed and adaptive TinyLID window options");

static float[] Convert(float[] input, int rate, int chunkSize)
{
    var result = new List<float>();
    var converter = new AudioConverter(rate, data => result.AddRange(data.ToArray()));
    for (int i = 0; i < input.Length; i += chunkSize)
        converter.Push(input.AsMemory(i, Math.Min(input.Length - i, chunkSize)));
    converter.Finish();
    Check(converter.BufferBytes <= 100000, "Bounded converter buffers");
    return result.ToArray();
}

foreach (int rate in new[] { 8000, 16000, 44100, 48000, 192000 })
{
    var samples = Enumerable.Range(0, rate).Select(i => MathF.Sin(2 * MathF.PI * 440 * i / rate)).ToArray();
    var whole = Convert(samples, rate, samples.Length);
    var split = Convert(samples, rate, 137);
    Check(whole.Length == 16000 && whole.SequenceEqual(split), $"Resampling at {rate}");
    if (rate == 16000) Check(whole.SequenceEqual(samples), "Direct input changed");
}
var highTone = Enumerable.Range(0, 48000).Select(i => MathF.Sin(2 * MathF.PI * 12000 * i / 48000)).ToArray();
Check(Convert(highTone, 48000, 1024)[100..^100].Max(Math.Abs) < 0.02, "Aliasing");
foreach (float invalid in new[] { float.NaN, float.PositiveInfinity, -1.1f, 1.1f })
    Reject<TinyAsrException>(() => Convert([invalid], 16000, 1));
Console.WriteLine("PASS conversion, phase continuity, anti-aliasing and invalid samples");

var words = new[] { new TinyAsrSegment("می‌روم", default, default, false),
    new TinyAsrSegment("،", default, default, true), new TinyAsrSegment("خانه", default, default, false) };
Check(TinyAsrResult.ComposeText(words) == "می‌روم، خانه", "Unicode or join lost");
Console.WriteLine("PASS Persian spacing");

var replay = new TinyAsrTranscript();
var updates = TinyAsrUpdate.Parse("""
    [
      {"type":"partial","open":[{"text":"اول","start":0,"end":0.1}],"tail":[]},
      {"type":"partial","open":[{"text":"دوم","start":0,"end":0.1}],"tail":[]},
      {"type":"commit","words":[{"text":"دوم","start":0,"end":0.1}]},
      {"type":"commit","words":[{"text":"دوم","start":0.2,"end":0.3}]}
    ]
    """);
foreach (var update in updates) replay.Apply(update);
Check(replay.Text == "دوم دوم", "Partial replacement or repeated words");
replay.Apply(new TinyAsrUpdate(TinyAsrUpdateKind.Replace, words, []));
Check(replay.Text == "می‌روم، خانه", "Final replacement");
Console.WriteLine("PASS streaming replay and replacement");

Check(Accuracy.Normalize("كِتاب‌هاي ۲۵،") == "کتابهای 25", "Persian normalization");
var score = Accuracy.Count("یک دو سه", "یک سه چهار");
Check(score.WordErrors == 2 && score.Words == 3, "Word edit distance");
Check(Accuracy.Count("الف", "الف").CharacterErrors == 0, "Character equality");
Check(Accuracy.Count("🙂", "").Characters == 1, "Unicode scalar count");
Console.WriteLine("PASS scoring and Persian normalization");

var temp = Path.GetTempFileName();
try
{
    foreach (int bits in new[] { 8, 16, 24, 32 })
    {
        using (var output = new BinaryWriter(File.Create(temp)))
        {
            int frame = bits / 8;
            output.Write("RIFF"u8);
            output.Write(46 + frame + frame % 2);
            output.Write("WAVEJUNK"u8);
            output.Write(1);
            output.Write((short)0);
            output.Write("fmt "u8);
            output.Write(16);
            output.Write((short)1);
            output.Write((short)1);
            output.Write(16000);
            output.Write(16000 * frame);
            output.Write((short)frame);
            output.Write((short)bits);
            output.Write("data"u8);
            output.Write(frame);
            output.Write(new byte[frame - 1]);
            output.Write((byte)128);
            if (frame % 2 == 1) output.Write((byte)0);
        }
        using var reader = new AudioFileReader(temp);
        reader.Read(input => Check(input.Span[0] == (bits == 8 ? 0 : -1), $"PCM {bits}"), default);
    }
    var valid = File.ReadAllBytes(temp);
    foreach (int offset in new[] { 0, 4, 30, 34, 38, 42, 44, 50 })
    {
        var broken = (byte[])valid.Clone();
        broken[offset] ^= 0x7f;
        File.WriteAllBytes(temp, broken);
        Reject<TinyAsrException>(() => new AudioFileReader(temp).Dispose());
    }
    File.WriteAllBytes(temp, valid[..^1]);
    Reject<TinyAsrException>(() => new AudioFileReader(temp).Dispose());
    Console.WriteLine("PASS PCM bit depths, metadata padding and malformed WAV");
}
finally
{
    File.Delete(temp);
}
