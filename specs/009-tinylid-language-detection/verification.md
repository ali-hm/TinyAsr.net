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
