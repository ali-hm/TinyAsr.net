# AliHm.TinyAsr.Models.Lid

This package supplies the detector weights and Silero VAD. The build copies
`tinylid.bin` and `silero_vad.onnx` into `models/lid` beside the application.

```powershell
dotnet add package AliHm.TinyAsr.Lid
dotnet add package AliHm.TinyAsr.Models.Lid
```

```csharp
using TinyAsr.NET;

var root = Path.Combine(AppContext.BaseDirectory, "models");
await using var detector = await TinyAsrLanguageDetector.CreateAsync(root);
var result = await detector.DetectFileAsync("speech.wav");
Console.WriteLine($"{result.Status} {result.Language} {result.Confidence}");
```

For automatic transcription, install compatible recognizers such as
`AliHm.TinyAsr.Models.Fa` and `AliHm.TinyAsr.Models.EnRuUk`, then call
`detector.TranscribeFileAsync("speech.wav")`. For external files, use
`AliHm.TinyAsr.Lid` alone and supply the detector and recognizer directories.

The included manifest identifies the [original files](https://github.com/dkaraush/tinyasr/tree/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/models)
and hashes. TinyLID uses Apache 2.0 and Silero VAD uses MIT. Both license
texts are included.
