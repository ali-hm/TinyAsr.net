using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TinyAsr.NET;
using TinyAsr.NET.Speakers;

internal static class SpeakerCommands
{
    internal static async Task<int> RunAsync(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        using var cancel = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancel.Cancel(); };
        try
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 1; i < args.Length; i++)
            {
                var key = args[i];
                if (key == "--json")
                {
                    if (!values.TryAdd(key, "")) throw new ArgumentException("Duplicate --json.");
                    continue;
                }
                if (key is not ("--root" or "--input" or "--speakers" or "--language") ||
                    i + 1 == args.Length || args[i + 1].StartsWith("--") || !values.TryAdd(key, args[++i]))
                    throw new ArgumentException($"Invalid or repeated option {key}.");
            }
            if (!values.TryGetValue("--input", out var path)) throw new ArgumentException("Provide --input WAV.");
            int? count = null;
            if (values.TryGetValue("--speakers", out var text))
            {
                if (!int.TryParse(text, out int n) || n is < 1 or > 16)
                    throw new ArgumentException("Provide a speaker count from 1 to 16.");
                count = n;
            }
            var language = values.GetValueOrDefault("--language");
            await using var diarizer = await SpeakerDiarizer.CreateAsync(values.GetValueOrDefault("--root", "models"),
                cancellationToken: cancel.Token);
            var turns = await diarizer.DiarizeFileAsync(path, count, language, cancel.Token);
            if (values.ContainsKey("--json"))
            {
                var settings = new JsonSerializerOptions(JsonSerializerDefaults.Web)
                {
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                    Converters = { new JsonStringEnumConverter() }
                };
                Console.WriteLine(JsonSerializer.Serialize(turns, settings));
            }
            else
                foreach (var turn in turns)
                    Console.WriteLine($"{turn.Start}–{turn.End} {turn.Speaker} {turn.Decision?.Language ?? turn.Transcript?.Language} {turn.Decision?.Status} {turn.Transcript?.Text}");
            return 0;
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }
        catch (Exception ex) when (ex is TinyAsrException or IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }
}
