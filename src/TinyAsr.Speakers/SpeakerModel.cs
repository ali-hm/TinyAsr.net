using System.Security.Cryptography;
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

    internal SpeakerModel(string root, string name, int threads, string input, string output,
        int[] inputShape, int[] outputShape)
    {
        this.input = input;
        this.output = output;
        using var manifest = typeof(SpeakerModel).Assembly.GetManifestResourceStream("TinyAsr.Speakers.manifest.json")!;
        using var document = JsonDocument.Parse(manifest);
        var expected = document.RootElement.GetProperty(name).GetProperty("sha256").GetString();
        var path = Path.Combine(root, "speakers", name + ".onnx");
        if (!File.Exists(path))
            throw new TinyAsrException(TinyAsrError.ModelNotFound, $"Missing {path}. Run scripts/download-speakers.ps1 for diarization or use -Separation for separation.");
        var bytes = File.ReadAllBytes(path);
        if (!string.Equals(Convert.ToHexString(SHA256.HashData(bytes)), expected, StringComparison.OrdinalIgnoreCase))
            throw new TinyAsrException(TinyAsrError.InvalidModel, $"Speaker model failed integrity check: {path}");

        using var options = new SessionOptions { IntraOpNumThreads = threads, InterOpNumThreads = 1 };
        try
        {
            session = new InferenceSession(bytes, options);
            if (!Matches(session.InputMetadata, input, inputShape) || !Matches(session.OutputMetadata, output, outputShape))
            {
                session.Dispose();
                throw new TinyAsrException(TinyAsrError.InvalidModel, $"Unexpected speaker model contract: {path}");
            }
            Interlocked.Increment(ref live);
        }
        catch (OnnxRuntimeException ex)
        {
            throw new TinyAsrException(TinyAsrError.NativeInitializationFailed, ex.Message, ex);
        }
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
