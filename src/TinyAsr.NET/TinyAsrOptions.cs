namespace TinyAsr.NET;

/// <summary>Configuration for a reusable, offline TinyASR engine.</summary>
public sealed record TinyAsrOptions
{
    /// <summary>Model directory relative to the current working directory.</summary>
    public const string DefaultModelRoot = "models";

    /// <summary>Explicit model file. Alternatively supply ModelRoot or ModelRoots.</summary>
    public string ModelPath { get; init; } = "";
    /// <summary>A model directory or the parent of installed pack directories. Defaults to ./models when no path is specified.</summary>
    public string? ModelRoot { get; init; }
    /// <summary>Search directories in order, stopping at the first verified match.</summary>
    public IReadOnlyList<string>? ModelRoots { get; init; }
    /// <summary>Allow explicit online acquisition of missing models into the first search directory.</summary>
    public bool DownloadMissingModels { get; init; }
    private readonly string? language;
    /// <summary>Use auto for recorded audio, or set a specific language. A standalone model path defaults to fa.</summary>
    public string Language
    {
        get => language ?? (ModelPath == "" ? "auto" : "fa");
        init => language = value ?? throw new ArgumentNullException(nameof(Language));
    }
    public string? VadModelPath { get; init; }
    public string? NativeLibraryPath { get; init; }
    public int Threads { get; init; } = 1;
    public int MaximumConcurrentRequests { get; init; } = 1;

    internal TinyAsrOptions Validate()
    {
        var roots = ModelRoots;
        if (ModelRoot != null)
        {
            if (roots != null) throw new ArgumentException("Specify either ModelRoot or ModelRoots.");
            roots = [ModelRoot];
        }
        if (roots == null && ModelPath == "")
            roots = [DefaultModelRoot];
        if (roots == null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(ModelPath);
            if (DownloadMissingModels) throw new ArgumentException("Downloading requires ModelRoot or ModelRoots.");
        }
        else
        {
            if (!string.IsNullOrEmpty(ModelPath) || VadModelPath != null)
                throw new ArgumentException("Specify either model directories or an explicit model and optional VAD path.");
            roots = ModelCatalog.ValidateRoots(roots);
        }
        ArgumentException.ThrowIfNullOrWhiteSpace(Language);
        if (roots == null && Language.Equals("auto", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Automatic language selection requires model directories, not an explicit model file.");
        if (Language.Contains(',') || Language.Contains('\0'))
            throw new ArgumentException("Select exactly one language code.", nameof(Language));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Threads);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(Threads, 256);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaximumConcurrentRequests);
        if (NativeLibraryPath != null)
            ArgumentException.ThrowIfNullOrWhiteSpace(NativeLibraryPath);
        if (VadModelPath != null)
            ArgumentException.ThrowIfNullOrWhiteSpace(VadModelPath);

        var model = roots == null ? Path.GetFullPath(ModelPath) : "";
        var vad = roots == null ? VadModelPath ?? Path.Combine(Path.GetDirectoryName(model)!, "silero_vad.onnx") : null;
        return this with
        {
            Language = Language.Equals("auto", StringComparison.OrdinalIgnoreCase) ? "auto" : Language,
            ModelPath = model,
            ModelRoot = null,
            ModelRoots = roots,
            VadModelPath = vad == null ? null : Path.GetFullPath(vad),
            NativeLibraryPath = NativeLibraryPath == null ? null : Path.GetFullPath(NativeLibraryPath)
        };
    }

    internal async Task<TinyAsrOptions> ResolveModelAsync(CancellationToken token)
    {
        if (ModelRoots == null) return this;
        var path = DownloadMissingModels
            ? await ModelDownloads.ResolveAsync(ModelRoots, Language, true, token).ConfigureAwait(false)
            : null;
        path ??= ModelCatalog.ResolvePath(ModelRoots, Language);
        return this with
        {
            ModelPath = path,
            ModelRoots = null,
            DownloadMissingModels = false,
            VadModelPath = Path.Combine(Path.GetDirectoryName(path)!, "silero_vad.onnx")
        };
    }
}
