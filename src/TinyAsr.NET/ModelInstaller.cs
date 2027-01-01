using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using TinyAsr.NET.Native;

namespace TinyAsr.NET;

public sealed record ModelUpdateReport(string InstalledRevision, string LatestRevision, IReadOnlyList<string> ChangedAssets);

/// <summary>Explicit network operations for the audited catalog. Discovery and recognition stay offline.</summary>
public sealed class ModelInstaller(HttpClient client)
{
    /// <summary>Try the project repository for verified raw files when upstream is unavailable.</summary>
    public bool UseRepositoryFallback { get; init; } = true;

    private static readonly SemaphoreSlim Installation = new(1, 1);
    private const string Source = "https://raw.githubusercontent.com/dkaraush/tinyasr/";
    private const string Api = "https://api.github.com/repos/dkaraush/tinyasr/git/trees/";

    public static IReadOnlyList<string> Describe(IEnumerable<string> languages) =>
        ModelCatalog.SelectPacks(languages).Select(p =>
            $"{p.Pack} ({string.Join(", ", p.Languages)}) {p.Bytes:N0} bytes unpacked, Apache-2.0; Silero VAD {ModelCatalog.Manifest.Vad.Bytes:N0} bytes, MIT")
            .ToArray();

    public async Task<ModelUpdateReport> CheckForUpdatesAsync(CancellationToken token = default)
    {
        var pinned = await ReadTreeAsync(ModelCatalog.Revision, token).ConfigureAwait(false);
        var latest = await ReadTreeAsync("HEAD", token).ConfigureAwait(false);
        var assets = ModelCatalog.Manifest.Packs.Select(p => $"models/{p.Pack}.tzf.gz")
            .Append("models/silero_vad.onnx.gz").Append("models/tinylid.bin.gz");
        var changed = assets.Where(path => !pinned.Files.TryGetValue(path, out var old) ||
            !latest.Files.TryGetValue(path, out var current) || old != current).ToArray();
        return new(ModelCatalog.Revision, latest.Revision, changed);
    }

    private async Task<(string Revision, Dictionary<string, string> Files)> ReadTreeAsync(string revision, CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Api}{revision}?recursive=1");
        request.Headers.UserAgent.ParseAdd("TinyAsr.NET/1.0");
        using var response = await client.SendAsync(request, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token).ConfigureAwait(false));
        var root = json.RootElement;
        if (root.GetProperty("truncated").GetBoolean())
            throw new InvalidDataException("Incomplete upstream tree.");
        var files = root.GetProperty("tree").EnumerateArray().Where(e => e.GetProperty("type").GetString() == "blob")
            .ToDictionary(e => e.GetProperty("path").GetString()!, e => e.GetProperty("sha").GetString()!);
        return (root.GetProperty("sha").GetString()!, files);
    }

    /// <summary>Install language packs under ./models in the working directory.</summary>
    public Task<IReadOnlyList<string>> InstallAsync(IEnumerable<string> languages, CancellationToken token = default) =>
        InstallAsync(TinyAsrOptions.DefaultModelRoot, languages, token);

    public async Task<IReadOnlyList<string>> InstallAsync(string root, IEnumerable<string> languages,
        CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        var packs = ModelCatalog.SelectPacks(languages);
        var paths = new List<string>();
        await Installation.WaitAsync(token).ConfigureAwait(false);
        try
        {
            foreach (var pack in packs)
            {
                token.ThrowIfCancellationRequested();
                var directory = Path.GetFullPath(Path.Combine(root, pack.Pack));
                var active = ModelCatalog.ActiveDirectory(directory);
                if (!ValidPair(active, pack))
                    active = await InstallPairAsync(directory, pack, token).ConfigureAwait(false);
                paths.Add(Path.Combine(active, "model.tzf"));
            }
            return paths.AsReadOnly();
        }
        finally
        {
            Installation.Release();
        }
    }

    /// <summary>Install the optional language detector and its VAD as one verified pair.</summary>
    public async Task<string> InstallDetectorAsync(string root = TinyAsrOptions.DefaultModelRoot, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        await Installation.WaitAsync(token).ConfigureAwait(false);
        try
        {
            var directory = Path.GetFullPath(Path.Combine(root, "lid"));
            var active = ModelCatalog.ActiveDirectory(directory);
            if (!ValidDetector(active))
                active = await InstallPairAsync(directory, null, token).ConfigureAwait(false);
            return Path.Combine(active, "tinylid.bin");
        }
        finally
        {
            Installation.Release();
        }
    }

    internal static bool ValidDetector(string directory)
    {
        var asset = ModelCatalog.Manifest.Detector;
        return Matches(Path.Combine(directory, "tinylid.bin"), asset.Sha256, asset.Bytes) && ValidVad(directory);
    }

    internal static bool ValidPair(string directory, ModelPack pack, string filename = "model.tzf") =>
        Matches(Path.Combine(directory, filename), pack.Sha256, pack.Bytes) && ValidVad(directory);

    private static bool ValidVad(string directory) =>
        Matches(Path.Combine(directory, "silero_vad.onnx"), ModelCatalog.Manifest.Vad.Sha256, ModelCatalog.Manifest.Vad.Bytes);

    private static bool Matches(string path, string digest, long bytes)
    {
        if (!File.Exists(path) || new FileInfo(path).Length != bytes)
            return false;
        using var file = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(file)).Equals(digest, StringComparison.OrdinalIgnoreCase);
    }

    private async Task<string> InstallPairAsync(string directory, ModelPack? pack, CancellationToken token)
    {
        var id = Guid.NewGuid().ToString("N");
        var stage = Directory.CreateDirectory(Path.Combine(directory, ".versions", id));
        var pointer = Path.Combine(directory, "current");
        var pending = Path.Combine(directory, $".{id}.pending");
        try
        {
            var model = Path.Combine(stage.FullName, pack == null ? "tinylid.bin" : "model.tzf");
            var vad = Path.Combine(stage.FullName, "silero_vad.onnx");
            var archive = pack == null ? "tinylid.bin.gz" : $"{pack.Pack}.tzf.gz";
            var folder = pack?.Pack ?? "lid";
            await FetchAsync(archive, pack?.ArchiveSha256 ?? ModelCatalog.Manifest.Detector.ArchiveSha256,
                model, folder, pack?.Sha256 ?? ModelCatalog.Manifest.Detector.Sha256,
                pack?.Bytes ?? ModelCatalog.Manifest.Detector.Bytes, token).ConfigureAwait(false);
            var vadInfo = ModelCatalog.Manifest.Vad;
            await FetchAsync("silero_vad.onnx.gz", vadInfo.ArchiveSha256, vad, folder, vadInfo.Sha256,
                vadInfo.Bytes, token).ConfigureAwait(false);
            if (pack == null)
            {
                using var detector = DetectorHandle.Load(stage.FullName);
            }
            else
            {
                if (!ValidPair(stage.FullName, pack))
                    throw new InvalidDataException("Expanded model or VAD digest mismatch.");
                var info = ModelCatalog.Inspect(model, vad);
                if (!info.IsValid || !info.Languages.SequenceEqual(pack.Languages, StringComparer.OrdinalIgnoreCase))
                    throw new InvalidDataException(info.Error ?? "Unexpected model language list.");
            }

            await File.WriteAllTextAsync(pending, id, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            // The immutable pair is complete before a single same-volume rename makes it visible.
            File.Move(pending, pointer, overwrite: true);
            return stage.FullName;
        }
        catch
        {
            File.Delete(pending);
            stage.Delete(recursive: true);
            throw;
        }
    }

    private async Task FetchAsync(string filename, string archiveHash, string destination, string folder,
        string fileHash, long bytes, CancellationToken token)
    {
        var url = $"{Source}{ModelCatalog.Revision}/models/{filename}";
        var archive = new ModelDownloads.Asset(url, destination + ".gz", archiveHash, bytes + 65536);
        var mirror = UseRepositoryFallback
            ? new ModelDownloads.Asset($"{folder}/{Path.GetFileName(destination)}", destination, fileHash, bytes)
            : null;
        if (!await ModelDownloads.FetchAsync(client, archive, mirror, token).ConfigureAwait(false))
        {
            File.Delete(archive.Destination);
            return;
        }

        await using var input = new FileStream(archive.Destination, FileMode.Open, FileAccess.Read,
            FileShare.None, 81920, FileOptions.Asynchronous | FileOptions.DeleteOnClose);
        await using var gzip = new GZipStream(input, CompressionMode.Decompress);
        await using var file = File.Create(destination);
        await gzip.CopyToAsync(file, token).ConfigureAwait(false);
    }
}
