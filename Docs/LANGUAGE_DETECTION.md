# Offline language detection

TinyLID selects a language for recorded audio by default. The native TinyASR library exports the detector.
The [model manifest](../models/manifest.json) pins its model and Silero VAD.
In the checkout, both are in `models/lid`. Install the detector separately
for a clean deployment. Detection needs the detector pair. Recognition also
needs the appropriate language pack. See [model setup](MODEL_MANAGEMENT.md).

## CLI

Run from the repository root after building Release.

```powershell
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- models install-lid --root obj/cli-setup --json
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- detect --input tests/fixtures/speech/fa/neyshekar_054756.wav --json
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- transcribe --language auto --input tests/fixtures/speech/fa/neyshekar_054756.wav
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- transcribe --language auto --segmented --input tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav --json
```

The first command prepares an independent root. To use it for recognition, add
`--root obj/cli-setup` and install the desired ASR packs in that root. The other
examples use the checked-in assets. Detection outputs a status, a language if
identified, confidence, analyzed speech duration and the compatible local path.
Automatic transcription returns ordered intervals. JSON includes original word
times and text. A request with no transcribed interval returns exit status 1.

## Window size

Use `--window-seconds` for fixed intervals of 1–60 whole seconds. Use
`--adaptive` to start at eight seconds, extend an uncertain decision by five
seconds and retry from the same start. The cap is 40 seconds by default.
Set `--max-window-seconds 60` for a one-minute cap. The last step is shortened
to reach the cap exactly. Silence, unavailable languages and confident
decisions finish immediately. A partial interval ends at the recording boundary.

```powershell
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- detect --input tests/fixtures/speech/en/ami-es2002a-full.wav --window-seconds 30 --json
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- transcribe --language auto --segmented --window-seconds 30 --input tests/fixtures/speech/en/ami-es2002a-full.wav --json
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- transcribe --language auto --adaptive --max-window-seconds 60 --input tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav
```

Window options enable interval output for `detect` and segmented mode for
`transcribe --language auto`. A detection-only interval has a null transcript.
Without window options, `detect` returns one decision. With `--segmented` alone,
transcription uses eight seconds. Combining a fixed duration other than eight
with adaptive mode is a usage error.

## C# usage

For a single-language file or PCM buffer use the engine directly.

```csharp
using TinyAsr.NET;

await using var engine = await TinyAsrEngine.CreateAsync();
var result = await engine.TranscribeFileAsync("speech.wav");
Console.WriteLine($"{result.Language} {result.Text}");
```

For downloads, use `TinyAsrEngine.CreateAsync(new() { DownloadMissingModels = true })`.
The engine caches recognizers by language. With no confident decision,
`TinyAsrException.Error` reports `LanguageUncertain`, `NoSpeech`,
`ModelNotFound` or `UnsupportedLanguage`. For per-interval evidence
use the detector directly.

```csharp
using TinyAsr.NET;

await using var detector = await TinyAsrLanguageDetector.CreateAsync("models");
var language = await detector.DetectFileAsync("tests/fixtures/speech/en/ami-es2002a.wav");
Console.WriteLine($"{language.Status} {language.Language} {language.Confidence:F3}");

var turns = await detector.TranscribeFileAsync(
    "tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav", segmented: true);
foreach (var turn in turns)
    Console.WriteLine($"{turn.Start} {turn.Decision.Status} {turn.Decision.Language} {turn.Transcript?.Text}");
```

```csharp
var meeting = "tests/fixtures/speech/en/ami-es2002a-full.wav";
var intervals = await detector.DetectIntervalsAsync(meeting, new TinyAsrWindowOptions(30));
var adaptive = new TinyAsrWindowOptions(Adaptive: true, MaxWindowSeconds: 60);
var results = await detector.TranscribeFileAsync(meeting, adaptive);
```

For prepared samples use `DetectAsync(samples, sampleRate, cancellationToken)`.
The detector uses the same range and conversion checks as the ASR engine.
Two requests may run concurrently. Dispose the detector to cancel outstanding
work and release its cached engines. It reuses verified pack paths and engines
for its lifetime. Recreate it after replacing an installed pack.

## Decisions and limits

- **Identified** The winning language meets the threshold and a verified local
  pack is available. The score is a model probability, with no calibration
  guarantee. The default 0.60 was chosen from the [evaluation](../specs/009-tinylid-language-detection/verification.md).
- **Unavailable** The language meets the threshold but no matching verified
  pack is installed. Install a supported pack explicitly.
- **Uncertain** Confidence is below the threshold or the model selected
  `other`. No transcript is produced. Select a language manually when known.
- **NoSpeech** The VAD found no usable speech. Missing or invalid detector files
  raise a setup error. Use `models install-lid` to install the pair.

Single-language detection collects at most 30 seconds of VAD-selected speech
and uses the decision for the entire recording. Segmented mode classifies
successive windows and applies the selected recognizer to the original audio.
VAD resets at each boundary and runs again over the extended interval on
each retry. For more than 30 seconds of filtered speech the SDK uses two
balanced predictions and averages the probabilities by speech length. Results retain the original
clock across silence. A window may include multiple languages and speakers.
Short turns, overlapping speech or a language change inside a window may
produce an incorrect or uncertain decision. Speaker identity is outside scope.

On the [English meeting](../specs/009-tinylid-language-detection/window-comparison.md),
30-second windows improved English coverage. On the bilingual interview they
missed every English turn. A 60-second adaptive run left the opening minute
uncertain. Use shorter windows when preserving brief language changes matters.
The meeting speaker labels are supplied by the corpus. The SDK performs
neither speaker diarization nor separation of overlapping voices.

The Persian digit recording yielded an uncertain score of 0.333. The explicit
`--language fa` path recognized the ten digits. Explicit recognition needs
only the normal ASR model and VAD.
