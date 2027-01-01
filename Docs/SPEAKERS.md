# Speaker diarization

Diarization estimates who spoke when. A label such as S1 represents a voice
within the current recording. It is assigned again for each file. The same
person may speak several languages. The [AMI annotation labels](../tests/fixtures/speech/en/README.md)
are used only for evaluation.

## Choose a speaker workflow

For a meeting with unknown speakers, run `TinyAsr.Cli auto meeting.wav`.
It estimates the speaker count, assigns labels such as S1 and S2, handles
overlap and returns a timed transcript. Add `--json` for word timestamps
and detection evidence. In C# use `SpeakerDiarizer.TranscribeMeetingFileAsync("meeting.wav")`.

| CLI | SDK | Result |
| --- | --- | --- |
| `auto meeting.wav` | `SpeakerDiarizer.TranscribeMeetingFileAsync` | One chronological transcript with speaker labels, languages and times. A confident recording language can help uncertain turns. |
| `meeting meeting.wav` | `diarizer.TranscribeMeetingAsync` | Timed transcript with local overlap processing and per-turn decisions. Supply names or a known language if available. |
| `diarize meeting.wav` | `diarizer.DiarizeFileAsync` | Speaker turns and text from the original recording. Use `--no-transcript` for labels alone. |
| `separate meeting.wav` | `separator.SeparateFileAsync` | Two estimated voice tracks and their transcripts. Use `--no-transcript` for audio only. |

### Model paths

Paths are relative to the model root, which defaults to `./models`.
Use `--root DIR` or pass a directory to the SDK factory.

| Path | Purpose |
| --- | --- |
| `speakers/segmentation.onnx` | Detects speech boundaries and simultaneous voices. |
| `speakers/embedding.onnx` | Compares voice characteristics to group turns under local speaker labels. |
| `speakers/separation.onnx` | Estimates two audio sources for separation and meeting overlaps. |
| `lid/tinylid.bin` and `lid/silero_vad.onnx` | Select a language from speech. |
| `<pack>/model.tzf` and `<pack>/silero_vad.onnx` | Recognize text and word times for the selected language. |

The [model inventory](../models/README.md) lists the available packs.
Labels are local to the file. A name requires a verified speaker mapping.

## Install

Use the [speaker assets](../models/speakers/README.md) from the checkout or
install them into a local model root. The companion assembly uses CPU ONNX
Runtime. A timeline requires only these two models. Optional transcripts
use the original TinyASR engine. Automatic language selection also needs
the [TinyLID pair](LANGUAGE_DETECTION.md).

```powershell
pwsh -NoProfile -File scripts/download-speakers.ps1 -Root obj/speaker-setup
dotnet build TinyAsr.NET.sln -c Release
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- diarize --no-transcript --root obj/speaker-setup --input tests/fixtures/speech/en/ami-es2002a.wav --json
```

The installer uses PowerShell 7 and tar. It validates the archive and each
model before publishing. The loader rechecks the models. Recognition and
speaker inference can use locally installed files. Enable downloads with `--download-missing` in a source build.

## CLI

Omit `--speakers` for automatic counting. Supply a known count from 1 to 16
to guide clustering. For the AMI recording, four speakers are annotated.
The default classifies each turn before recognition. Use `--no-transcript`
for a timeline alone. JSON includes source-relative times.

```powershell
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- diarize --input tests/fixtures/speech/en/ami-es2002a-full.wav --speakers 4 --no-transcript --json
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
    speakerCount: 2);
foreach (var turn in turns)
    Console.WriteLine($"{turn.Start} {turn.Speaker} {turn.Decision?.Language} {turn.Transcript?.Text}");
```

Pass `language: null` to request only speaker labels and timestamps.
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
