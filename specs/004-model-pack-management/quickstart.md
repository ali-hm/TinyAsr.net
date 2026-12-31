# Quickstart

Run from the root with .NET 10 and the project DLL.

```powershell
dotnet run --project tools/TinyAsr.Models -c Release --no-build -- list models
dotnet run --project tools/TinyAsr.Models -c Release --no-build -- check
dotnet run --project tools/TinyAsr.Models -c Release --no-build -- install models fa en de ar it
```

The first command is offline. The second reports upstream changes. The third
reuses validated packs. Use a separate root to test fresh installation.

Build the solution first. The PowerShell and shell wrappers default to Persian.

```powershell
pwsh -NoProfile -File scripts/download-model.ps1 -Language fa
```

```sh
sh scripts/download-model.sh fa
```

Use `ModelCatalog.ResolvePath(root, "fa")` for installations managed by the
tool. It resolves the active directory once, so the recognizer and VAD come
from the same version. Direct local paths remain valid. The tool retains
previous generations for rollback and existing readers. A new upstream revision
requires a reviewed manifest before installation.

```csharp
await using var manager = new ModelManager();
await manager.SwitchAsync(new TinyAsrOptions { ModelPath = ModelCatalog.ResolvePath("models", "fa") });
var result = await manager.TranscribeFileAsync("recording.wav");
await manager.UnloadAsync();
```

Use independent engines for simultaneous languages. Switching selects one
engine for future requests and waits for the previous requests to finish.
