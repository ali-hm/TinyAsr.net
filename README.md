# TinyAsr.NET

Offline speech recognition for .NET 10 using the official TinyASR CPU library.
The SDK and CLI detect spoken languages automatically. The project includes a standalone
CLI, a console example and a streaming sample. Verified targets are Windows x64
and Linux x64. See the [deployment matrix](specs/007-cross-platform-packaging/verification.md).

## Requirements

Windows x64 requires the [Microsoft Visual C++ v14 Redistributable (x64)](https://aka.ms/vc14/vc_redist.x64.exe), version **14.51.36231 or newer**.
Linux x64 requires glibc 2.34 or later and libgcc_s.so.1.

## Download the CLI

[Windows x64 ZIP](https://github.com/ali-hm/TinyAsr.net/releases/download/v0.3.0/TinyAsr.Cli-0.3.0-win-x64.zip) ·
[Linux x64 tar.gz](https://github.com/ali-hm/TinyAsr.net/releases/download/v0.3.0/TinyAsr.Cli-0.3.0-linux-x64.tar.gz) ·
[Release notes and checksums](https://github.com/ali-hm/TinyAsr.net/releases/tag/v0.3.0)

Extract the archive and keep its files together. The release includes the
.NET runtime, native libraries and speaker tools. It downloads missing models
on demand and verifies them before use. Audio stays local. Use `--offline`
to require cached files and `--root DIR` for a custom cache.

The default model directory is `./models` in the current working directory.
For a meeting, use `auto` to get speaker labels, timestamps, languages and
text. Add `--json` for word times and detection evidence.

```powershell
./TinyAsr.Cli.exe auto meeting.wav
./TinyAsr.Cli.exe transcribe speech.wav
./TinyAsr.Cli.exe transcribe speech.wav --offline
./TinyAsr.Cli.exe models --json
```

On Linux use `./TinyAsr.Cli` in place of `./TinyAsr.Cli.exe`. The
[quickstart](specs/017-automatic-transcription/quickstart.md) covers prerequisites and extraction.

```bash
./TinyAsr.Cli detect --input conversation.wav --window-seconds 30 --json
./TinyAsr.Cli transcribe --input conversation.wav --language auto --adaptive --max-window-seconds 40
./TinyAsr.Cli diarize --input meeting.wav --speakers 2
./TinyAsr.Cli meeting --input meeting.wav --speakers 2 --names Sara,Amin --json
./TinyAsr.Cli separate --input meeting.wav --output tracks --start 10 --end 18 --language auto
```

## NuGet

```powershell
dotnet add package AliHm.TinyAsr --version 0.3.0
```

- [AliHm.TinyAsr](https://www.nuget.org/packages/AliHm.TinyAsr) provides recognition, streaming, TinyLID, model management and native CPU libraries.
- [AliHm.TinyAsr.Lid](https://www.nuget.org/packages/AliHm.TinyAsr.Lid) references the SDK for language detection.
- [AliHm.TinyAsr.Speakers](https://www.nuget.org/packages/AliHm.TinyAsr.Speakers) adds diarization, separation and meeting transcripts.

These three packages use external models. For an existing application, remove
`AliHm.TinyAsr.Models.*` references and point the SDK at the model directory
or enable downloads. See the [deployment guide](Docs/DEPLOYMENT.md) and
[language inventory](models/README.md).

## First transcription

From the checkout root, use the .NET 10 SDK. The repository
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
explicit language, it uses TinyLID to select a pack from `--root` or `models`.

```powershell
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- models
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- models install --root obj/cli-setup --language fa --json
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- transcribe --root obj/cli-setup --language fa --input tests/native/fixtures/persian-digits.wav --json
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
    DownloadMissingModels = true
});
var result = await engine.TranscribeFileAsync("speech.wav");
Console.WriteLine($"{result.Language} {result.Text}");
```

The engine selects a language for each recording and reuses loaded models.
Omit `DownloadMissingModels` for offline use. Set `Language = "fa"` for
a known language or use `ModelPath = "models/fa/model.tzf"` for a specific
file. Call `await engine.TranscribeAsync(samples, 16000)` for mono PCM.
For live streaming, select a language before starting the session.
See the [language guide](Docs/LANGUAGE_DETECTION.md) for mixed-language files.

### External folders and downloads

Set `ModelRoot` for a custom directory or `ModelRoots` for several. Searches follow
the order supplied. Downloads are off by default. Set `DownloadMissingModels`
to fetch missing files into the first search root. That directory must be writable. The SDK verifies pinned hashes and can use
this project's GitHub mirror when the upstream source is unavailable.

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

Add `AliHm.TinyAsr.Speakers` for a one-call meeting transcript.

```csharp
using TinyAsr.NET.Speakers;

var turns = await SpeakerDiarizer.TranscribeMeetingFileAsync("meeting.wav", downloadMissingModels: true);
foreach (var turn in turns)
    Console.WriteLine($"{turn.Start}–{turn.End} {turn.Name} [{turn.Language}] {turn.Text}");
```

This estimates speaker count and handles overlap. See the [speaker workflow table](Docs/SPEAKERS.md)
for the available paths and the [meeting guide](Docs/MEETINGS.md) for how
recording-level language evidence helps uncertain turns. For repeated use,
create a diarizer with the same search roots. Speaker labels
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

For labels alone call `diarizer.DiarizeFileAsync("meeting.wav", language: null)`.
For audio-only separation pass `new SeparationOptions(Language: null)`. See the [package examples](packaging/Speakers.md)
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
