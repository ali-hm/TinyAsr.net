# AliHm.TinyAsr.Lid

Model-free access to TinyLID language detection through AliHm.TinyAsr.
The SDK supplies the native engine and detector APIs. Use external directories
or add the optional model package.

```powershell
dotnet add package AliHm.TinyAsr.Lid
```

## Detect language and transcribe

The detector searches each directory for `tinylid.bin` and
`silero_vad.onnx`, either directly or in a `lid` subfolder. Recognition
also needs the appropriate language model and VAD.

```csharp
using TinyAsr.NET;

string[] roots = [@"D:\Speech\lid", @"D:\Speech\recognizers"];
await using var detector = await TinyAsrLanguageDetector.CreateAsync(roots);
var decision = await detector.DetectFileAsync("speech.wav");
Console.WriteLine($"{decision.Status} {decision.Language} {decision.Confidence}");

var turns = await detector.TranscribeFileAsync("conversation.wav",
    new TinyAsrWindowOptions(8, Adaptive: true, MaxWindowSeconds: 40));
foreach (var turn in turns)
    Console.WriteLine($"{turn.Start}–{turn.End} {turn.Decision.Language} {turn.Transcript?.Text}");
```

For one decision over a file, call `TranscribeFileAsync(path)`. For samples,
use `DetectAsync(samples, sampleRate)`. Check the status when the language
is uncertain, speech is absent or the pack is unavailable.

## Other installation options

Install `AliHm.TinyAsr.Models.Lid` to copy detector files beside the app.
Add language packages such as `AliHm.TinyAsr.Models.Fa` and
`AliHm.TinyAsr.Models.EnRuUk` for transcription. Use
`Path.Combine(AppContext.BaseDirectory, "models")` as the root.

For opt-in downloads, use
`TinyAsrLanguageDetector.CreateAsync(roots, downloadMissingModels: true)`.
Missing assets go into the first search root, which must be writable. Transcription can
fetch supported recognizers. Detection alone only needs TinyLID and VAD.
See the [model inventory](https://github.com/ali-hm/TinyAsr.net/blob/main/models/README.md).
