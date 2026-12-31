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
            var candidates = Manifest.Packs.Where(p => p.Languages.Contains(code, StringComparer.OrdinalIgnoreCase));
            return candidates.OrderByDescending(p => p.Pack == "en-ru-uk").FirstOrDefault()
                ?? throw new TinyAsrException(TinyAsrError.UnsupportedLanguage, $"No verified pack for '{code}'.");
        }).Distinct().ToArray();
    }

    /// <summary>Resolve an installed pair, including a versioned installation published by the installer.</summary>
    public static string ResolvePath(string root, string language)
    {
        var pack = SelectPacks([language]).Single();
        return Path.Combine(ActiveDirectory(Path.Combine(root, pack.Pack)), "model.tzf");
    }

    internal static string? VerifiedPack(string root, string language)
    {
        foreach (var pack in Manifest.Packs.Where(p => p.Languages.Contains(language, StringComparer.OrdinalIgnoreCase))
            .OrderByDescending(p => p.Pack == "en-ru-uk"))
        {
            var directory = ActiveDirectory(Path.Combine(root, pack.Pack));
            if (ModelInstaller.ValidPair(directory, pack)) return Path.Combine(directory, "model.tzf");
        }
        return null;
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

    public static IReadOnlyList<TinyAsrModelInfo> List(string root)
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
