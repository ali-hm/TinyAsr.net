# {{ID}}

This compatibility package installs [{{DEPENDENCY}}](https://www.nuget.org/packages/{{DEPENDENCY}})
through a NuGet dependency. It supports {{LANGUAGES}}. New projects can use
the full name directly. Installing both names uses one model and VAD pair.

```powershell
dotnet add package AliHm.TinyAsr
dotnet add package {{ID}}
```

```csharp
using TinyAsr.NET;

var root = Path.Combine(AppContext.BaseDirectory, "models");
await using var engine = await TinyAsrEngine.CreateAsync(new TinyAsrOptions
{
    ModelRoot = root,
    Language = "{{LANG}}"
});
Console.WriteLine((await engine.TranscribeFileAsync("speech.wav")).Text);
```

For an external model, use the SDK and set `ModelRoot` to the directory
containing the model and Silero VAD. The [model guide](https://github.com/ali-hm/TinyAsr.net/blob/main/models/README.md)
lists the supported codes and source licenses.
