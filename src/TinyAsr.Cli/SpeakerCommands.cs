using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TinyAsr.NET;
using TinyAsr.NET.Speakers;

internal static class SpeakerCommands
{
    internal static async Task<int> RunAsync(string[] args, bool autoDownload)
    {
        Console.OutputEncoding = Encoding.UTF8;
        using var cancel = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancel.Cancel(); };
        try
        {
            bool meeting = args[0] is "meeting" or "auto";
            bool separate = args[0] == "separate";
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 1; i < args.Length; i++)
            {
                var key = args[i];
                if (Commands.TryInput(values, key)) continue;
                if (key is "--json" or "--offline" or "--download-missing" || (!meeting && key == "--no-transcript"))
                {
                    if (!values.TryAdd(key, "")) throw new ArgumentException($"Duplicate {key}.");
                    continue;
                }
                bool supported = key is "--root" or "--input" or "--speakers" or "--language" ||
                    (meeting && key == "--names") ||
                    (separate && key is "--output" or "--start" or "--end");
                if (!supported ||
                    i + 1 == args.Length || args[i + 1].StartsWith("--") || !values.TryAdd(key, args[++i]))
                    throw new ArgumentException($"Invalid or repeated option {key}.");
            }
            if (!values.TryGetValue("--input", out var path)) throw new ArgumentException("Provide --input WAV.");
            if (!File.Exists(path)) throw new FileNotFoundException($"Input WAV not found: {path}");
            var (root, download) = Commands.ModelSettings(values, autoDownload);
            int? count = null;
            if (values.TryGetValue("--speakers", out var text))
            {
                if (!int.TryParse(text, out int n) || n is < 1 or > 16)
                    throw new ArgumentException("Provide a speaker count from 1 to 16.");
                count = n;
            }
            bool noTranscript = values.ContainsKey("--no-transcript");
            if (noTranscript && values.ContainsKey("--language"))
                throw new ArgumentException("Choose either --no-transcript or --language.");
            var language = noTranscript ? null : values.GetValueOrDefault("--language", "auto");
            if (separate)
            {
                var output = values.GetValueOrDefault("--output");
                if (count is not (null or 2)) throw new ArgumentException("Separation supports exactly two sources.");
                var options = new SeparationOptions(ReadTime(values, "--start") ?? TimeSpan.Zero,
                    ReadTime(values, "--end"), language);
                await using var separator = await SpeakerSeparator.CreateAsync(root, download,
                    cancellationToken: cancel.Token);
                var result = await separator.SeparateFileAsync(path, output, options, cancel.Token);
                if (values.ContainsKey("--json")) PrintJson(result);
                else
                {
                    Console.WriteLine($"{result.Start}–{result.End} {result.Frames} frames, {result.AmbiguousJoins} ambiguous joins");
                    if (result.Silent) Console.WriteLine("Silent input.");
                    foreach (var track in result.Tracks)
                        Console.WriteLine($"{track.Path} {track.Decision?.Language ?? track.Transcript?.Language} {track.Decision?.Status} {track.Transcript?.Text}");
                }
                return 0;
            }
            await using var diarizer = await SpeakerDiarizer.CreateAsync(root, download,
                cancellationToken: cancel.Token);
            if (meeting)
            {
                var names = values.GetValueOrDefault("--names")?.Split(',', StringSplitOptions.TrimEntries)
                    .Select((name, i) => (Key: $"S{i + 1}", Name: name))
                    .ToDictionary(x => x.Key, x => x.Name);
                var options = new MeetingOptions(count, names, language)
                {
                    UseRecordingLanguage = args[0] == "auto"
                };
                var transcript = await diarizer.TranscribeMeetingAsync(path, options, cancel.Token);
                if (values.ContainsKey("--json")) PrintJson(transcript);
                else
                    foreach (var turn in transcript)
                    {
                        var code = turn.Language ?? turn.Detection.ToString();
                        if (turn.UsedRecordingLanguage) code += " (recording)";
                        var source = turn.Audio == MeetingAudio.Original ? "" : $" {turn.Audio}";
                        var content = string.IsNullOrEmpty(turn.Text) ? "[no text]" : turn.Text;
                        Console.WriteLine($"{turn.Start:hh\\:mm\\:ss\\.fff}–{turn.End:hh\\:mm\\:ss\\.fff} {turn.Name} [{code}{source}] {content}");
                    }
                return 0;
            }
            var turns = await diarizer.DiarizeFileAsync(path, count, language, cancel.Token);
            if (values.ContainsKey("--json")) PrintJson(turns);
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
        catch (Exception ex) when (ex is TinyAsrException or IOException or UnauthorizedAccessException or OperationCanceledException or
            InvalidDataException or HttpRequestException)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    private static TimeSpan? ReadTime(Dictionary<string, string> values, string option)
    {
        if (!values.TryGetValue(option, out var value)) return null;
        if (!double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture,
            out double seconds) || !double.IsFinite(seconds) || seconds < 0 || seconds >= TimeSpan.MaxValue.TotalSeconds)
            throw new ArgumentException($"Provide nonnegative seconds for {option}.");
        return TimeSpan.FromSeconds(seconds);
    }

    private static void PrintJson<T>(T value)
    {
        var settings = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            Converters = { new JsonStringEnumConverter() }
        };
        Console.WriteLine(JsonSerializer.Serialize(value, settings));
    }
}
