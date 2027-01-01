# {{ID}}

This model package supplies TinyASR recognition for {{LANGUAGES}}.
Install it with the .NET 10 SDK package.

```powershell
dotnet add package AliHm.TinyAsr
dotnet add package {{ID}}
```

The build copies `model.tzf` and `silero_vad.onnx` into
`models/{{PACK}}` under the application output and publish directories.
For an English model shared by two packs, the SDK prefers EnRuUk when
both are available. Choose the specific folder to use this pack directly.

```csharp
using TinyAsr.NET;

var folder = Path.Combine(AppContext.BaseDirectory, "models", "{{PACK}}");
await using var engine = await TinyAsrEngine.CreateAsync(new TinyAsrOptions
{
    ModelRoot = folder,
    Language = "{{LANG}}"
});
var result = await engine.TranscribeFileAsync("speech.wav");
Console.WriteLine(result.Text);
```

For external storage, install the SDK alone and pass `ModelRoot` or
`ModelRoots`. To allow on-demand downloads, set `DownloadMissingModels = true`
and use a writable first directory. Offline operation is the default.

The manifest records [upstream TinyASR](https://github.com/dkaraush/tinyasr/tree/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/models)
hashes and the complete language codes. TinyASR uses Apache 2.0 and
Silero VAD uses MIT. Both license texts are included.
