# Verification

Windows 11 x64, .NET 10.0.13 and the verified TinyASR DLL. The Linux x64 CLI
also ran the detector and recognized the same four controlled intervals under
Ubuntu WSL2. The Release build, standard tests, integration suite and package
inspection passed. The [detector guide](../../Docs/LANGUAGE_DETECTION.md)
includes the commands. The [native audit](../../Docs/UPSTREAM_API_AUDIT.md)
records the ABI and lifetimes.

## Assets

The [pinned GitHub tree](https://github.com/dkaraush/tinyasr/tree/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/models)
contains the 3,878,012-byte TinyLID archive, Git blob
`80dfd7679551ab9c2e8e4319e77810aeadea3dd8`. The expanded file is 4,443,098 bytes.
The [manifest](../../models/manifest.json) records both SHA-256 digests and
the MIT Silero VAD. The [upstream license](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/README.md#license)
covers the detector under Apache 2.0. A fresh installation passed native loading
and returned 79 classes. Repeating installation reused the verified pair.
No recognizer, VAD or detector binaries were included in the NuGet package.

## Language evaluation

The [results](detection.json) contain the observed scores, statuses, durations
and text. Labels use the source recording languages. The 33 recordings include
two AMI excerpts and the original speech fixtures. The 0.60 default is a
provisional threshold derived from this sample. Known correct predictions
scored at least 0.815. One Persian clip containing an English abbreviation
initially ranked Uzbek at 0.533 and was rejected. This is a missed Persian
decision, with no automatic substitution. This small corpus is not an
independent validation of the threshold.

| Language | Clips | Correct | Uncertain | Incorrect accepted |
| --- | ---: | ---: | ---: | ---: |
| fa | 25 | 24 | 1 | 0 |
| en | 3 | 3 | 0 | 0 |
| ar | 1 | 1 | 0 | 0 |
| de | 2 | 2 | 0 | 0 |
| it | 2 | 2 | 0 | 0 |

## Mixed speech and meetings

The integration runner builds a controlled WAV in temporary storage from the
[attributed sources](../../tests/fixtures/speech/README.md). It places
Neyshekar 054756 at 0 s, the JFK excerpt at 8 s and Neyshekar 056004 at 24 s,
with silence filling the gaps. The expected windows were fa, en, en, fa.
All four matched, with word times inside their original intervals and two
recognizer loads across repeated turns. The real Wikimedia interview produced
26 Persian, five English and six uncertain intervals. The first 24 seconds
were uncertain, which omitted the opening exchange. The full interview has
no independently timed language reference.

The full English AMI ES2002a meeting produced 160 successive intervals ending
at 21:12.64. There were 61 English decisions, 83 uncertain, 14 no-speech,
one German at 11:20 and one Danish at 15:04. German yielded empty text and
Danish had no available pack. The full-file decision returned English at
0.800 with 30 seconds of speech. For a known English meeting use explicit
English recognition to avoid losing these windows.

## Limits and safety

Single detection holds up to 480,000 speech samples and a 128,000-sample
scratch buffer. Segmented recognition uses one eight-second speech buffer
and bounded eight-second source windows with the existing WAV reader and
resampler. Result text and metadata grow with the number of intervals.
During the long meeting the observed process peak reached 162,922,496 bytes
while running. The final process peak was unavailable. The audio buffers are
independent of file duration. The real long-file decision stopped at exactly
30 seconds of speech.

Checked missing and corrupt detector assets, invalid audio, silence, an
unavailable English pack, low-confidence speech, two simultaneous detections,
cancellation, reuse and disposal during active recognition. The detector
handle count returned to zero and recognizer loads matched releases. Explicit
recognition and offline inference work independently of detector acquisition.
The isolated Persian digits scored 0.333 and returned Uncertain, while the
explicit Persian mode returned all ten digits.


## Configurable window verification

The Release solution and unit suite passed. The original `--lid` suite
retained its 33-clip baseline, controlled multilingual sequence and resource
checks. The `--lid-windows` suite verified all 43 meeting intervals, no
recognizer loads during detection, silence, final partial windows, cancellation
and reuse. Invalid CLI settings returned exit status 2. A threshold of 1.0 on
a repeated real Persian recording forced uncertain retries. The 40-second
cap analyzed 32.400 seconds of speech. The 60-second cap analyzed 48.856
seconds. The final partial intervals ended at exactly 64 seconds.

| Recording and mode | Intervals | Decisions | Words |
| --- | ---: | --- | ---: |
| AMI ES2002a, fixed 30 s | 43 | 33 English, 10 uncertain | 1,843 |
| AMI ES2002a, adaptive 40 s | 83 | 72 English, 7 uncertain, 3 no speech, 1 Danish | 1,861 |
| Wikimedia interview, adaptive 60 s | 27 | 23 Persian, 2 English, 2 uncertain | 644 |

All CLI intervals were contiguous and all word times remained inside their
source intervals. The meeting ended at 21:12.64. Its last fixed interval lasted
12.64 seconds. Using the [comparison methodology](window-comparison.md), fixed
30-second detection covered 91.0% of annotated speech with no wrong language
labels. Adaptive 40-second detection covered 92.3% and mislabeled 0.9% as Danish
at 15:04–15:12. The adaptive interview left the opening minute uncertain. It
covered approximately 35.6% of the sampled English and 85.8% of the sampled
Persian, compared with 64.4% and 95.4% for the default eight-second windows.

Run the additional checks on Windows x64 with the local models and fixtures.

```powershell
dotnet run --project tests/TinyAsr.IntegrationTests -c Release --no-build -- --lid-windows
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- transcribe --language auto --adaptive --input tests/fixtures/speech/en/ami-es2002a-full.wav --json
```
