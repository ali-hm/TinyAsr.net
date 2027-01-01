# Speaker diarization

Diarization estimates who spoke when. A label such as S1 represents a voice
within the current recording. It is assigned again for each file. The same
person may speak several languages. The [AMI annotation labels](../tests/fixtures/speech/en/README.md)
are used only for evaluation.

## Install

Use the [speaker assets](../models/speakers/README.md) from the checkout or
install them into a local model root. The companion assembly uses CPU ONNX
Runtime. A timeline requires only these two models. Optional transcripts
use the original TinyASR engine. Automatic language selection also needs
the [TinyLID pair](LANGUAGE_DETECTION.md).

```powershell
pwsh -NoProfile -File scripts/download-speakers.ps1 -Root obj/speaker-setup
dotnet build TinyAsr.NET.sln -c Release
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- diarize --root obj/speaker-setup --input tests/fixtures/speech/en/ami-es2002a.wav --json
```

The installer uses PowerShell 7 and tar. It validates the archive and each
model before publishing. The loader rechecks the models. Recognition and
speaker inference never download files.

## CLI

Omit `--speakers` for automatic counting. Supply a known count from 1 to 16
to guide clustering. For the AMI recording, four speakers are annotated.
Use `--language auto` to classify each turn before recognition. Omit
`--language` for a timeline alone. JSON includes source-relative times.

```powershell
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- diarize --input tests/fixtures/speech/en/ami-es2002a-full.wav --speakers 4 --json
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- diarize --input tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav --speakers 2 --language auto --json
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- diarize --input tests/fixtures/speech/fa/neyshekar_054756.wav --speakers 1 --language fa
```

## SDK

Reference the [companion project](../src/TinyAsr.Speakers/TinyAsr.Speakers.csproj)
and use the [SDK audio formats](ARCHITECTURE.md).

```csharp
using TinyAsr.NET.Speakers;

await using var diarizer = await SpeakerDiarizer.CreateAsync("models");
var turns = await diarizer.DiarizeFileAsync(
    "tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav",
    speakerCount: 2, language: "auto");
foreach (var turn in turns)
    Console.WriteLine($"{turn.Start} {turn.Speaker} {turn.Decision?.Language} {turn.Transcript?.Text}");
```

A diarizer serializes requests, reuses both models and caches recognizers.
Cancellation is checked between native calls. Disposal drains active requests.
Speech input is bounded. The timeline, masks and embeddings grow with the
recording. Recognition splits long turns into pieces of up to 30 seconds.

## Interpretation

The segmentation model analyzes overlapping ten-second windows and estimates
up to two active voices per frame. The embedding model links local speaker
slots across windows. Short gaps between successive intervals of the same
speaker are joined. Intervals below 80 ms are dropped. Closely spaced voices,
short turns and noise can cause missed or incorrect labels. A requested count
guides clustering and cannot create evidence for absent voices.

Overlapping turns can share a time range. Their transcripts use the original
mixture. The [evaluation](../specs/010-speaker-diarization/verification.md)
records confusion, missed speech and false alarms. For short or mixed turns
the language decision may be uncertain. Use an explicit language when known.

For separate WAV estimates of two overlapping voices, use the [separation guide](SEPARATION.md).
The two track indices are local to the selected interval. They have no automatic
mapping to the diarization labels.

For a single transcript with names, language decisions and local overlap
separation, use the [meeting workflow](MEETINGS.md).
