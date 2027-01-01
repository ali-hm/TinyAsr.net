# Meeting transcripts

Use the `meeting` command or `SpeakerDiarizer.TranscribeMeetingAsync` to
produce a single chronological transcript. Install the [speaker assets](../models/speakers/README.md),
[TinyLID and language packs](../models/README.md). Run from the checkout root.

```powershell
pwsh -NoProfile -File scripts/download-speakers.ps1
pwsh -NoProfile -File scripts/download-speakers.ps1 -Separation
dotnet build TinyAsr.NET.sln -c Release
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- meeting --input tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav --speakers 2 --names "Mohsen Salek,Anass Sedrati"
```

Add `--json` for one array with word timestamps and detector evidence. The
[quickstart](../specs/012-meeting-transcript/quickstart.md) shows both test
recordings. The names follow S1, S2 and so on. Omit `--speakers` for automatic
counting. The order of labels can change between files or with a different
speaker count. Verify the label map before using names. Unmapped voices use
their local label.

```csharp
using TinyAsr.NET.Speakers;

await using var diarizer = await SpeakerDiarizer.CreateAsync("models");
var names = new Dictionary<string, string> { ["S1"] = "Mohsen Salek", ["S2"] = "Anass Sedrati" };
var turns = await diarizer.TranscribeMeetingAsync(
    "tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav", new(2, names));
foreach (var turn in turns)
    Console.WriteLine($"{turn.Start}–{turn.End} {turn.Name} [{turn.Language ?? turn.Detection.ToString()}] {turn.Text}");
```

## Automatic meeting transcription

Run `TinyAsr.Cli auto meeting.wav` or call
`await SpeakerDiarizer.TranscribeMeetingFileAsync("meeting.wav")`.
The SDK uses local models by default. Pass `downloadMissingModels: true`
to acquire missing assets. Both estimate speaker count, use local labels
and handle overlapping speech.

The automatic workflow first checks each turn. If the language is uncertain,
it can use a confident language from the recording. The output marks those
turns with `(recording)` or `UsedRecordingLanguage` in JSON. A multilingual
recording can have short turns in a different language from the recording
as a whole. Use `meeting` for strict per-turn detection, or set
`UseRecordingLanguage = true` in `MeetingOptions` to enable this behavior.

## Reading a turn

Start, end and word times use the recording clock. Overlap can produce
simultaneous rows. A continuous turn longer than 30 seconds is split.
`Language` selects the recognizer. The default uses TinyLID. Set
`--language en` for a known English recording. The detector still runs
and `LanguageSupplied` distinguishes the override. `Detection`,
`DetectedLanguage` and `Confidence` retain the original evidence.

Strict per-turn mode retains uncertain, unavailable and no-speech turns with
no text. A recognized turn may also have an empty result. The CLI
prints `[no text]` when transcription is empty. A turn can contain a
language switch, so its label represents a single decision.

The speaker profiles guide local matches between overlapping voices and
two separated tracks. The workflow retains original speech outside the
overlap. `Original` means the timeline showed no overlap. `Separated`
means every overlapping part had a match. `Mixed` means one or more
parts stayed mixed. Short overlaps, extra voices and weak matches can
cause shared words or incorrect speaker assignments.

The [evaluation](../specs/012-meeting-transcript/verification.md) includes
the transcripts, actual name mappings and observed errors.
