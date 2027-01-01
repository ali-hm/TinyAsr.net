using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using TinyAsr.NET;

internal static class Commands
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    internal static async Task<int> RunAsync(string[] args, bool allowInstall, bool autoDownload = false)
    {
        Console.OutputEncoding = Encoding.UTF8;
        using var cancellation = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cancellation.Cancel();
        };
        try
        {
            if (args.Length == 0 || args[0] == "--help")
            {
                Console.WriteLine("transcribe|benchmark WAV [--model PATH] [--language auto|CODE] [--threads N] [--root DIR] [--json]");
                Console.WriteLine("models [--root DIR] [--json]");
                if (allowInstall)
                {
                    Console.WriteLine("--version");
                    Console.WriteLine("Use --offline to prevent downloads or --download-missing to fetch missing assets.");
                    Console.WriteLine(autoDownload
                        ? "Missing models download on first use. The default root is ./models."
                        : "Downloads are disabled by default. The default model root is models.");
                    Console.WriteLine("models install [--root DIR] [--language CODE] [--json]");
                    Console.WriteLine("models install-lid [--root DIR] [--json]");
                    Console.WriteLine("detect WAV [--root DIR] [--json]");
                    Console.WriteLine("Window options for detect and auto transcription: --window-seconds 1..60 or --adaptive [--max-window-seconds 40|60]");
                    Console.WriteLine("Language defaults to auto. Use --segmented for mixed languages. WAV can also be supplied with --input.");
                }
                return args.Length == 0 ? 2 : 0;
            }

            var command = args[0];
            bool install = command == "models" && args.ElementAtOrDefault(1) == "install";
            bool installDetector = command == "models" && args.ElementAtOrDefault(1) == "install-lid";
            if (command is not ("transcribe" or "benchmark" or "models" or "detect") ||
                (!allowInstall && (install || installDetector || command == "detect")))
                throw new ArgumentException("Unknown command. Use --help.");
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = install || installDetector ? 2 : 1; i < args.Length; i++)
            {
                string key = args[i];
                if (allowInstall && command != "models" && TryInput(values, key)) continue;
                if (key == "--json" || (allowInstall && command != "models" && key is "--offline" or "--download-missing") || (key == "--segmented" && allowInstall && command == "transcribe") ||
                    (key == "--adaptive" && allowInstall && command is "detect" or "transcribe"))
                {
                    if (!values.TryAdd(key, "")) throw new ArgumentException($"Duplicate {key}.");
                    continue;
                }
                bool valid = key == "--root" || (key == "--input" && command != "models") ||
                    (key == "--language" && install) ||
                    (allowInstall && command is "detect" or "transcribe" && key is "--window-seconds" or "--max-window-seconds") ||
                    (command is "transcribe" or "benchmark" && key is "--model" or "--language" or "--threads");
                if (!valid || i + 1 == args.Length || args[i + 1].StartsWith("--") || string.IsNullOrWhiteSpace(args[i + 1]))
                    throw new ArgumentException($"Invalid option or missing value for {key}. Use --help.");
                if (!values.TryAdd(key, args[++i])) throw new ArgumentException($"Duplicate {key}.");
            }

            var (root, download) = ModelSettings(values, autoDownload);
            var defaultLanguage = allowInstall && command != "models" && !values.ContainsKey("--model") ? "auto" : "fa";
            var language = values.GetValueOrDefault("--language", defaultLanguage);
            if (language.Equals("auto", StringComparison.OrdinalIgnoreCase)) language = "auto";
            bool json = values.ContainsKey("--json");
            if (command == "models")
            {
                if (installDetector)
                {
                    using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
                    var path = await new ModelInstaller(client).InstallDetectorAsync(root, cancellation.Token);
                    if (json) Print(new { path, revision = ModelCatalog.Revision });
                    else Console.WriteLine($"Ready {path}");
                    return 0;
                }
                if (install)
                {
                    var description = ModelInstaller.Describe([language]);
                    if (!json)
                        foreach (var item in description) Console.WriteLine(item);
                    using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
                    var paths = await new ModelInstaller(client).InstallAsync(root, [language], cancellation.Token);
                    if (json) Print(new { language, revision = ModelCatalog.Revision, description, paths });
                    else
                        foreach (var path in paths) Console.WriteLine($"Ready {path}");
                    return 0;
                }
                var packs = ModelCatalog.List(root);
                if (json) Print(new { root, packs });
                else if (packs.Count == 0) Console.WriteLine("No local packs. Install a model and its VAD.");
                else
                    foreach (var pack in packs)
                        Console.WriteLine($"{pack.ModelPath} | {pack.Error ?? string.Join(", ", pack.Languages)}");
                foreach (var pack in packs.Where(p => !p.IsValid)) Console.Error.WriteLine(pack.Error);
                return packs.All(p => p.IsValid) ? 0 : 1;
            }

            if (!values.TryGetValue("--input", out var input)) throw new ArgumentException("Provide --input WAV.");
            if (!File.Exists(input)) throw new FileNotFoundException($"Input WAV not found: {input}");
            bool adaptive = values.ContainsKey("--adaptive");
            bool windowed = adaptive || values.ContainsKey("--window-seconds") || values.ContainsKey("--max-window-seconds");
            bool segmented = values.ContainsKey("--segmented") || windowed;
            if (!int.TryParse(values.GetValueOrDefault("--threads", "4"), out var threads) || threads is < 1 or > 256)
                throw new ArgumentException("Threads must be an integer from 1 to 256.");
            if (language == "auto" && values.ContainsKey("--model"))
                throw new ArgumentException("Choose a model directory for automatic language selection.");
            if (command == "detect" || (language == "auto" && command == "transcribe"))
            {
                if (!allowInstall) throw new ArgumentException("Automatic language selection requires the CLI.");
                var windows = new TinyAsrWindowOptions(
                    ReadSeconds(values, "--window-seconds") ?? 8, adaptive, ReadSeconds(values, "--max-window-seconds"));
                windows.Validate();
                await using var detector = await TinyAsrLanguageDetector.CreateForTranscriptionAsync(new()
                {
                    ModelRoot = root, DownloadMissingModels = download, Threads = threads
                }, cancellation.Token);
                if (command == "detect" && !windowed)
                {
                    var decision = await detector.DetectFileAsync(input, cancellation.Token);
                    if (json) Print(decision);
                    else Console.WriteLine(Describe(decision));
                    return 0;
                }
                var intervals = command == "detect"
                    ? await detector.DetectIntervalsAsync(input, windows, cancellation.Token)
                    : segmented
                        ? await detector.TranscribeFileAsync(input, windows, cancellation.Token)
                        : await detector.TranscribeFileAsync(input, cancellationToken: cancellation.Token);
                if (json) Print(intervals);
                else if (command == "transcribe" && !segmented && intervals[0].Transcript is { } result)
                    Console.WriteLine(result.Text);
                else
                    foreach (var interval in intervals)
                        Console.WriteLine($"{interval.Start}–{interval.End} {Describe(interval.Decision)} {interval.Transcript?.Text}");
                return command == "detect" || intervals.Any(i => i.Transcript != null) ? 0 : 1;
            }
            if (segmented) throw new ArgumentException("Use --language auto with segmented or window options.");
            var options = values.TryGetValue("--model", out var explicitModel)
                ? new TinyAsrOptions { ModelPath = explicitModel, Language = language, Threads = threads }
                : new TinyAsrOptions { ModelRoot = root, Language = language, Threads = threads, DownloadMissingModels = download };
            var clock = Stopwatch.StartNew();
            await using var engine = await TinyAsrEngine.CreateAsync(options, cancellation.Token);
            var initMs = clock.Elapsed.TotalMilliseconds;
            var first = await engine.TranscribeFileAsync(input, cancellation.Token);
            if (command == "transcribe")
            {
                if (json) Print(first);
                else Console.WriteLine(first.Text);
                return 0;
            }

            var repeated = new double[3];
            for (int i = 0; i < repeated.Length; i++)
            {
                var result = await engine.TranscribeFileAsync(input, cancellation.Token);
                if (result.Text != first.Text) throw new InvalidDataException("Repeated recognition produced different text.");
                repeated[i] = result.ProcessingDuration.TotalMilliseconds;
            }
            var model = language == "auto" ? ModelCatalog.ResolvePath(root, first.Language) : engine.Options.ModelPath;
            language = first.Language;
            var firstMs = first.ProcessingDuration.TotalMilliseconds;
            var audioSeconds = first.AudioDuration.TotalSeconds;
            var rtf = repeated.Average() / 1000 / audioSeconds;
            if (json) Print(new { model, input, language, threads, initMs, firstMs, repeatedMs = repeated, audioSeconds, rtf, first.Text });
            else
            {
                Console.WriteLine(first.Text);
                Console.WriteLine(FormattableString.Invariant($"Threads {threads}, audio {audioSeconds:F2}s, load {initMs:F1}ms, first {firstMs:F1}ms, mean of three repeats {repeated.Average():F1}ms, RTF {rtf:F3}"));
            }
            return 0;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("Operation cancelled or timed out.");
            return 1;
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }
        catch (Exception ex) when (ex is TinyAsrException or IOException or UnauthorizedAccessException or
            InvalidDataException or HttpRequestException)
        {
            Console.Error.WriteLine(ex.Message);
            if (ex is TinyAsrException { Error: TinyAsrError.ModelNotFound })
                Console.Error.WriteLine("Check the recognizer and its Silero VAD. Use models install for explicit setup.");
            return 1;
        }
    }

    internal static bool TryInput(Dictionary<string, string> values, string value)
    {
        if (value.StartsWith("--", StringComparison.Ordinal)) return false;
        if (string.IsNullOrWhiteSpace(value) || !values.TryAdd("--input", value))
            throw new ArgumentException("Provide one input WAV.");
        return true;
    }

    internal static (string Root, bool Download) ModelSettings(Dictionary<string, string> values, bool autoDownload)
    {
        bool offline = values.ContainsKey("--offline");
        bool requested = values.ContainsKey("--download-missing");
        if (requested && (offline || values.ContainsKey("--model")))
            throw new ArgumentException("Use --download-missing without --offline or --model.");
        var root = Path.GetFullPath(values.GetValueOrDefault("--root", TinyAsrOptions.DefaultModelRoot));
        return (root, !offline && (autoDownload || requested));
    }

    private static int? ReadSeconds(Dictionary<string, string> values, string option)
    {
        if (!values.TryGetValue(option, out var value)) return null;
        if (!int.TryParse(value, out var seconds)) throw new ArgumentException($"Provide whole seconds for {option}.");
        return seconds;
    }

    private static string Describe(LanguageDecision decision) =>
        FormattableString.Invariant($"{decision.Status} {decision.Language} confidence {decision.Confidence:F3} speech {decision.AnalyzedDuration.TotalSeconds:F2}s");

    private static void Print<T>(T result) => Console.WriteLine(JsonSerializer.Serialize(result, Json));
}
