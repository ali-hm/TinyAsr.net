# TinyAsr.net changelog

This file records changes that affect users or operators. Group entries by calendar month under `## [YYYY-MM]`, newest first. Use `Added`, `Changed`, `Fixed`, `Security`, `Deprecated` or `Removed` as third-level headings.

## [2027-01]

### Changed

- Automatic language selection now covers recorded files and PCM buffers.
  The CLI accepts a positional WAV path. Speaker diarization and separation
  transcribe by default. Use `--no-transcript` for labels or audio alone.
- Added `auto meeting.wav` and `SpeakerDiarizer.TranscribeMeetingFileAsync`
  for timed speaker transcripts. Recording-level language choices are marked.

- Released 0.3.0 with three model-free packages. Retired model packages and
  aliases from the build. The SDK and CLI default to `./models` in the working
  directory. Explicit folders override it.
- Documented the Microsoft Visual C++ v14 x64 runtime requirement and installer.

- Released [0.2.0](../specs/014-model-pack-names/verification.md) with full
  model names `EnRuUk`, `FrDe` and `EnEsItPt`. The previous `En`, `De` and
  `It` IDs now install these packages as dependencies.
- `ModelCatalog.ResolvePath` now verifies model and VAD pairs and falls back
  to a working English pack when the preferred pack is unavailable. Missing
  and invalid installations report distinct errors.
- Centralized the NuGet and managed DLL version in Directory.Build.props.
  Release records track the native source revision, hashes and model revision.

### Added

- Published [CLI archives](https://github.com/ali-hm/TinyAsr.net/releases/tag/v0.2.0) for Windows and Linux x64. First use fetches missing models into a per-user cache. Use `--offline` to prevent downloads, `--root` to select a directory and `--version` to display the build version.

- Added external model folders for recognition, TinyLID and speaker tools.
  Optional downloads use pinned upstream assets and a verified GitHub fallback.
- Added the model-free `AliHm.TinyAsr.Lid` package and strong names for the
  managed SDK, speaker library and CLI.

- Added [NuGet packages](DEPLOYMENT.md) for the SDK, speaker companion,
  five language packs and TinyLID. Each model package supplies its own VAD.

- Added [meeting transcripts](MEETINGS.md) with caller-supplied speaker names,
  overlap handling, TinyLID evidence and time-stamped TinyASR words.

- Added [offline two-source separation](SEPARATION.md) with synchronized WAV
  tracks, interval selection and optional TinyASR transcription per track.

- Added optional [offline speaker diarization](SPEAKERS.md) with anonymous
  labels, overlapping intervals and optional TinyASR transcription per turn.

- Added [fixed and adaptive TinyLID windows](LANGUAGE_DETECTION.md) for SDK and CLI
  detection and segmented transcription. The default remains eight seconds.

- Added [TinyLID language detection](LANGUAGE_DETECTION.md) and opt-in
  automatic and segmented recognition with explicit uncertainty reporting.

- Added the standalone CLI, console commands and streaming replay sample.
  The [quickstart](../README.md) includes Persian setup and meeting transcription.

- Added [NuGet packaging and deployment checks](../Docs/DEPLOYMENT.md) for
  Windows x64 and Linux x64, optional Windows DLL embedding and verified
  native rebuilds with a read-only upstream revision check.

- Added a full four-speaker AMI meeting, a three-minute meeting excerpt and
  a Persian–English interview with source credits in the speech fixtures.
- Added [accuracy and CPU measurements](../specs/006-integration-cpu-benchmarks/verification.md)
  for real speech, including an hour of Persian audio and two concurrent requests.

- Added native live sessions with provisional updates, timed words and
  final transcript replay. See the [streaming guide](../specs/005-streaming-voice-activity/quickstart.md).

- Added [speech fixtures](../tests/fixtures/speech/README.md) for Persian,
  English, German, Arabic and Italian, including two annotated English meetings.

## [2026-12]

### Changed

- Licensed TinyAsr.NET project code under Apache 2.0. See [LICENSE](../LICENSE)
  and [NOTICE](../NOTICE) for terms and third-party attribution.

### Added

- Added offline model discovery, safe switching and explicit acquisition.
  The model tool checks for upstream changes and verifies each installed pair.

- Added a .NET 10 SDK for offline PCM WAV and in-memory transcription. Reuse
  one model across requests and configure per-engine concurrency. See the
  [managed quickstart](../specs/003-managed-file-transcription/quickstart.md).
- Added verified Persian, English, German, Arabic and Italian model packs with
  their VAD companions. See the [model inventory](../models/README.md).
- Added the Windows x64 TinyASR DLL and an offline Persian WAV smoke test.
  The [verification record](../specs/002-windows-native-inference/verification.md)
  documents the build, inputs and results.
- Documented local Persian model setup with verified download hashes for the
  TinyASR recognizer and Silero VAD companion. See [model setup](../models/README.md).
