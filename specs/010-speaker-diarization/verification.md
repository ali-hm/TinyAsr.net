# Verification

The .NET 10 Release build, unit suite and speaker tests passed on Windows
11 x64. The CPU runtime was ONNX Runtime 1.32.0 with four threads. Models
and hashes are in the [asset manifest](../../models/speakers/manifest.json).
The [model audit](../../Docs/SPEAKER_MODEL_AUDIT.md) covers the verified graphs.
The [timeline and transcript report](diarization.json) contains the measured
four-speaker meeting and two-speaker interview results.

## AMI ES2002a

The [full meeting](../../tests/fixtures/speech/en/ami-es2002a-full.wav) lasts
1,272.64 seconds. The [manual word annotations](../../tests/fixtures/speech/en/ami-es2002a-full.tsv)
contain 2,600 entries with positive durations. Overlapping words from one
speaker count once. Simultaneous speakers count separately. Total reference
speaker time is 890.47 seconds. A single optimal speaker mapping maximizes
matched time across the recording. The evaluation includes overlap and uses
zero collar. The resulting word-derived error rate is the sum of missed,
false-alarm and confused speaker seconds divided by total reference seconds.

| Speaker count | Scope | Missed s | False alarm s | Confusion s | Error |
| --- | --- | ---: | ---: | ---: | ---: |
| Supplied 4 | Full | 52.58 | 126.07 | 22.63 | 22.60% |
| Supplied 4 | Annotated span | 52.58 | 43.33 | 22.63 | 13.31% |
| Automatic 4 | Full | 52.96 | 125.60 | 12.98 | 21.51% |
| Automatic 4 | Annotated span | 52.96 | 43.08 | 12.98 | 12.24% |

The annotated span runs from 50.42 to 1,109.45 seconds. The full-file score
treats the unannotated lead-in and tail as silence. Pauses between words can
also count as false alarms. These are fixture-specific scores. Both runs
mapped A to S3, B to S1, C to S4 and D to S2. With the count supplied, the
SDK returned 275 intervals and 63.82 seconds of overlap. Automatic counting
returned 270 intervals and 63.42 seconds of overlap. The automatic CLI run
took 116.2 seconds on the i7-4790. This is a single timing observation.

## Interview

The [Persian–English interview](../../tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav)
lasts 291.92775 seconds. The automatic count found two recurring voices. The
two-speaker recognition run returned 44 intervals. S1 had 30 and S2 had 14.
The SDK recognized Persian answers and English questions, preserving their
original clock. No independent speaker-aligned reference is available for
this interview, so no reference-based error rate is claimed.

TinyLID selected Persian for 26 intervals and English for four. It reported
10 uncertain intervals and two with no speech. It incorrectly selected Spanish
at 11.06 seconds and Azerbaijani at 12.12 seconds. The latter lacked a pack.
The short Spanish interval returned empty text. The opening introduction was
uncertain. Before joining brief pauses the same interview yielded 70 intervals,
including 20 uncertain language decisions. All returned word times passed
source range checks.

## Runtime checks

The integration suite verified real Persian text, model reuse, silence,
invalid WAV data, missing and corrupt models, cancellation and repeated
disposal. The audio reader regression checked the full sample count across
nonaligned blocks. The two speaker sessions were released after shutdown.
Explicit acquisition into an empty directory verified both model hashes.
The Linux x64 CLI under Ubuntu WSL2 returned four labels on the short AMI
excerpt and recognized Persian text. The full recordings were evaluated on
Windows. macOS remains unverified.

See the [guide](../../Docs/SPEAKERS.md) and [quickstart](quickstart.md) for
reproduction. Omit the speaker count for automatic clustering.
