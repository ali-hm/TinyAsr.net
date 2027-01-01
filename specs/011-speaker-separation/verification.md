# Separation verification

The [.NET 10 SDK and CLI guide](../../Docs/SEPARATION.md) and [quickstart](quickstart.md)
give the commands. The [JSON report](separation.json) records unrounded scores,
duration and recognition output. Tests used Windows 11 x64, CPU ONNX Runtime
1.32.0 with four threads and the [pinned model](../../models/speakers/manifest.json).
The [model audit](../../Docs/SPEAKER_MODEL_AUDIT.md) covers the verified tensor
contract and level correction. All recognition used the official TinyASR engine.

## Known sources

The integration test adds two 16 kHz mono recordings sample by sample and
rounds the mixture to PCM16. Each source contributes 108,480 samples
(6.78 seconds). A is [Neyshekar 054756](../../tests/fixtures/speech/fa/neyshekar_054756.wav).
B is the first 6.78 seconds of [JFK](../../tests/fixtures/speech/en/jfk.wav)
or [ManaTTS 48-76](../../tests/fixtures/speech/fa/mana-48-76.wav).
The first pair uses a peak of 0.45 for each voice. The other pairs match
source energy and apply a shared gain for a combined peak bound of 0.9.

The [scorer](../../tests/TinyAsr.IntegrationTests/SeparationScore.cs) projects
each estimate onto each reference and measures the ratio of projected signal
to residual energy. It selects the assignment with the highest summed SI-SDR.
All three runs matched A to track 2. Values below are in dB. The mean gain
compares the two separated estimates with the same mixture scored against
each source.

| Mixture | A before | A after | B before | B after | Mean gain |
| --- | ---: | ---: | ---: | ---: | ---: |
| Persian and English, equal peaks | -6.80 | 6.41 | 6.83 | 13.89 | +10.14 |
| Persian and English, equal energy | 0.01 | 11.46 | 0.01 | 11.47 | +11.46 |
| Two Persian sources, equal energy | -0.06 | 6.41 | -0.06 | 7.10 | +6.81 |

The initial direct PCM conversion clipped both estimates. Mean changes were
-4.73, -4.55 and -2.82 dB respectively. Matching the combined output energy
to the input and limiting the peak before crossfade corrected that failure.
The regression now requires a positive improvement on each mixture.
These measurements apply to the controlled pairs.

## Real speech

The [AMI ES2002a meeting](../../tests/fixtures/speech/en/ami-es2002a-full.wav)
excerpt covers 552–560 seconds. The [word reference](../../tests/fixtures/speech/en/ami-es2002a-full.tsv)
shows simultaneous B and D speech from 553.78 to 558.06 seconds. The raw
mixture transcript interleaved “regions and stuff” with “frequencies or
something”. Track 1 contained the former phrase from B and track 2 the
latter from D. Track 1 included an extra “here”. Both transcripts omitted
hesitations. The CLI returned 8 and 11 word segments respectively.

The [Persian–English interview](../../tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav)
excerpt covers 10–18 seconds, including a possible overlap near 13.7 seconds
in the [diarization report](../010-speaker-diarization/diarization.json).
TinyLID was uncertain on track 1 (0.368), so the SDK withheld its transcript.
Track 2 was Persian (0.724) and returned nine words.

Each excerpt yielded two mono PCM16 files at 16 kHz with 128,000 frames per
track, zero ambiguous joins and all word times inside the source range.
The self-contained Linux x64 CLI on Ubuntu WSL2 produced byte-identical WAVs
and matching text for both excerpts. Neither recording has isolated sources
in this checkout. Only the controlled pairs support reference SI-SDR scores.

## Full recordings

The CLI ran without `--start`, `--end` or `--language`. The output is a pair
of audio estimates for each recording. The following wall times are single
Windows CPU runs. A separate WAV reader checked all samples against the
source frame count and verified both channels were nonempty, 16 kHz, mono
and PCM16. None of the four tracks reached the PCM16 limits. The observed working set
was about 523 MiB during both audio-only runs.

| Recording | Frames per track | Ambiguous joins | Elapsed seconds |
| --- | ---: | ---: | ---: |
| Interview | 4,670,844 | 1 | 166.47 |
| AMI ES2002a | 20,362,240 | 13 | 687.68 |

The full AMI recording includes more than two simultaneous voices. For
example, A, B and D overlap from 140.10 to 140.46 seconds. The separator
still estimates two tracks there. A request specifying three sources is
rejected. For a four-person timeline, use [diarization](../010-speaker-diarization/verification.md).

### Track continuity

For the interview, use the [diarization timeline](../010-speaker-diarization/diarization.json)
to select turns lasting at least one second with no overlap from another
label. For each turn, compare summed squared PCM values on the two tracks.
Count a track as dominant when its energy is at least 3 dB above the other.
This is a diagnostic based on estimated speaker labels.

| Label | Track 1 louder | Track 2 louder | Within 3 dB |
| --- | ---: | ---: | ---: |
| S1 | 3 | 23 | 0 |
| S2 | 3 | 3 | 2 |

Track dominance changed for both voices. A join can be acoustically smooth
even if a speaker changes tracks. The ambiguous join count measures uncertainty
in the overlap between adjacent windows. It cannot establish speaker identity
across a recording.

## Regression checks

The Release solution build, unit tests, `--speakers` and `--separation` passed.
The alignment test exercised a swap, a polarity reversal and a silent join.
The separator reused its session for multiple inputs. The 60.63-second AMI
selection retained 970,080 frames per track. A silence test produced two
zero-filled tracks of 16,001 frames. Invalid audio, missing and corrupt
models, reversed ranges, unsupported source counts and existing destinations
were rejected. Cancellation and failed recognition left no published pair
or temporary directory. Repeated disposal released all sessions.

The [installer](../../scripts/download-speakers.ps1) accepted a verified
local copy and rejected a truncated file. The [package check](../../scripts/package.ps1)
verified native hashes and excluded models and speech fixtures from the SDK
NuGet package. The speaker models are separate assets. macOS remains untested.
