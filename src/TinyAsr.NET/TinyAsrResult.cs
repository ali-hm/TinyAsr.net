using System.Text;
using System.Text.Json;

namespace TinyAsr.NET;

/// <summary>A timed word. Join suppresses the space before this word.</summary>
public sealed record TinyAsrSegment(string Text, TimeSpan Start, TimeSpan End, bool Join);

public sealed record TinyAsrResult(string Text, IReadOnlyList<TinyAsrSegment> Segments,
    string Language, TimeSpan ProcessingDuration, TimeSpan AudioDuration)
{
    /// <summary>Events emitted by the final streaming call. Empty for recorded audio.</summary>
    public IReadOnlyList<TinyAsrUpdate> FinalUpdates { get; init; } = [];

    internal static TinyAsrSegment ReadWord(JsonElement word) => new(
        word.GetProperty("text").GetString()!,
        TimeSpan.FromSeconds(word.GetProperty("start").GetDouble()),
        TimeSpan.FromSeconds(word.GetProperty("end").GetDouble()),
        word.TryGetProperty("join", out var join) && join.GetBoolean());

    internal static string ComposeText(IEnumerable<TinyAsrSegment> words)
    {
        var text = new StringBuilder();
        foreach (var word in words)
        {
            if (text.Length != 0 && !word.Join)
                text.Append(' ');
            text.Append(word.Text);
        }
        return text.ToString();
    }
}
