# Quickstart

Run the integration suite from the root with the checked-in model pair.

```powershell
dotnet run --project tests/TinyAsr.IntegrationTests -c Release --no-build -- --stream
```

Check live event replay, silence, invalid input, and session cleanup.

## Live audio

Use the [managed engine](../003-managed-file-transcription/quickstart.md).
Pass successive mono 16 kHz float chunks in order. The following example
assumes a source providing `ReadOnlyMemory<float>` chunks.

```csharp
await using var session = await engine.StartStreamingAsync();
var display = new TinyAsrTranscript();
foreach (var chunk in chunks)
{
    foreach (var update in await session.ProcessAudioAsync(chunk))
        display.Apply(update);
    Console.WriteLine(display.Text);
}
var result = await session.StopStreamingAsync();
foreach (var update in result.FinalUpdates)
    display.Apply(update);
Console.WriteLine(result.Text);
```

The display may change while a sentence is open. The final result contains only
committed words. A replacement supersedes the committed sequence. An end-of-turn
event reports a time and probability. The loader requires Silero VAD.

One session reserves one engine slot. An additional start at capacity fails.
Await each push before the next one. Cancellation ends the session after the
current native call returns. Disposal without finish discards pending text.
Use file transcription for finished recordings when full-context decoding matters.
