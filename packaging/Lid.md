# AliHm.TinyAsr.Lid

Model-free access to TinyLID language detection through AliHm.TinyAsr.
The SDK supplies the native engine and detector APIs. Use `./models` in the current working directory or choose external directories.

```powershell
dotnet add package AliHm.TinyAsr.Lid
```

Windows x64 requires the [Microsoft Visual C++ v14 Redistributable (x64)](https://aka.ms/vc14/vc_redist.x64.exe), version **14.51.36231 or newer**.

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

For one decision over a file, call `TranscribeFileAsync(path)`. The SDK's
`TinyAsrEngine.CreateAsync()` also selects the language for recorded audio. For samples,
use `DetectAsync(samples, sampleRate)`. Check the status when the language
is uncertain, speech is absent or the pack is unavailable.

## Download to a cache

The default root is `./models`. Run `TinyAsrLanguageDetector.CreateAsync()`
to use the local cache. For a different location, pass a directory or a list.
For opt-in downloads, use
`TinyAsrLanguageDetector.CreateAsync(downloadMissingModels: true)`.
Missing assets go into the first search root, which must be writable. Transcription can
fetch supported recognizers. Detection alone only needs TinyLID and VAD.
See the [model inventory](https://github.com/ali-hm/TinyAsr.net/blob/main/models/README.md).
