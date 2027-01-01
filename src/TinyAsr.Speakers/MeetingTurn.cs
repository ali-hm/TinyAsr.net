namespace TinyAsr.NET.Speakers;

/// <summary>Names are display labels for this recording. Supply a language only when known.</summary>
public sealed record MeetingOptions(int? SpeakerCount = null, IReadOnlyDictionary<string, string>? Names = null,
    string? Language = null)
{
    /// <summary>Use a confident recording-level language for uncertain speech turns.</summary>
    public bool UseRecordingLanguage { get; init; }
}

public enum MeetingAudio { Original, Separated, Mixed }

/// <summary>Turn and word times use the original recording clock. Detection is independent of a language override.</summary>
public sealed record MeetingTurn(string Speaker, string Name, TimeSpan Start, TimeSpan End,
    string? Language, bool LanguageSupplied, LanguageStatus Detection, string? DetectedLanguage,
    float Confidence, MeetingAudio Audio, string? Text, IReadOnlyList<TinyAsrSegment> Words)
{
    /// <summary>The recognizer was selected from recording-level evidence. Detection remains the turn-level result.</summary>
    public bool UsedRecordingLanguage { get; init; }
}
