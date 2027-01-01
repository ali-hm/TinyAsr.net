# TinyAsr.NET deployment

TinyAsr.NET targets .NET 10. The package includes Windows x64 and Linux x64
native assets. Install a compatible model and its Silero VAD file separately.
The recognizer uses the CPU and reads local files. End users need neither the
Rust compiler nor Python.

Windows requires the x64 Visual C++ runtime including VCRUNTIME140.dll.
Linux requires glibc 2.34 or newer and libgcc_s.so.1. macOS builds require
verification on their target hardware before inclusion in a release.

Use `NativeLibraryPath` for an explicit library. The first successful load
fixes the library for the process. The optional Windows assembly build uses
`-p:TinyAsrEmbedWindows=true` to embed the original DLL. Its verified copy
is under `%LOCALAPPDATA%/TinyAsr.NET/native/<SHA-256>/tinyasr.dll`.
An invalid cache entry stops startup. Remove that entry before retrying.

## Installation and publishing

Build all eight packages from the repository root. In a consumer project,
install the SDK and one or more language packages. For a local test, use
the feed in the example. For NuGet.org, omit the `--source` option.

```powershell
pwsh -NoProfile -File scripts/package.ps1
dotnet add package AliHm.TinyAsr --version 0.1.0 --source D:/projects/TinyAsr.net/obj/packages
dotnet add package AliHm.TinyAsr.Models.Fa --version 0.1.0 --source D:/projects/TinyAsr.net/obj/packages
```

| Package | Model directory | Primary use |
| --- | --- | --- |
| AliHm.TinyAsr.Models.Fa | models/fa | Persian |
| AliHm.TinyAsr.Models.En | models/en-ru-uk | English |
| AliHm.TinyAsr.Models.Ar | models/ar | Arabic |
| AliHm.TinyAsr.Models.De | models/fr-de | German |
| AliHm.TinyAsr.Models.It | models/en-es-it-pt | Italian |
| AliHm.TinyAsr.Models.Lid | models/lid | Language detection |

A model package copies its model and Silero VAD into the application
output and publish directories. Resolve the file with
`ModelCatalog.ResolvePath(Path.Combine(AppContext.BaseDirectory, "models"), "fa")`.
The [model inventory](../models/README.md) lists additional language codes.
`AliHm.TinyAsr.Speakers` adds speaker analysis, depends on the SDK and CPU
ONNX Runtime, and uses the separately installed [speaker assets](../models/speakers/README.md).

The release script `scripts/publish-packages.ps1` checks the local package
digests before uploading to NuGet.org. It uses the configured NuGet API
key. Use it for a new release only. NuGet versions are immutable.

For a framework-dependent app, install the .NET 10 runtime. Self-contained
apps include the runtime. Single-file publication keeps model files alongside the application. Native libraries require extraction
and a writable per-user extraction directory. Use `DOTNET_BUNDLE_EXTRACT_BASE_DIR`
to select a private directory. These examples use win-x64. Substitute linux-x64
for Linux.

```powershell
dotnet publish -c Release -r win-x64 --self-contained false
dotnet publish -c Release -r win-x64 --self-contained true
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

The standard package uses `runtimes/<rid>/native/`. The host supplies the
resolved native directories. A project reference copies the matching library
beside the app. A Windows embedded build reads its resource and publishes a
verified copy atomically. Concurrent launches share the same digest directory.
Old digest directories persist until removed by the user after applications exit.
An explicit override takes precedence over both mechanisms.

## Native builds and updates

Build tools require Rust, a native linker and Python 3 for source verification
and the developer smoke test. Use Python 3.10 or later. Windows also needs
PowerShell 7, MSVC and the Windows SDK. On Linux use Bash, binutils and a C
linker. macOS requires Apple command-line tools. The source manifest lists the
approved revision and Git blob IDs. A check only reports upstream changes.

```powershell
pwsh -NoProfile -File scripts/build-native.ps1 -Check
pwsh -NoProfile -File scripts/build-native.ps1 -Revision c2e03f26442ab2e4b9e14c3919a85eede2f86d84
```

```bash
bash scripts/build-native.sh --check
bash scripts/build-native.sh c2e03f26442ab2e4b9e14c3919a85eede2f86d84
```

Rebuilding requires the local Persian model, VAD and digit fixture. The script
checks the staged binary before replacing the installed file. A new revision
requires a fresh API audit, updated source pins and release verification.
A different build digest requires review before packaging or embedding.
See the [verification matrix](../specs/007-cross-platform-packaging/verification.md).


## Standalone CLI

Build the CLI independently from the repository root. These commands create
self-contained executables. The model directory remains separate. Use the
Windows executable on Windows and the Linux executable on Linux.

```powershell
dotnet publish src/TinyAsr.Cli -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -o obj/cli-final/win-x64
dotnet publish src/TinyAsr.Cli -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -o obj/cli-final/linux-x64
```

On Windows use a native absolute path with backslashes if overriding
`DOTNET_BUNDLE_EXTRACT_BASE_DIR`. Forward slashes failed during host startup
on the tested machine. The default extraction location also passed.

```powershell
obj/cli-final/win-x64/TinyAsr.Cli.exe transcribe --root obj/cli-setup --input tests/native/fixtures/persian-digits.wav
```

```bash
obj/cli-final/linux-x64/TinyAsr.Cli transcribe --root obj/cli-setup --input tests/native/fixtures/persian-digits.wav
```

Both commands use the [explicit model setup](MODEL_MANAGEMENT.md) and should
print all ten digits. For Linux with a fresh checkout, use the existing
`models` root instead of `obj/cli-setup`.
