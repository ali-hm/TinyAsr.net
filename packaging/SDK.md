# TinyAsr.NET

Offline speech recognition on .NET 10 with the native TinyASR CPU engine.
This package includes the managed API and native Windows x64 and Linux x64
libraries. Windows requires the x64 Visual C++ runtime. Linux requires glibc
2.34 or newer and libgcc_s.so.1.

```shell
dotnet add package AliHm.TinyAsr --version 0.1.0
dotnet add package AliHm.TinyAsr.Models.Fa --version 0.1.0
```

Choose one or more packages under `AliHm.TinyAsr.Models`. The suffixes are
`Fa` for Persian, `En` for English, `De` for German, `Ar` for Arabic and
`It` for Italian. Each includes its required Silero VAD. The original
multilingual packs retain their other language codes. Add `Lid` for automatic
language detection. Models are copied into the application output.

```csharp
using TinyAsr.NET;

var root = Path.Combine(AppContext.BaseDirectory, "models");
await using var engine = await TinyAsrEngine.CreateAsync(new TinyAsrOptions
{
    ModelPath = ModelCatalog.ResolvePath(root, "fa"),
    Language = "fa",
    Threads = 4
});
var result = await engine.TranscribeFileAsync("speech.wav");
Console.WriteLine(result.Text);
```

Reuse the engine across requests. For optional speaker analysis, install
`AliHm.TinyAsr.Speakers` and the [speaker assets](https://github.com/ali-hm/TinyAsr.net/blob/main/models/speakers/README.md).
See the [project](https://github.com/ali-hm/TinyAsr.net) for source and licensing.
