using System.Security.Cryptography;

namespace TinyAsr.NET;

// The runtime only uses these sources after an explicit opt-in. The mirror supplies
// raw files. An integrity failure is fatal, even when another source is available.
internal static class ModelDownloads
{
    internal static readonly HttpClient Client = new() { Timeout = TimeSpan.FromMinutes(5) };
    private const string Mirror = "https://raw.githubusercontent.com/ali-hm/TinyAsr.net/main/models/";

    internal sealed record Asset(string Url, string Destination, string Sha256, long MaximumBytes);

    internal static async Task<bool> FetchAsync(HttpClient client, Asset primary, Asset? fallback, CancellationToken token)
    {
        try
        {
            await DownloadAsync(primary).ConfigureAwait(false);
            return true;
        }
        catch (Exception ex) when (fallback != null && !token.IsCancellationRequested &&
            ex is HttpRequestException or OperationCanceledException or HttpIOException)
        {
            await DownloadAsync(fallback! with { Url = Mirror + fallback!.Url }).ConfigureAwait(false);
            return false;
        }

        async Task DownloadAsync(Asset asset)
        {
            using var response = await client.GetAsync(asset.Url, HttpCompletionOption.ResponseHeadersRead, token)
                .ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength > asset.MaximumBytes)
                throw new InvalidDataException("Model exceeds the permitted size.");
            await using var input = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            await using var output = new FileStream(asset.Destination, FileMode.Create, FileAccess.ReadWrite,
                FileShare.None, 81920, FileOptions.Asynchronous);
            var buffer = new byte[81920];
            int count;
            while ((count = await input.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
            {
                if (output.Length + count > asset.MaximumBytes) throw new InvalidDataException("Model exceeds the permitted size.");
                await output.WriteAsync(buffer.AsMemory(0, count), token).ConfigureAwait(false);
            }
            output.Position = 0;
            var digest = await SHA256.HashDataAsync(output, token).ConfigureAwait(false);
            if (!Convert.ToHexString(digest).Equals(asset.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"Digest mismatch for {Path.GetFileName(asset.Destination)}.");
        }
    }

    internal static ModelInstaller Installer() => new(Client) { UseRepositoryFallback = true };

    internal static async Task<string?> ResolveAsync(IReadOnlyList<string> roots, string language, bool download, CancellationToken token)
    {
        var path = ModelCatalog.VerifiedPack(roots, language);
        if (path != null || !download || !ModelCatalog.Supports(language)) return path;
        var installed = await Installer().InstallAsync(roots[0], [language], token).ConfigureAwait(false);
        return installed.Single();
    }
}
