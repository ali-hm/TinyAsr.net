using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using TinyAsr.NET;

internal static class Accuracy
{
    internal sealed record Score(int WordErrors, int Words, int CharacterErrors, int Characters);
    private sealed record Clip(string File, string Category, string Reference, string Text, Score Raw, Score Normalized);

    internal static async Task RunAsync(string output)
    {
        const string root = "tests/fixtures/speech";
        var clips = new List<Clip>();
        var others = new List<object>();
        foreach (var language in new[] { "fa", "en", "de", "ar", "it" })
        {
            var model = ModelCatalog.ResolvePath("models", language);
            await using var engine = await TinyAsrEngine.CreateAsync(new() { ModelPath = model, Language = language, Threads = 4 });
            foreach (var path in Directory.GetFiles(Path.Combine(root, language), "*.wav").Order(StringComparer.Ordinal))
            {
                // Long meetings and the unreferenced interview have separate checks.
                if (Path.GetFileName(path) is "ami-es2002a-full.wav" or "ami-es2002b-3min.wav" or "wikimedia-advocacy-interview.wav")
                    continue;
                var result = await engine.TranscribeFileAsync(path);
                string name = Path.GetFileName(path);
                if (language != "fa")
                {
                    var referencePath = Path.ChangeExtension(path, ".txt");
                    var reference = File.Exists(referencePath) ? File.ReadAllText(referencePath).Trim() : null;
                    if (language == "ar" && (!result.Text.Contains("الحمص") || !result.Text.Contains("خوخ")))
                        throw new Exception("Missing Arabic reference keywords.");
                    if (string.IsNullOrWhiteSpace(result.Text))
                        throw new Exception($"No speech recognized for {name}");
                    others.Add(new { language, model, name, reference, result.Text, seconds = result.AudioDuration.TotalSeconds });
                    continue;
                }

                var expected = File.ReadAllText(Path.ChangeExtension(path, ".txt")).Trim();
                var category = name switch
                {
                    "neyshekar_000986.wav" or "neyshekar_002127.wav" or "neyshekar_003343.wav" or "neyshekar_010274.wav" => "code-switching",
                    "neyshekar_000112.wav" or "neyshekar_000141.wav" => "numbers",
                    "neyshekar_054756.wav" or "neyshekar_056004.wav" or "neyshekar_000204.wav" => "names",
                    "neyshekar_049054.wav" or "neyshekar_047788.wav" or "neyshekar_026145.wav" => "conversational",
                    _ => "formal"
                };
                clips.Add(Measure(name, category, expected, result.Text));
                if (name == "neyshekar_054756.wav")
                {
                    using var file = new AudioFileReader(path);
                    var samples = new List<float>();
                    file.Read(block => samples.AddRange(block.ToArray()), default);
                    // Fixed-seed additive noise is a controlled derivative of real speech.
                    var random = new Random(621);
                    var noisy = samples.Select(x => Math.Clamp(x + (random.NextSingle() - 0.5f) * 0.04f, -1, 1)).ToArray();
                    var noisyResult = await engine.TranscribeAsync(noisy, 16000);
                    clips.Add(Measure(name, "noise", expected, noisyResult.Text));
                }
            }
        }

        var groups = clips.GroupBy(x => x.Category).Select(g => Summarize(g.Key, g)).Append(Summarize("overall", clips)).ToArray();
        var report = new { revision = ModelCatalog.Revision, clips, groups, otherLanguages = others };
        var settings = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        await File.WriteAllTextAsync(output, JsonSerializer.Serialize(report, settings) + Environment.NewLine);
        foreach (var group in groups) Console.WriteLine(JsonSerializer.Serialize(group));
        Console.WriteLine($"PASS {clips.Count} Persian evaluations and {others.Count} other recordings");
    }

    private static Clip Measure(string file, string category, string expected, string actual) =>
        new(file, category, expected, actual, Count(expected, actual), Count(Normalize(expected), Normalize(actual)));

    private static object Summarize(string category, IEnumerable<Clip> group)
    {
        static object Aggregate(IEnumerable<Score> input)
        {
            var scores = input.ToArray();
            int words = scores.Sum(x => x.Words), chars = scores.Sum(x => x.Characters);
            int wordErrors = scores.Sum(x => x.WordErrors), characterErrors = scores.Sum(x => x.CharacterErrors);
            return new { words, chars, wordErrors, characterErrors, wer = (double)wordErrors / words, cer = (double)characterErrors / chars };
        }
        return new { category, clips = group.Count(), raw = Aggregate(group.Select(x => x.Raw)), normalized = Aggregate(group.Select(x => x.Normalized)) };
    }

    internal static string Normalize(string text)
    {
        var normalized = text.Normalize().ToLowerInvariant().Replace('ي', 'ی').Replace('ك', 'ک').Replace("\u200c", "");
        normalized = Regex.Replace(normalized, @"[\p{P}\p{M}]", "");
        for (int i = 0; i < 10; i++)
            normalized = normalized.Replace((char)('۰' + i), (char)('0' + i)).Replace((char)('٠' + i), (char)('0' + i));
        return Regex.Replace(normalized, @"\s+", " ").Trim();
    }

    internal static Score Count(string reference, string actual)
    {
        var words = reference.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var actualWords = actual.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var chars = reference.EnumerateRunes().ToArray();
        return new(Distance(words, actualWords), words.Length,
            Distance(chars, actual.EnumerateRunes().ToArray()), chars.Length);
    }

    private static int Distance<T>(T[] expected, T[] actual)
    {
        var row = Enumerable.Range(0, actual.Length + 1).ToArray();
        for (int i = 1; i <= expected.Length; i++)
        {
            int diagonal = row[0];
            row[0] = i;
            for (int j = 1; j <= actual.Length; j++)
            {
                int previous = row[j];
                var cost = EqualityComparer<T>.Default.Equals(expected[i - 1], actual[j - 1]) ? 0 : 1;
                row[j] = Math.Min(diagonal + cost, Math.Min(row[j - 1], previous) + 1);
                diagonal = previous;
            }
        }
        return row[^1];
    }
}
