# TinyAsr.NET

Offline speech recognition for .NET 10 using the official TinyASR CPU library.
Persian is the default. The project includes five model packs, a standalone
CLI, a console example and a streaming sample. Verified targets are Windows x64
and Linux x64. See the [deployment matrix](specs/007-cross-platform-packaging/verification.md).

## Download the CLI

[Windows x64 ZIP](https://github.com/ali-hm/TinyAsr.net/releases/download/v0.2.0/TinyAsr.Cli-0.2.0-win-x64.zip) ·
[Linux x64 tar.gz](https://github.com/ali-hm/TinyAsr.net/releases/download/v0.2.0/TinyAsr.Cli-0.2.0-linux-x64.tar.gz) ·
[Release notes and checksums](https://github.com/ali-hm/TinyAsr.net/releases/tag/v0.2.0)

Extract the archive and keep its files together. The release includes the
.NET runtime, native libraries and speaker tools. It downloads missing models
on demand and verifies them before use. Audio stays local. Use `--offline`
to require cached files and `--root DIR` for a custom cache.

```powershell
./TinyAsr.Cli.exe transcribe --input speech.wav --language fa
./TinyAsr.Cli.exe transcribe --input speech.wav --language fa --offline
./TinyAsr.Cli.exe models --json
```

On Linux use `./TinyAsr.Cli` in place of `./TinyAsr.Cli.exe`. The
[quickstart](specs/015-cli-release/quickstart.md) covers prerequisites and extraction.

```bash
./TinyAsr.Cli detect --input conversation.wav --window-seconds 30 --json
./TinyAsr.Cli transcribe --input conversation.wav --language auto --adaptive --max-window-seconds 40
./TinyAsr.Cli diarize --input meeting.wav --speakers 2
./TinyAsr.Cli meeting --input meeting.wav --speakers 2 --names Sara,Amin --json
./TinyAsr.Cli separate --input meeting.wav --output tracks --start 10 --end 18 --language auto
```

## NuGet

```powershell
dotnet add package AliHm.TinyAsr --version 0.2.0
dotnet add package AliHm.TinyAsr.Models.Fa --version 0.2.0
```

The SDK includes native CPU libraries for Windows and Linux x64. Pick the
model packages you need. Each copies its assets and Silero VAD to the
application's `models` directory. The SDK and both companions work with
external folders and ship without model weights.

| Package | Model directory | Coverage |
| --- | --- | --- |
| AliHm.TinyAsr.Models.Fa | models/fa | Persian |
| AliHm.TinyAsr.Models.EnRuUk | models/en-ru-uk | English, Russian, Ukrainian |
| AliHm.TinyAsr.Models.Ar | models/ar | Arabic |
| AliHm.TinyAsr.Models.FrDe | models/fr-de | French, German |
| AliHm.TinyAsr.Models.EnEsItPt | models/en-es-it-pt | English, Spanish, Italian, Portuguese |
| AliHm.TinyAsr.Models.Lid | models/lid | Language detection |

- [AliHm.TinyAsr](https://www.nuget.org/packages/AliHm.TinyAsr/0.2.0) provides recognition, streaming, TinyLID and model management.
- [AliHm.TinyAsr.Lid](https://www.nuget.org/packages/AliHm.TinyAsr.Lid/0.2.0) brings in the SDK for language detection. Add `Models.Lid` for the detector files.
- [AliHm.TinyAsr.Speakers](https://www.nuget.org/packages/AliHm.TinyAsr.Speakers/0.2.0) adds diarization, separation and meeting transcripts. Supply the [speaker weights](models/speakers/README.md) separately or enable downloads.

For compatibility, `Models.En`, `Models.De` and `Models.It` depend on
`Models.EnRuUk`, `Models.FrDe` and `Models.EnEsItPt` respectively.
English uses the first valid English pack, preferring EnRuUk within a folder.
See the [deployment guide](Docs/DEPLOYMENT.md) for publishing and signing.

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

## CLI from source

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

Source builds stay offline by default. Use `--download-missing` or an explicit
`models install` or `models install-lid` command. Listing inspects local packs. The
benchmark reports initialization, first use, three repeats and mean real-time
factor. An RTF of 0.06 means 1.2 seconds to process 20 seconds of audio.
The [full benchmark](specs/006-integration-cpu-benchmarks/verification.md) uses
different input and measures native and SDK paths under matched conditions.

## C# usage

Install the NuGet packages above or reference
[src/TinyAsr.NET](src/TinyAsr.NET/TinyAsr.NET.csproj). Reuse the engine for
multiple requests. The VAD file belongs next to the model by default.

```csharp
using TinyAsr.NET;

await using var engine = await TinyAsrEngine.CreateAsync(new TinyAsrOptions
{
    ModelRoot = Path.Combine(AppContext.BaseDirectory, "models"),
    Language = "fa",
    Threads = 4,
    MaximumConcurrentRequests = 2
});
var result = await engine.TranscribeFileAsync("speech.wav");
Console.WriteLine(result.Text);
```

For a known file, replace `ModelRoot` with `ModelPath = "models/fa/model.tzf"`.
The engine loads one model and reuses it across requests. Keep one engine per
language or use the detector to route mixed-language recordings. For normalized
PCM, call `await engine.TranscribeAsync(samples, 16000)`. For live audio, feed
mono 16 kHz chunks to a stream created with `await engine.StartStreamingAsync()`.

### External folders and downloads

Use the SDK alone when models live outside the application. Searches follow
the order supplied. Downloads are off by default. Set `DownloadMissingModels`
to fetch missing files into the first search root. That directory must be writable. The SDK verifies pinned hashes and can use this project's
GitHub mirror when the upstream source is unavailable.

```csharp
using TinyAsr.NET;

string[] roots = [@"D:\Speech\cache", @"D:\Speech\shared"];
await using var english = await TinyAsrEngine.CreateAsync(new()
{
    ModelRoots = roots, Language = "en", DownloadMissingModels = true
});
Console.WriteLine((await english.TranscribeFileAsync("speech.wav")).Text);

await using var detector = await TinyAsrLanguageDetector.CreateAsync(roots, downloadMissingModels: true);
var decision = await detector.DetectFileAsync("speech.wav");
Console.WriteLine($"{decision.Status} {decision.Language}");
var intervals = await detector.TranscribeFileAsync("conversation.wav",
    new TinyAsrWindowOptions(8, Adaptive: true, MaxWindowSeconds: 40));
foreach (var interval in intervals)
    Console.WriteLine($"{interval.Start}–{interval.End} {interval.Decision.Language} {interval.Transcript?.Text}");
```

### Meeting transcripts and overlapping voices

Add `AliHm.TinyAsr.Speakers` and use the same search roots. Speaker labels
refer to one recording. Assign names after checking the voices against the audio.

```csharp
using TinyAsr.NET.Speakers;

string[] roots = [@"D:\Speech\cache", @"D:\Speech\shared"];
await using var diarizer = await SpeakerDiarizer.CreateAsync(roots, downloadMissingModels: true);
var names = new Dictionary<string, string> { ["S1"] = "Sara", ["S2"] = "Amin" };
var transcript = await diarizer.TranscribeMeetingAsync("meeting.wav", new(2, names));
foreach (var turn in transcript)
    Console.WriteLine($"{turn.Start}–{turn.End} {turn.Name} {turn.Language} {turn.Text}");

await using var separator = await SpeakerSeparator.CreateAsync(roots, downloadMissingModels: true);
var pair = await separator.SeparateFileAsync("meeting.wav", "new-output",
    new SeparationOptions(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(18), "auto"));
foreach (var track in pair.Tracks)
    Console.WriteLine($"{track.Path} {track.Transcript?.Text}");
```

For labels alone call `diarizer.DiarizeFileAsync("meeting.wav", speakerCount: 2)`.
For audio-only separation omit the language. See the [package examples](packaging/Speakers.md)
and [detector guide](packaging/Lid.md).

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
