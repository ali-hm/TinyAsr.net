using System.Text.Json;
using TinyAsr.NET.Native;

namespace TinyAsr.NET;

internal sealed record ModelAsset(string ArchiveSha256, string Sha256, long Bytes);
internal sealed record ModelPack(string Pack, string[] Languages, string ArchiveSha256, string Sha256, long Bytes);
internal sealed record ModelManifest(string Revision, ModelAsset Vad, ModelAsset Detector, ModelPack[] Packs);

public static class ModelCatalog
{
    internal static ModelManifest Manifest { get; } = LoadManifest();
    public static string Revision => Manifest.Revision;

    private static ModelManifest LoadManifest()
    {
        using var stream = typeof(ModelCatalog).Assembly.GetManifestResourceStream("TinyAsr.NET.models.json")!;
        return JsonSerializer.Deserialize<ModelManifest>(stream, JsonSerializerOptions.Web)!;
    }

    internal static ModelPack[] SelectPacks(IEnumerable<string> languages)
    {
        var codes = languages.DefaultIfEmpty("fa");
        return codes.Select(code =>
        {
            return Candidates(code).FirstOrDefault()
                ?? throw new TinyAsrException(TinyAsrError.UnsupportedLanguage, $"No verified pack for '{code}'.");
        }).Distinct().ToArray();
    }

    private static IEnumerable<ModelPack> Candidates(string language) =>
        Manifest.Packs.Where(p => p.Languages.Contains(language, StringComparer.OrdinalIgnoreCase))
            .OrderByDescending(p => p.Pack == "en-ru-uk");

    internal static bool Supports(string language) => Candidates(language).Any();

    /// <summary>Resolve a verified installed model and its matching VAD, including versioned installations.</summary>
    public static string ResolvePath(string root, string language) => ResolvePath([root], language);

    /// <summary>Search roots in order. Each may contain pack folders or a model and VAD directly.</summary>
    public static string ResolvePath(IReadOnlyList<string> roots, string language)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(language);
        return FindInstalled(ValidateRoots(roots), language, required: true)!;
    }

    internal static string[] ValidateRoots(IReadOnlyList<string> roots)
    {
        ArgumentNullException.ThrowIfNull(roots);
        if (roots.Count == 0) throw new ArgumentException("Provide at least one model directory.", nameof(roots));
        var paths = new string[roots.Count];
        for (int i = 0; i < roots.Count; i++)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(roots[i], nameof(roots));
            paths[i] = Path.GetFullPath(roots[i]);
        }
        return paths;
    }

    internal static string? VerifiedPack(IReadOnlyList<string> roots, string language) =>
        FindInstalled(roots, language, required: false);

    private static string? FindInstalled(IReadOnlyList<string> roots, string language, bool required)
    {
        var candidates = Candidates(language).ToArray();
        var failure = candidates.Length == 0 ? TinyAsrError.UnsupportedLanguage : TinyAsrError.ModelNotFound;
        foreach (var root in roots)
        {
            foreach (var pack in candidates)
            {
                var path = Match(Path.Combine(root, pack.Pack), pack, direct: false);
                if (path != null) return path;
                path = Match(root, pack, direct: true);
                if (path != null) return path;
            }
        }

        if (!required) return null;
        throw new TinyAsrException(failure, failure switch
        {
            TinyAsrError.UnsupportedLanguage => $"No verified pack for '{language}'.",
            TinyAsrError.InvalidModel => $"Installed model assets for '{language}' failed verification.",
            _ => $"No complete model and VAD pair for '{language}' in the supplied directories."
        });

        string? Match(string directory, ModelPack pack, bool direct)
        {
            try
            {
                directory = ActiveDirectory(directory);
            }
            catch (TinyAsrException ex) when (ex.Error == TinyAsrError.InvalidModel)
            {
                // A damaged pointer in one pack must not hide another installed language match.
                failure = TinyAsrError.InvalidModel;
                return null;
            }

            if (!File.Exists(Path.Combine(directory, "silero_vad.onnx"))) return null;
            var files = direct ? Directory.EnumerateFiles(directory, "*.tzf").Order(StringComparer.Ordinal)
                : (IEnumerable<string>)[Path.Combine(directory, "model.tzf")];
            foreach (var file in files)
            {
                if (!File.Exists(file)) continue;
                if (ModelInstaller.ValidPair(directory, pack, Path.GetFileName(file))) return file;
                failure = TinyAsrError.InvalidModel;
            }
            return null;
        }
    }

    internal static string ActiveDirectory(string directory)
    {
        var pointer = Path.Combine(directory, "current");
        if (!File.Exists(pointer))
            return directory;
        var id = File.ReadAllText(pointer).Trim();
        if (!Guid.TryParseExact(id, "N", out _))
            throw new TinyAsrException(TinyAsrError.InvalidModel, $"Invalid model selection in {pointer}.");
        return Path.Combine(directory, ".versions", id);
    }

    /// <summary>Inspect a local model using the actual native loader, without downloading anything.</summary>
    public static TinyAsrModelInfo Inspect(string modelPath, string? vadPath = null)
    {
        var path = Path.GetFullPath(modelPath);
        var vad = Path.GetFullPath(vadPath ?? Path.Combine(Path.GetDirectoryName(path)!, "silero_vad.onnx"));
        try
        {
            using var model = ModelHandle.Load(path, vad);
            return new(path, vad, Array.AsReadOnly(model.Languages()), new FileInfo(path).Length, null);
        }
        catch (TinyAsrException ex) when (ex.Error is TinyAsrError.ModelNotFound or TinyAsrError.InvalidModel)
        {
            return new(path, vad, [], 0, ex.Message);
        }
    }

    public static IReadOnlyList<TinyAsrModelInfo> List(string root = TinyAsrOptions.DefaultModelRoot)
    {
        var result = new List<TinyAsrModelInfo>();
        if (!Directory.Exists(root))
            return result;
        var directories = Directory.EnumerateDirectories(root).Prepend(root);
        foreach (var dir in directories)
        {
            if (Path.GetFileName(dir).StartsWith('.'))
                continue;
            try
            {
                var active = ActiveDirectory(dir);
                if (active != dir && File.Exists(Path.Combine(active, "tinylid.bin")))
                    continue;
                if (active != dir)
                    result.Add(Inspect(Path.Combine(active, "model.tzf")));
                else
                    foreach (var path in Directory.EnumerateFiles(dir, "*.tzf"))
                        result.Add(Inspect(path));
            }
            catch (TinyAsrException ex) when (ex.Error == TinyAsrError.InvalidModel)
            {
                result.Add(new(dir, "", [], 0, ex.Message));
            }
        }
        return result.AsReadOnly();
    }
}
