using TinyAsr.NET;
using TinyAsr.NET.Speakers;

if (args.Length != 5) throw new ArgumentException("Supply Persian, English, Arabic, German and Italian WAV files.");
var root = Path.Combine(AppContext.BaseDirectory, "models");
string[] languages = ["fa", "en", "ar", "de", "it"];
for (int i = 0; i < languages.Length; i++)
{
    var code = languages[i];
    string path = ModelCatalog.ResolvePath(root, code);
    await using var engine = await TinyAsrEngine.CreateAsync(new() { ModelPath = path, Language = code, Threads = 4 });
    var result = await engine.TranscribeFileAsync(args[i]);
    if (string.IsNullOrWhiteSpace(result.Text)) throw new InvalidDataException($"No text for {code}");
    Console.WriteLine($"{code} {result.Text}");
}
await using var lid = await TinyAsrLanguageDetector.CreateAsync(root);
var decision = await lid.DetectFileAsync(args[1]);
Console.WriteLine($"TinyLID {decision.Language} {decision.Status}");
if (decision.Language != "en") throw new InvalidDataException("Expected English.");
Console.WriteLine(typeof(SpeakerDiarizer).Assembly.GetName().Name);
