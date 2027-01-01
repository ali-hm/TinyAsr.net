namespace TinyAsr.NET;

public enum TinyAsrError
{
    NativeLibraryNotFound,
    ModelNotFound,
    InvalidModel,
    InvalidAudio,
    UnsupportedLanguage,
    NativeInitializationFailed,
    TranscriptionFailed,
    LanguageUncertain,
    NoSpeech
}

public sealed class TinyAsrException(TinyAsrError error, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public TinyAsrError Error { get; } = error;
}
