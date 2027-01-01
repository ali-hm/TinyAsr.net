using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Text;
using TinyAsr.NET;
using TinyAsr.NET.Native;

Console.OutputEncoding = Encoding.UTF8;
if (args.FirstOrDefault() == "--benchmark")
{
    await Benchmark.RunAsync(args[1..]);
    return;
}
var required = new List<string> { Path.Combine(AppContext.BaseDirectory, NativeLibraryResolver.LibraryName) };
if (args.Contains("--meeting-transcript"))
{
    required.AddRange(["models/speakers/segmentation.onnx", "models/speakers/embedding.onnx",
        "models/speakers/separation.onnx", "models/lid/tinylid.bin", "models/lid/silero_vad.onnx",
        "models/fa/model.tzf", "models/fa/silero_vad.onnx", "models/en-ru-uk/model.tzf", "models/en-ru-uk/silero_vad.onnx"]);
}
else if (args.Contains("--separation"))
{
    required.AddRange(["models/speakers/separation.onnx", "models/lid/tinylid.bin", "models/lid/silero_vad.onnx",
        "models/fa/model.tzf", "models/fa/silero_vad.onnx", "models/en-ru-uk/model.tzf", "models/en-ru-uk/silero_vad.onnx"]);
}
else if (args.Contains("--speakers"))
{
    required.AddRange(["models/speakers/segmentation.onnx", "models/speakers/embedding.onnx",
        "models/lid/tinylid.bin", "models/lid/silero_vad.onnx", "models/fa/model.tzf", "models/en-ru-uk/model.tzf"]);
}
else if (args.Contains("--lid") || args.Contains("--lid-windows"))
{
    required.AddRange(["models/lid/tinylid.bin", "models/lid/silero_vad.onnx"]);
}
else if (args.Contains("--meetings"))
{
    required.AddRange(["models/en-ru-uk/model.tzf", "models/en-ru-uk/silero_vad.onnx"]);
}
else
{
    required.AddRange(["models/fa/model.tzf", "models/fa/silero_vad.onnx"]);
    if (!args.Contains("--quality") && !args.Contains("--stream"))
        required.Add("tests/native/fixtures/persian-digits.wav");
}
var missing = required.Where(path => !File.Exists(path)).ToArray();
if (missing.Length != 0)
{
    var suite = args.Contains("--meeting-transcript") ? "meeting transcript" : args.Contains("--separation") ? "speaker separation" : args.Contains("--speakers") ? "speaker diarization" : args.Contains("--lid") || args.Contains("--lid-windows") ? "TinyLID" : args.Contains("--stream") ? "streaming and VAD" :
        args.Contains("--quality") ? "corpus accuracy" :
        args.Contains("--meetings") ? "meetings" :
        "Persian recognition, reuse, cancellation, disposal, concurrency and pack switching";
    Console.Error.WriteLine($"SKIP {suite}. Missing {string.Join(", ", missing)}. Required validation outstanding.");
    Environment.ExitCode = 2;
    return;
}
if (args.Contains("--meeting-transcript"))
{
    await MeetingTests.RunAsync();
    return;
}
if (args.Contains("--separation"))
{
    await SeparationTests.RunAsync(WriteWav);
    return;
}
if (args.Contains("--speakers"))
{
    await SpeakerTests.RunAsync(WriteWav);
    return;
}
if (args.Contains("--lid-windows"))
{
    await LanguageTests.RunWindowsAsync(WriteWav);
    return;
}
if (args.Contains("--lid"))
{
    await LanguageTests.RunAsync(WriteWav);
    return;
}
if (args.Contains("--meetings"))
{
    await using var meetingEngine = await TinyAsrEngine.CreateAsync(new()
    {
        ModelPath = ModelCatalog.ResolvePath("models", "en"), Language = "en", Threads = 4
    });
    foreach (var name in new[] { "ami-es2002a-full", "ami-es2002b-3min" })
    {
        var path = $"tests/fixtures/speech/en/{name}";
        var result = await meetingEngine.TranscribeFileAsync(path + ".wav");
        var annotations = File.ReadLines(path + ".tsv").Skip(1).Select(line => line.Split('\t')).ToArray();
        var speakers = annotations.Select(row => row[2]).Distinct().Count();
        Check(speakers >= 3 && result.Segments.Count > 0 && result.AudioDuration.TotalMinutes >= 3, name);
        Console.WriteLine($"PASS {name} {result.AudioDuration}, {speakers} reference speakers, {result.Segments.Count} recognized words");
        Console.WriteLine(result.Text[..Math.Min(result.Text.Length, 120)]);
    }
    return;
}
if (args.Contains("--quality"))
{
    await Accuracy.RunAsync("specs/006-integration-cpu-benchmarks/quality.json");
    return;
}
if (args.Contains("--stream"))
{
    await StreamingTests.RunAsync();
    return;
}
const string reference = "یک دو سه چهار پنج شش هفت هشت نه صفر";
const string fixture = "tests/native/fixtures/persian-digits.wav";
var options = new TinyAsrOptions { ModelPath = "models/fa/model.tzf", Threads = 4 };
var scratch = Directory.CreateTempSubdirectory("TinyAsrTests-");

static void Check(bool success, string message)
{
    if (!success) throw new Exception(message);
}

static async Task Failed(Task task, TinyAsrError expected)
{
    try { await task; }
    catch (TinyAsrException ex) when (ex.Error == expected) { return; }
    throw new Exception($"Expected {expected}");
}

static async Task Cancelled(Task task)
{
    try { await task; }
    catch (OperationCanceledException) { return; }
    throw new Exception("Expected cancellation.");
}

static string Words(TinyAsrResult result) => result.Text.Replace("،", "").Replace(".", "").Trim();

static void WriteWav(string path, byte[] pcm, int rate, int channels, int copies = 1)
{
    using var writer = new BinaryWriter(File.Create(path));
    writer.Write("RIFF"u8);
    writer.Write(36 + pcm.Length * copies);
    writer.Write("WAVEfmt "u8);
    writer.Write(16);
    writer.Write((short)1);
    writer.Write((short)channels);
    writer.Write(rate);
    writer.Write(rate * channels * 2);
    writer.Write((short)(channels * 2));
    writer.Write((short)16);
    writer.Write("data"u8);
    writer.Write(pcm.Length * copies);
    for (int i = 0; i < copies; i++) writer.Write(pcm);
}

try
{
    var data = File.ReadAllBytes(fixture)[44..];
    var samples = new float[data.Length / 2];
    for (int i = 0; i < samples.Length; i++)
        samples[i] = BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i * 2)) / 32768f;

    var second = Path.Combine(scratch.FullName, "second.wav");
    WriteWav(second, data[..(16000 * 2 * 6)], 16000, 1);
    var stereo = Path.Combine(scratch.FullName, "stereo.wav");
    var stereoPcm = new byte[data.Length * 4];
    for (int i = 0; i < samples.Length; i++)
    {
        for (int j = 0; j < 4; j++)
            data.AsSpan(i * 2, 2).CopyTo(stereoPcm.AsSpan(i * 8 + j * 2));
    }
    WriteWav(stereo, stereoPcm, 32000, 2);

    await Failed(TinyAsrEngine.CreateAsync(options with { ModelPath = "missing.tzf" }), TinyAsrError.ModelNotFound);
    await Failed(TinyAsrEngine.CreateAsync(options with { VadModelPath = "missing.onnx" }), TinyAsrError.ModelNotFound);
    await Failed(TinyAsrEngine.CreateAsync(options with { NativeLibraryPath = "missing.dll" }), TinyAsrError.NativeLibraryNotFound);
    await Failed(TinyAsrEngine.CreateAsync(options with { NativeLibraryPath = fixture }), TinyAsrError.NativeInitializationFailed);
    await Failed(TinyAsrEngine.CreateAsync(options with { ModelPath = fixture, VadModelPath = "models/fa/silero_vad.onnx" }), TinyAsrError.InvalidModel);
    await Failed(TinyAsrEngine.CreateAsync(options with { Language = "en" }), TinyAsrError.UnsupportedLanguage);
    Check(ModelHandle.Loads == ModelHandle.Releases, "Failed initialization leaked a model");
    Console.WriteLine("PASS initialization failures and cleanup");

    int loads = ModelHandle.Loads, releases = ModelHandle.Releases;
    await using (var engine = await TinyAsrEngine.CreateAsync(options))
    {
        var first = await engine.TranscribeFileAsync(fixture);
        var shortBufferBytes = engine.PeakAudioBufferBytes;
        var other = await engine.TranscribeFileAsync(second);
        Check(Words(first) == reference && Words(other) == "یک دو سه", "Persian files");
        Check(first.AudioDuration == TimeSpan.FromSeconds(20) && first.ProcessingDuration > TimeSpan.Zero, "Durations");
        Check(first.Segments.Count == 10 && first.Language == "fa", "Timed words and language");
        Console.WriteLine($"PASS two files. {first.Text} / {other.Text}");
        var memory = await engine.TranscribeAsync(samples, 16000);
        Check(memory.Text == first.Text && memory.Segments.SequenceEqual(first.Segments), "Memory parity");
        var converted = await engine.TranscribeFileAsync(stereo);
        Check(Words(converted) == reference && converted.AudioDuration == first.AudioDuration, "Stereo conversion");
        Console.WriteLine("PASS memory parity and 32 kHz stereo WAV");

        await Failed(engine.TranscribeFileAsync("unknown.wav"), TinyAsrError.InvalidAudio);
        await Failed(engine.TranscribeFileAsync(options.ModelPath), TinyAsrError.InvalidAudio);
        await Failed(engine.TranscribeAsync(new float[] { 0, float.NaN }, 16000), TinyAsrError.InvalidAudio);
        Check(Words(await engine.TranscribeFileAsync(second)) == "یک دو سه", "Recovery");
        Console.WriteLine("PASS invalid audio and recovery");

        using var cancel = new CancellationTokenSource();
        var before = engine.SubmittedSamples;
        var active = engine.TranscribeFileAsync(fixture, cancel.Token);
        var queued = engine.TranscribeFileAsync(fixture, cancel.Token);
        Check(engine.ActiveRequests == 1, "Request limit");
        Check(SpinWait.SpinUntil(() => engine.SubmittedSamples > before, TimeSpan.FromSeconds(5)), "No audio submitted");
        cancel.Cancel();
        await Cancelled(queued);
        await Cancelled(active);
        Check(engine.SubmittedSamples - before < samples.Length, "Cancellation consumed the whole recording");
        Check(Words(await engine.TranscribeFileAsync(second)) == "یک دو سه", "Reuse after cancellation");
        Console.WriteLine("PASS active and queued cancellation, request bound and reuse");

        var previousContext = SynchronizationContext.Current;
        using var ui = new TestContext();
        SynchronizationContext.SetSynchronizationContext(ui);
        Task<TinyAsrResult> uiRequest;
        try
        {
            uiRequest = engine.TranscribeFileAsync(fixture);
            ui.Post(_ => Check(!uiRequest.IsCompleted, "Inference blocked the caller"), null);
            ui.PumpOnce();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
        }
        Check(Words(await uiRequest) == reference, "UI transcription");
        Console.WriteLine("PASS synchronization context processed input during inference");

        if (args.Contains("--long"))
        {
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            process.Refresh();
            Console.WriteLine($"Short peak process working set {process.PeakWorkingSet64}, transcript UTF-8 bytes {Encoding.UTF8.GetByteCount(first.Text)}");
            var hour = Path.Combine(scratch.FullName, "hour.wav");
            WriteWav(hour, data, 16000, 1, 180);
            var prior = engine.PeakAudioBufferBytes;
            var longRun = await engine.TranscribeFileAsync(hour);
            var expected = string.Join(" ", Enumerable.Repeat(reference, 180));
            Check(longRun.AudioDuration == TimeSpan.FromHours(1), "Hour duration");
            Check(Words(longRun) == expected, $"Long transcript mismatch. {longRun.Segments.Count} words");
            Check(engine.PeakAudioBufferBytes == prior, "Long file increased the audio buffer bound");
            Console.WriteLine($"PASS one-hour WAV, {longRun.Segments.Count} words, {longRun.ProcessingDuration}");
            Console.WriteLine($"PCM16 mono buffers {shortBufferBytes} bytes, peak across formats {prior} bytes");
            process.Refresh();
            Console.WriteLine($"Hour peak process working set {process.PeakWorkingSet64}, transcript UTF-8 bytes {Encoding.UTF8.GetByteCount(longRun.Text)}");
        }
        Check(ModelHandle.Loads == loads + 1 && ModelHandle.Releases == releases, "Unexpected reload");
    }
    Check(ModelHandle.Releases == releases + 1, "Model release count");
    Console.WriteLine("PASS one model load and one release across all requests");

    await using (var engine = await TinyAsrEngine.CreateAsync(options with { MaximumConcurrentRequests = 2 }))
    {
        var requests = new[] { engine.TranscribeFileAsync(fixture), engine.TranscribeFileAsync(fixture) };
        Check(engine.ActiveRequests == 2, "Two concurrent requests");
        var results = await Task.WhenAll(requests);
        Check(results.All(result => Words(result) == reference), "Concurrent recognition");
        Console.WriteLine("PASS two simultaneous contexts on one model");
        var pending = engine.TranscribeFileAsync(fixture);
        var disposals = new[] { engine.DisposeAsync().AsTask(), engine.DisposeAsync().AsTask() };
        await Task.WhenAll(disposals);
        await Cancelled(pending);
        try { await engine.TranscribeFileAsync(fixture); throw new Exception("Disposed engine accepted work"); }
        catch (ObjectDisposedException) { }
        Console.WriteLine("PASS concurrent disposal and rejection after shutdown");
    }
    await using (var fa = await TinyAsrEngine.CreateAsync(options))
    await using (var en = await TinyAsrEngine.CreateAsync(options with { ModelPath = "models/en-ru-uk/model.tzf", Language = "en" }))
    {
        var results = await Task.WhenAll(fa.TranscribeFileAsync(fixture), en.TranscribeFileAsync(fixture));
        Check(Words(results[0]) == reference && results[1].Language == "en", "Independent engines");
        Console.WriteLine("PASS independent fa and en models processing the same input concurrently");
    }
    Check(ModelHandle.Loads == ModelHandle.Releases, "Leaked models");
    await ModelTests.RunAsync(Path.Combine(scratch.FullName, "packs"), fixture);
}
finally
{
    scratch.Delete(recursive: true);
}

sealed class TestContext : SynchronizationContext, IDisposable
{
    private readonly BlockingCollection<Action> callbacks = new();
    public override void Post(SendOrPostCallback callback, object? state) => callbacks.Add(() => callback(state));
    internal void PumpOnce() => callbacks.Take()();
    public void Dispose() => callbacks.Dispose();
}
