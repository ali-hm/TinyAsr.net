# AliHm.TinyAsr.Speakers

Offline speaker diarization, overlapping voice separation and timed meeting
transcripts for .NET 10. The package references AliHm.TinyAsr and CPU ONNX
Runtime. Speaker weights are external. The default directory is `./models` under the current working directory.

```powershell
dotnet add package AliHm.TinyAsr.Speakers
```

Windows x64 requires the [Microsoft Visual C++ v14 Redistributable (x64)](https://aka.ms/vc14/vc_redist.x64.exe), version **14.51.36231 or newer**.

## Transcribe a meeting

```csharp
using TinyAsr.NET.Speakers;

var turns = await SpeakerDiarizer.TranscribeMeetingFileAsync("meeting.wav", downloadMissingModels: true);
foreach (var turn in turns)
    Console.WriteLine($"{turn.Start}–{turn.End} {turn.Name} [{turn.Language}] {turn.Text}");
```

The one-call workflow estimates speaker count, assigns local labels and
uses TinyLID per turn. For uncertain speech it can use a confident language
from the recording. Check `UsedRecordingLanguage` for those turns.
Omit `downloadMissingModels` for offline use.

## Supply models

Use the [speaker assets](https://github.com/ali-hm/TinyAsr.net/blob/main/models/speakers/README.md).
Diarization needs `segmentation.onnx` and `embedding.onnx`. Separation
needs `separation.onnx`. The combined workflow uses all three, TinyLID
and language packs. Give a folder containing the ONNX files, or a root
containing a `speakers` subdirectory.

```csharp
using TinyAsr.NET.Speakers;

string[] roots = [@"D:\Speech\speakers", @"D:\Speech\lid", @"D:\Speech\languages"];
await using var diarizer = await SpeakerDiarizer.CreateAsync(roots);
var turns = await diarizer.DiarizeFileAsync("meeting.wav");
foreach (var turn in turns)
    Console.WriteLine($"{turn.Start}–{turn.End} {turn.Speaker}");
```

Diarization detects language and transcribes per turn by default. Pass
`language: null` for a timeline alone or a specific language to override detection.

## Meeting transcript

```csharp
var names = new Dictionary<string, string> { ["S1"] = "Sara", ["S2"] = "Amin" };
var transcript = await diarizer.TranscribeMeetingAsync("meeting.wav", new(2, names));
foreach (var turn in transcript)
    Console.WriteLine($"{turn.Start}–{turn.End} {turn.Name} {turn.Language} {turn.Text}");
```

Labels are local to a recording. Verify name assignments against the
recording. Ambiguous overlaps may remain mixed. Inspect `turn.Audio`,
`turn.Detection` and `turn.Words` for the evidence and timestamps.

## Separate two overlapping voices

```csharp
await using var separator = await SpeakerSeparator.CreateAsync(roots);
var pair = await separator.SeparateFileAsync("meeting.wav", "new-output",
    new SeparationOptions(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(18), "auto"));
foreach (var track in pair.Tracks)
    Console.WriteLine($"{track.Path} {track.Transcript?.Text}");
```

Use a new output directory. Track indices can change speakers across
pauses. Use `new SeparationOptions(Language: null)` for audio only.

Call `SpeakerDiarizer.CreateAsync()` or `SpeakerSeparator.CreateAsync()`
for the default directory. For opt-in downloads use `SpeakerDiarizer.CreateAsync(roots, downloadMissingModels: true)`
or the equivalent separator call. Missing files go into the first root.
Reuse the same cache as the SDK or CLI. Run the CLI's `models --json`
command to find its directory. The SDK verifies each file before use.
See the [meeting guide](https://github.com/ali-hm/TinyAsr.net/blob/main/Docs/MEETINGS.md).
