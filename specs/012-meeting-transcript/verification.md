# Meeting transcript verification

The Windows x64 .NET 10 Release build and the `--meeting-transcript` integration
suite passed with CPU inference. The [quickstart](quickstart.md) shows the
commands and local name maps. The text files render the same turns as the
structured reports. The tests checked every turn and word against the source
clock. The integration runner used one instance for both recordings and a
Persian clip, then verified cancellation and disposal.

| Recording | Turns | With text | Words | Original | Separated | Mixed |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| AMI ES2002a | 276 | 134 | 2,171 | 107 | 65 | 104 |
| Persian–English interview | 44 | 29 | 757 | 42 | 2 | 0 |

## English meeting

[Readable transcript](ami.txt) · [Timed words and language decisions](ami.json) · [Reference](../../tests/fixtures/speech/en/ami-es2002a-full.tsv)

The full 1,272.64-second recording uses the [speaker mapping](../010-speaker-diarization/verification.md)
from the four-speaker run. The introductions give Laura (B/S1), Andrew
(D/S2), David (A/S3) and Craig (C/S4). These names are supplied metadata.
The introductions of Laura, David and Andrew were assigned correctly.
Craig's introduction near 87.36 seconds was assigned to Andrew and
transcribed as “I'm Greg”. The whole-recording speaker error was 22.60%
in the supplied-count diarization run. Splitting a long turn for recognition
adds one row.

The caller supplied English. TinyLID independently detected English in 54
turns, reported 137 uncertain and 81 no-speech decisions, and selected
four unavailable languages. The override retains those decisions.

The separator matched Laura's “regions and stuff” and Andrew's “frequencies
or something” on overlapping rows near 554 seconds. The first implementation
split a 2.008-second overlap into a two-second block and an 8 ms remainder,
leaving it marked mixed. Balancing the blocks and including context for
voice comparison resolved that case. Short overlaps under 250 ms and weak
matches remain mixed. A matched turn can still contain recognition errors.

## Interview

[Readable transcript](interview.txt) · [Timed words and language decisions](interview.json) · [Source credits](../../tests/fixtures/speech/fa/README.md)

The 291.92775-second interview uses automatic language detection. Anass Sedrati
(S2) asks an English question at 23.45 seconds. Mohsen Salek (S1) introduces
himself in Persian at 34.53 seconds. TinyLID identified 26 Persian and four
English turns, including one English decision with empty text. Ten turns were
uncertain and two had no speech. A Spanish decision gave empty text and an
Azerbaijani decision had no available pack. Both were incorrect for this
recording. The two separated rows around 13.7 seconds had no recognized text.

The interview lacks an independent speaker-aligned reference. Its names
come from the source credits and the introduction. No reference-based
accuracy score is available.

## Reproduction

```powershell
dotnet build TinyAsr.NET.sln -c Release
dotnet run --project tests/TinyAsr.IntegrationTests -c Release --no-build -- --meeting-transcript
```

The runner writes JSON in `obj/amiMeet.json` and `obj/intMeet.json`. The CLI
also returned Persian text for the short Neyshekar sample. Blank names and
an invalid count returned exit code 2.
