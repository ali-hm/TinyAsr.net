using System.Formats.Tar;
using System.Security.Cryptography;
using ICSharpCode.SharpZipLib.BZip2;
using System.Text.Json;
using Microsoft.ML.OnnxRuntime;

namespace TinyAsr.NET.Speakers;

internal sealed class SpeakerModel : IDisposable
{
    private readonly InferenceSession session;
    private readonly string input;
    private readonly string output;
    private static int live;
    internal static int Live => Volatile.Read(ref live);

    private static readonly SemaphoreSlim Downloads = new(1, 1);

    internal static async Task<SpeakerModel> OpenAsync(string[] roots, string name, int threads, string input,
        string output, int[] inputShape, int[] outputShape, bool download, CancellationToken token)
    {
        using var manifest = typeof(SpeakerModel).Assembly.GetManifestResourceStream("TinyAsr.Speakers.manifest.json")!;
        using var document = JsonDocument.Parse(manifest);
        var asset = document.RootElement.GetProperty(name);
        var expected = asset.GetProperty("sha256").GetString()!;
        byte[] bytes;
        try { bytes = ReadVerified(roots, name, expected); }
        catch (TinyAsrException ex) when (download && ex.Error == TinyAsrError.ModelNotFound)
        {
            await Downloads.WaitAsync(token).ConfigureAwait(false);
            try
            {
                var folder = Directory.CreateDirectory(Path.Combine(roots[0], "speakers")).FullName;
                var path = Path.Combine(folder, name + ".onnx");
                if (!File.Exists(path)) await DownloadAsync(asset, path, token).ConfigureAwait(false);
                bytes = ReadVerified(roots, name, expected);
            }
            finally { Downloads.Release(); }
        }
        token.ThrowIfCancellationRequested();
        return new SpeakerModel(bytes, name, threads, input, output, inputShape, outputShape);
    }

    private SpeakerModel(byte[] bytes, string name, int threads, string input, string output,
        int[] inputShape, int[] outputShape)
    {
        this.input = input;
        this.output = output;

        using var options = new SessionOptions { IntraOpNumThreads = threads, InterOpNumThreads = 1 };
        try
        {
            session = new InferenceSession(bytes, options);
            if (!Matches(session.InputMetadata, input, inputShape) || !Matches(session.OutputMetadata, output, outputShape))
            {
                session.Dispose();
                throw new TinyAsrException(TinyAsrError.InvalidModel, $"Unexpected speaker model contract: {name}.onnx");
            }
            Interlocked.Increment(ref live);
        }
        catch (OnnxRuntimeException ex)
        {
            throw new TinyAsrException(TinyAsrError.NativeInitializationFailed, ex.Message, ex);
        }
    }

    private static async Task DownloadAsync(JsonElement asset, string destination, CancellationToken token)
    {
        var temp = destination + "." + Guid.NewGuid().ToString("N");
        var archive = temp + ".tar.bz2";
        try
        {
            var url = asset.GetProperty("url").GetString()!;
            var digest = asset.GetProperty("sha256").GetString()!;
            bool compressed = asset.TryGetProperty("member", out var member);
            const int limit = 64 * 1024 * 1024;
            var primary = compressed
                ? new ModelDownloads.Asset(url, archive, asset.GetProperty("archiveSha256").GetString()!, limit)
                : new ModelDownloads.Asset(url, temp, digest, limit);
            var fallback = new ModelDownloads.Asset("speakers/" + Path.GetFileName(destination), temp, digest, limit);
            var upstream = await ModelDownloads.FetchAsync(ModelDownloads.Client, primary, fallback, token)
                .ConfigureAwait(false);
            if (compressed && upstream)
            {
                using var input = File.OpenRead(archive);
                using var bzip = new BZip2InputStream(input);
                using var tar = new TarReader(bzip);
                while (await tar.GetNextEntryAsync(cancellationToken: token).ConfigureAwait(false) is { } entry)
                {
                    if (entry.Name != member.GetString()) continue;
                    if (entry.EntryType != TarEntryType.RegularFile || entry.Length > limit)
                        throw new InvalidDataException("Unexpected speaker archive entry.");
                    await using var output = File.Create(temp);
                    await entry.DataStream!.CopyToAsync(output, token).ConfigureAwait(false);
                    break;
                }
                if (!File.Exists(temp) || !Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(temp)))
                    .Equals(digest, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Speaker archive member failed verification.");
            }
            token.ThrowIfCancellationRequested();
            File.Move(temp, destination);
        }
        finally
        {
            File.Delete(temp);
            File.Delete(archive);
        }
    }

    private static byte[] ReadVerified(string[] roots, string name, string? expected)
    {
        bool invalid = false;
        foreach (var root in roots)
        {
            foreach (var folder in new[] { Path.Combine(root, "speakers"), root })
            {
                var path = Path.Combine(folder, name + ".onnx");
                if (!File.Exists(path)) continue;
                var bytes = File.ReadAllBytes(path);
                if (string.Equals(Convert.ToHexString(SHA256.HashData(bytes)), expected, StringComparison.OrdinalIgnoreCase))
                    return bytes;
                invalid = true;
            }
        }
        throw invalid
            ? new TinyAsrException(TinyAsrError.InvalidModel, $"Speaker model failed integrity check: {name}.onnx")
            : new TinyAsrException(TinyAsrError.ModelNotFound, $"Missing {name}.onnx. Run scripts/download-speakers.ps1 for diarization or use -Separation for separation.");
    }

    private static bool Matches(IReadOnlyDictionary<string, NodeMetadata> metadata, string name, int[] shape) =>
        metadata.TryGetValue(name, out var node) && node.ElementType == typeof(float) &&
        node.Dimensions.SequenceEqual(shape);

    internal float[] Run(float[] samples, long[] shape, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var tensor = OrtValue.CreateTensorValueFromMemory(samples, shape);
        using var options = new RunOptions();
        try
        {
            using var result = session.Run(options, new Dictionary<string, OrtValue> { [input] = tensor }, [output]);
            token.ThrowIfCancellationRequested();
            var value = result.Single();
            if (input == "mixture" && !value.GetTensorTypeAndShape().Shape.SequenceEqual(new long[] { 1, 2, samples.Length }))
                throw new TinyAsrException(TinyAsrError.TranscriptionFailed, "Expected two synchronized sources.");
            return value.GetTensorDataAsSpan<float>().ToArray();
        }
        catch (OnnxRuntimeException ex)
        {
            throw new TinyAsrException(TinyAsrError.TranscriptionFailed, ex.Message, ex);
        }
    }

    public void Dispose()
    {
        session.Dispose();
        Interlocked.Decrement(ref live);
    }
}
