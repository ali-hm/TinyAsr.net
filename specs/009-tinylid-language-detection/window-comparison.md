# TinyLID window comparison

**Recommendation** Use 30-second windows when the goal is to identify the language
of a mostly monolingual meeting. For a multilingual interview, retain the current
eight-second default. The longer windows lost every English turn in this interview.
For a meeting with a known language, explicit selection avoids skipped intervals.

## Results

Coverage is the percentage of reference time assigned the correct language. Missed
time includes uncertainty and no speech. Wrong time includes a different predicted
language, even if the recognizer for it was absent. These are language decisions,
independent of transcription quality.

| Window | Meeting English | Meeting missed | Meeting wrong | Interview English | Interview English missed | Interview English wrong | Interview Persian |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 4 s | 43.7% | 53.6% | 2.7% | 45.8% | 49.1% | 5.1% | 75.7% |
| 6 s | 46.7% | 52.6% | 0.7% | 30.5% | 64.4% | 5.1% | 82.9% |
| 8 s | 51.0% | 47.4% | 1.6% | 64.4% | 32.2% | 3.4% | 95.4% |
| 10 s | 65.2% | 32.8% | 2.1% | 33.9% | 42.4% | 23.7% | 96.8% |
| 12 s | 65.6% | 34.4% | 0.0% | 37.3% | 57.6% | 5.1% | 94.4% |
| 16 s | 75.1% | 24.9% | 0.0% | 0.0% | 72.9% | 27.1% | 95.4% |
| 20 s | 79.2% | 20.8% | 0.0% | 0.0% | 66.1% | 33.9% | 94.9% |
| 24 s | 87.8% | 12.2% | 0.0% | 0.0% | 42.4% | 57.6% | 93.0% |
| 30 s | 91.0% | 9.0% | 0.0% | 0.0% | 35.6% | 64.4% | 98.8% |

On the meeting, 8 seconds produced 61 English decisions, 83 uncertain, 14 no-speech
and two incorrect languages. At 30 seconds it produced 33 English and 10 uncertain.
On this recording, the current single-decision mode also returned English at 0.800
using the first 30 seconds of extracted speech.

The interview contains short English questions between longer Persian answers.
At 8 seconds the detector recovered five English windows, covering portions of
three questions. At 30 seconds, nine of ten windows were Persian and one was
uncertain. Two thirds of the sampled English time was labeled Persian.

## Boundary and context checks

Starting with a half-length window and then using full windows changed the
interview's English coverage from 64.4% to 50.8% at 8 seconds, from 33.9% to
61.0% at 10 seconds, and from 37.3% to 20.3% at 12 seconds. The choice of
boundary matters. The 8-second result is the best of the tested unshifted
windows for English in this interview.

A simulated two-pass policy kept all eight-second decisions except uncertain
ones. For each 30-second interval, group short windows by their midpoint.
Fill uncertain windows only when the long interval has a confident label
and at least one short window agrees, with no conflicting confident labels.
Meeting coverage reached 86.5% and retained both original wrong labels.
Interview English coverage stayed at 64.4%, but wrong English time rose from
3.4% to 6.8%. This policy is experimental. The SDK default remains eight seconds.

## Measurement

Used the [verified model and VAD](../../models/manifest.json) and original Windows
x64 DLL from the [deployment tests](../007-cross-platform-packaging/verification.md).
All runs used mono 16 kHz PCM and adjacent windows starting at zero, including
the final partial window. Each window independently ran `tinylid_speech` and
unrestricted `tinylid_predict` in fast mode. The threshold was 0.60. Zero speech
was classified as no speech. A top score below 0.60 or a win for `other` was
uncertain. All 160 baseline labels and scores matched the SDK within 0.00001.
The [original results](verification.md) describe the application behavior.

- [AMI ES2002a](../../tests/fixtures/speech/en/ami-es2002a-full.wav) runs for
  1,272.64 seconds. The [manual annotations](../../tests/fixtures/speech/en/ami-es2002a-full.tsv)
  provide 2,600 positive-duration entries. Their union spans 807.27 seconds.
  Overlapping speakers count once. Unannotated time is excluded.
- The [Wikimedia interview](../../tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav)
  has no independent time-aligned language annotations. The estimates use
  conservative interior portions of turns identified from separate explicit
  Persian and English transcripts. English spans in seconds were 3–11, 17–34,
  137–154 and 214–231 (59 s). Persian spans were 0.4–2, 12–13, 36–134,
  156–211 and 233–286 (208.6 s). These are approximate comparisons on a
  single interview. They should not be treated as a general accuracy estimate.
