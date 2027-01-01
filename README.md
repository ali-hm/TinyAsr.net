# TinyAsr.NET

Offline speech recognition for .NET 10 using the official TinyASR CPU library.
Persian is the default. The project includes five model packs, a standalone
CLI, a console example and a streaming sample. Verified targets are Windows x64
and Linux x64. See the [deployment matrix](specs/007-cross-platform-packaging/verification.md).

## NuGet

```powershell
dotnet add package AliHm.TinyAsr --version 0.1.0
dotnet add package AliHm.TinyAsr.Models.Fa --version 0.1.0
```

The [deployment guide](Docs/DEPLOYMENT.md) lists the separate language packages,
TinyLID and the optional speaker companion. Use the `models` directory under
`AppContext.BaseDirectory` for installed model packages.

## First transcription

From the checkout root, use the .NET 10 SDK. Windows needs the x64 Visual C++
runtime. Linux needs glibc 2.34 or later and libgcc_s.so.1. The repository
includes the native libraries, Persian model and required Silero VAD.

```powershell
dotnet build TinyAsr.NET.sln -c Release
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- transcribe --model models/fa/model.tzf --language fa --input tests/native/fixtures/persian-digits.wav
```

Expected text

> یک، دو، سه، چهار، پنج، شش، هفت، هشت، نه، صفر،

## CLI

Use `--json` for one UTF-8 JSON document on stdout. Errors go to stderr.
Exit status 0 indicates success, 1 an operational failure and 2 invalid usage.
The CLI accepts `--threads` from 1 to 256 and defaults to four. Without an
explicit model, it resolves the requested language from `--root` or `models`.

```powershell
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- models
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- models install --root obj/cli-setup --language fa --json
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- transcribe --root obj/cli-setup --input tests/native/fixtures/persian-digits.wav --json
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- benchmark --model models/fa/model.tzf --input tests/native/fixtures/persian-digits.wav
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- transcribe --language en --input tests/fixtures/speech/en/ami-es2002a.wav
```

Only `models install` and `models install-lid` request downloads. Listing inspects local packs. The
benchmark reports initialization, first use, three repeats and mean real-time
factor. An RTF of 0.06 means 1.2 seconds to process 20 seconds of audio.
The [full benchmark](specs/006-integration-cpu-benchmarks/verification.md) uses
different input and measures native and SDK paths under matched conditions.

## C# usage

Install the [local NuGet package](Docs/DEPLOYMENT.md) or reference
[src/TinyAsr.NET](src/TinyAsr.NET/TinyAsr.NET.csproj). Reuse the engine for
multiple requests. The VAD file belongs next to the model by default.

```csharp
using TinyAsr.NET;

await using var engine = await TinyAsrEngine.CreateAsync(new TinyAsrOptions
{
    ModelPath = "models/fa/model.tzf",
    Language = "fa",
    Threads = 4,
    MaximumConcurrentRequests = 2
});
var result = await engine.TranscribeFileAsync("tests/native/fixtures/persian-digits.wav");
Console.WriteLine(result.Text);
```

## Samples

The [console demo](samples/ConsoleDemo/Program.cs) supports `transcribe`,
`benchmark`, `models` and the existing multi-file invocation. The
[streaming sample](samples/StreamingDemo/Program.cs) replays ordered updates
from a prepared WAV. Its final line should match the [Persian reference](tests/fixtures/speech/fa/neyshekar_054756.txt).

```powershell
dotnet run --project samples/ConsoleDemo -c Release --no-build -- models/fa/model.tzf tests/native/fixtures/persian-digits.wav tests/fixtures/speech/fa/neyshekar_054756.wav
dotnet run --project samples/StreamingDemo -c Release --no-build -- models/fa/model.tzf tests/fixtures/speech/fa/neyshekar_054756.wav
```

- [Meeting transcript with named speakers, languages and times](Docs/MEETINGS.md)
- [Two-source audio separation and optional transcription](Docs/SEPARATION.md)
- [Speaker diarization and speaker-specific transcripts](Docs/SPEAKERS.md)
- [Automatic language detection and mixed-language recordings](Docs/LANGUAGE_DETECTION.md)
- [Architecture, audio and streaming](Docs/ARCHITECTURE.md)
- [Model setup, integrity and recovery](Docs/MODEL_MANAGEMENT.md)
- [Native ownership and troubleshooting](Docs/NATIVE_INTEROP.md)
- [Builds, packaging and deployment](Docs/DEPLOYMENT.md)
- [Speech fixtures, meetings and attribution](tests/fixtures/speech/README.md)
- [Accuracy, benchmarks and limitations](specs/006-integration-cpu-benchmarks/verification.md)

Project code uses [Apache 2.0](LICENSE). See [NOTICE](NOTICE) and the
[model inventory](models/README.md) for third-party terms.
