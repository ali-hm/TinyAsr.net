namespace TinyAsr.NET;

/// <summary>Local pack metadata. A failed validation carries a diagnostic in Error.</summary>
public sealed record TinyAsrModelInfo(string ModelPath, string VadModelPath, IReadOnlyList<string> Languages,
    long Bytes, string? Error)
{
    public bool IsValid => Error == null;

    public TinyAsrOptions Select(string language)
    {
        if (!IsValid)
            throw new TinyAsrException(TinyAsrError.InvalidModel, Error!);
        if (!Languages.Contains(language, StringComparer.OrdinalIgnoreCase))
            throw new TinyAsrException(TinyAsrError.UnsupportedLanguage, $"Language '{language}' is unavailable.");
        return new TinyAsrOptions { ModelPath = ModelPath, VadModelPath = VadModelPath, Language = language };
    }
}
