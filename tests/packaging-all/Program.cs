using TinyAsr.NET;
using TinyAsr.NET.Speakers;

if (args.Length != 6) throw new ArgumentException("Supply five WAV files and an external model root.");
var root = Path.GetFullPath(args[5]);
if (root == Path.GetFullPath("models"))
{
    await using var defaults = await TinyAsrEngine.CreateAsync();
    if (defaults.Options.ModelRoots?.Single() != root || (await defaults.TranscribeFileAsync(args[1])).Language != "en")
        throw new InvalidDataException("Incorrect default model root.");
    await using var defaultDetector = await TinyAsrLanguageDetector.CreateAsync();
    await using var defaultDiarizer = await SpeakerDiarizer.CreateAsync();
    await using var defaultSeparator = await SpeakerSeparator.CreateAsync();
    Console.WriteLine("PASS default model directory for all four factories");
}
string[] languages = ["fa", "en", "ar", "de", "it"];
for (int i = 0; i < languages.Length; i++)
{
    var code = languages[i];
    string path = ModelCatalog.ResolvePath(root, code);
    await using var engine = await TinyAsrEngine.CreateAsync(new() { ModelRoot = root, Language = code, Threads = 4 });
    if (engine.Options.ModelPath != path) throw new InvalidDataException($"Model path mismatch for {code}");
    var result = await engine.TranscribeFileAsync(args[i]);
    if (string.IsNullOrWhiteSpace(result.Text)) throw new InvalidDataException($"No text for {code}");
    Console.WriteLine($"{code} {result.Text}");
}
// The Italian pack also recognizes English. Exercise this with no preferred pack in the search path.
var shared = Path.Combine(root, "en-es-it-pt");
await using (var english = await TinyAsrEngine.CreateAsync(new()
{
    ModelRoots = [Path.Combine(root, "missing"), shared],
    Language = "en"
}))
{
    var result = await english.TranscribeFileAsync(args[1]);
    if (english.Options.ModelPath != Path.Combine(shared, "model.tzf") || !result.Text.Contains("Americans"))
        throw new InvalidDataException("English fallback failed.");
    Console.WriteLine($"EnEsItPt English {result.Text}");
}
await using var lid = await TinyAsrLanguageDetector.CreateAsync(root);
var decision = await lid.DetectFileAsync(args[1]);
Console.WriteLine($"TinyLID {decision.Language} {decision.Status}");
if (decision.Language != "en") throw new InvalidDataException("Expected English.");
Console.WriteLine(typeof(SpeakerDiarizer).Assembly.GetName().Name);

string[] roots = new[] { "missing", "lid", "speakers", "fa", "en-ru-uk" }.Select(dir => Path.Combine(root, dir)).ToArray();
await using var detector = await TinyAsrLanguageDetector.CreateAsync(roots);
var englishTurn = (await detector.TranscribeFileAsync(args[1])).Single();
if (englishTurn.Decision.Language != "en" || string.IsNullOrWhiteSpace(englishTurn.Transcript?.Text))
    throw new InvalidDataException("External TinyLID or English model failed.");
await using var diarizer = await SpeakerDiarizer.CreateAsync(roots);
var turns = await diarizer.TranscribeMeetingAsync(args[0], new(1, Language: "fa"));
if (!turns.Any(t => t.Language == "fa" && !string.IsNullOrWhiteSpace(t.Text)))
    throw new InvalidDataException("External meeting models failed.");
await using var separator = await SpeakerSeparator.CreateAsync(roots);
var destination = Path.Combine(Path.GetTempPath(), "TinyAsr-" + Guid.NewGuid().ToString("N"));
var pair = await separator.SeparateFileAsync(args[1], destination, new(End: TimeSpan.FromSeconds(4), Language: "en"));
try
{
    if (pair.Tracks.Count != 2 || !pair.Tracks.Any(t => !string.IsNullOrWhiteSpace(t.Transcript?.Text)))
        throw new InvalidDataException("External speaker separation failed.");
}
finally { Directory.Delete(destination, recursive: true); }
Console.WriteLine("PASS external TinyLID, speaker diarization, meeting transcript and separation");
