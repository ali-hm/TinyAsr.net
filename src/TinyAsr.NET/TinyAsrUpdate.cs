using System.Text.Json;

namespace TinyAsr.NET;

public enum TinyAsrUpdateKind { Partial, Commit, Replace, EndOfTurn }

/// <summary>One ordered update. Word times are relative to the beginning of the session.</summary>
public sealed record TinyAsrUpdate(TinyAsrUpdateKind Kind, IReadOnlyList<TinyAsrSegment> Words,
    IReadOnlyList<TinyAsrSegment> Tail, TimeSpan? At = null, double? Probability = null)
{
    internal static IReadOnlyList<TinyAsrUpdate> Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var events = new List<TinyAsrUpdate>();
        foreach (var item in document.RootElement.EnumerateArray())
        {
            IReadOnlyList<TinyAsrSegment> Words(string name) =>
                item.GetProperty(name).EnumerateArray().Select(TinyAsrResult.ReadWord).ToArray();
            events.Add(item.GetProperty("type").GetString() switch
            {
                "partial" => new(TinyAsrUpdateKind.Partial, Words("open"), Words("tail")),
                "commit" => new(TinyAsrUpdateKind.Commit, Words("words"), []),
                "replace" => new(TinyAsrUpdateKind.Replace, Words("words"), []),
                "eou" => new(TinyAsrUpdateKind.EndOfTurn, [], [],
                    TimeSpan.FromSeconds(item.GetProperty("at").GetDouble()), item.GetProperty("p").GetDouble()),
                _ => throw new TinyAsrException(TinyAsrError.TranscriptionFailed, "Unknown streaming event.")
            });
        }
        return events.AsReadOnly();
    }
}

/// <summary>Replay ordered updates for a live display. Committed words remain available after finish.</summary>
public sealed class TinyAsrTranscript
{
    private readonly List<TinyAsrSegment> committed = [];
    private IReadOnlyList<TinyAsrSegment> provisional = [];

    public string Text => TinyAsrResult.ComposeText(committed.Concat(provisional));
    internal IReadOnlyList<TinyAsrSegment> FinalWords => committed.AsReadOnly();

    public void Apply(TinyAsrUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        switch (update.Kind)
        {
            case TinyAsrUpdateKind.Partial:
                provisional = update.Words.Concat(update.Tail).ToArray();
                break;
            case TinyAsrUpdateKind.Replace:
                committed.Clear();
                goto case TinyAsrUpdateKind.Commit;
            case TinyAsrUpdateKind.Commit:
                provisional = [];
                committed.AddRange(update.Words);
                break;
            case TinyAsrUpdateKind.EndOfTurn:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(update));
        }
    }
}
