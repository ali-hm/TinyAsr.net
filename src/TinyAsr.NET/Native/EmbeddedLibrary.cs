using System.Security.Cryptography;

namespace TinyAsr.NET.Native;

internal static class EmbeddedLibrary
{
    internal const string Resource = "TinyAsr.NET.win-x64.tinyasr.dll";
    private const string Digest = "2220C809B65BC77C6A46D25714061D85A2AB72A528B4C20593723C5FD91F0B50";

    internal static string Extract(Stream source)
    {
        try
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!Path.IsPathFullyQualified(local))
                throw new IOException("Missing per-user application data folder.");
            var folder = Path.Combine(local, "TinyAsr.NET", "native", Digest);
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, "tinyasr.dll");
            if (!File.Exists(path))
            {
                var staged = Path.Combine(folder, Path.GetRandomFileName());
                try
                {
                    using (var output = new FileStream(staged, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        source.CopyTo(output);
                    Verify(staged);
                    try { File.Move(staged, path); }
                    catch (IOException) when (File.Exists(path)) { } // Another process published the same build.
                }
                finally
                {
                    File.Delete(staged);
                }
            }
            Verify(path);
            return path;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new TinyAsrException(TinyAsrError.NativeInitializationFailed,
                $"Cannot extract the verified Windows TinyASR library. {ex.Message}", ex);
        }
    }

    private static void Verify(string path)
    {
        using var stream = File.OpenRead(path);
        if (Convert.ToHexString(SHA256.HashData(stream)) != Digest)
            throw new IOException($"SHA-256 mismatch for {path}. Remove the damaged cache entry before retrying.");
    }
}
