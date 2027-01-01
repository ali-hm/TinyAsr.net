# Two-source speech separation

Use separation when two voices overlap. The optional [speaker companion](SPEAKERS.md)
produces two synchronized mono WAV files. Each track represents an estimated
source within the selected interval. Track numbers carry no speaker identity.
For the timeline of who spoke when, use diarization.

## Setup

The [model manifest](../models/speakers/manifest.json) pins the 16 kHz
Conv-TasNet model. The [asset notes](../models/speakers/README.md) include
source credits and license terms. The model is separate from the SDK package.
Use the local checkout or install it before processing.

```powershell
pwsh -NoProfile -File scripts/download-speakers.ps1 -Separation
dotnet build TinyAsr.NET.sln -c Release
```

If the download is interrupted, supply the downloaded file with
`-SeparationFile path/to/convtasnet_16k.onnx`. The installer and the SDK
both verify the digest. The separation model can run independently of the
diarization assets. Use `--download-missing` for on-demand installation in a source build.

## CLI

By default the CLI creates `<input-stem>-tracks` in the working directory.
Use `--output` to choose another new directory. The start and end are seconds from the
beginning of the recording. Omit them to process the entire WAV. Provide
`--language en` for English transcription. The default selects a language
per track. Use `--no-transcript` for audio alone. The examples use
real input with two simultaneous voices in the meeting and a possible overlap
in the interview.

```powershell
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- separate --input tests/fixtures/speech/en/ami-es2002a-full.wav --start 552 --end 560 --output obj/ami-pair --language en --json
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- separate --input tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav --start 10 --end 18 --output obj/interview-pair --language auto --json
```

Each directory contains `track-1.wav` and `track-2.wav`. The JSON includes
the original time range, frame count, silence status, uncertain joins and
optional transcripts. Word times use the original recording clock. The
audio files begin at the selected start. To repeat a request, choose another
output directory.

## C# usage

```csharp
using TinyAsr.NET.Speakers;

await using var separator = await SpeakerSeparator.CreateAsync("models");
var result = await separator.SeparateFileAsync(
    "tests/fixtures/speech/en/ami-es2002a-full.wav", "obj/meeting-pair",
    new SeparationOptions(TimeSpan.FromSeconds(552), TimeSpan.FromSeconds(560), "en"));
foreach (var track in result.Tracks)
    Console.WriteLine($"{track.Path} {track.Transcript?.Text}");
```

For a whole recording use `await separator.SeparateFileAsync("meeting.wav")`.
For audio alone pass `options: new SeparationOptions(Language: null)`.

## Limitations

This model estimates two sources. One voice may leak into both tracks.
With more than two simultaneous voices, the estimates can contain multiple
people. An explicit source count other than two is rejected. For a known
single-speaker passage use normal transcription. A quiet track alone does
not prove a speaker is absent.

The SDK converts supported PCM input to 16 kHz mono. It runs four-second
windows with two seconds of overlap. The SDK scales both estimates together
to match the input energy and prevent PCM clipping. Clipped input can still
distort the result. Correlation guides permutation and polarity correction.
A complementary cosine crossfade joins windows.
Ambiguous joins indicate weak or conflicting evidence for track continuity.
The same voice can move between tracks across a pause, even with no warning.
The full interview showed this behavior. Use diarization to follow a voice
across turns and separation to inspect a short overlap.
Silence produces two zero-filled files. The final partial window is padded
and trimmed to the requested length.

Each separator reuses the model and serializes requests. Cancellation is
checked between native calls. The files are staged and published together
after successful processing. The [evaluation](../specs/011-speaker-separation/verification.md)
explains the controlled quality test and the limits of real recording evidence.
