namespace TinyAsr.NET;

/// <summary>Configuration for a reusable, offline TinyASR engine.</summary>
public sealed record TinyAsrOptions
{
    public required string ModelPath { get; init; }
    public string Language { get; init; } = "fa";
    public string? VadModelPath { get; init; }
    public string? NativeLibraryPath { get; init; }
    public int Threads { get; init; } = 1;
    public int MaximumConcurrentRequests { get; init; } = 1;

    internal TinyAsrOptions Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ModelPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(Language);
        if (Language.Contains(',') || Language.Contains('\0'))
            throw new ArgumentException("Select exactly one language code.", nameof(Language));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Threads);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(Threads, 256);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaximumConcurrentRequests);
        if (NativeLibraryPath != null)
            ArgumentException.ThrowIfNullOrWhiteSpace(NativeLibraryPath);
        if (VadModelPath != null)
            ArgumentException.ThrowIfNullOrWhiteSpace(VadModelPath);

        var model = Path.GetFullPath(ModelPath);
        var vad = VadModelPath ?? Path.Combine(Path.GetDirectoryName(model)!, "silero_vad.onnx");
        return this with
        {
            ModelPath = model,
            VadModelPath = Path.GetFullPath(vad),
            NativeLibraryPath = NativeLibraryPath == null ? null : Path.GetFullPath(NativeLibraryPath)
        };
    }
}
