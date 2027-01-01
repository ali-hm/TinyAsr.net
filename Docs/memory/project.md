# TinyAsr.net project map

The Git repository started with commit `ce03a51` on 2026-12-31. Project-owned work
uses the [Apache License 2.0](../../LICENSE). [NOTICE](../../NOTICE) identifies
Ali Hamidi as copyright holder and records third-party attribution.

## Project goal

TinyAsr.NET provides a cross-platform C# SDK and a separate CLI for offline, CPU-only
speech recognition using official TinyASR models. Persian comes first. Developers can
reuse one loaded model for recordings of any supported length, with predictable audio
memory use and measurable transcription accuracy. The distributed CLI fetches missing
models on demand. The SDK and source builds use offline defaults.

## Current structure

- `AGENTS.md` defines the workflow for repository changes.
- `Docs/memory/` records project facts, conventions, decisions, examples and known issues.
- `Docs/CHANGELOG.md` tracks changes that affect users or operators.

## Development

The [constitution](../../.specify/memory/constitution.md) governs the
[feature specs](../../specs/). The [upstream audit](../UPSTREAM_API_AUDIT.md)
records the native API and the [Persian model setup](../../models/README.md).
The initial target is .NET 10 on Windows 11 x64. The
[native smoke test](../../specs/002-windows-native-inference/verification.md)
verified the project DLL with recorded Persian digits. The
[managed engine](../../specs/003-managed-file-transcription/quickstart.md)
loads the recognizer and VAD once and gives each request its own file context.
The [model inventory](../../models/README.md) lists the five checked-in packs.
The [model tool](../../specs/004-model-pack-management/quickstart.md) checks
upstream changes and installs verified pairs. ModelManager switches engines
while accepted requests finish on their original model.
The [streaming API](../../specs/005-streaming-voice-activity/quickstart.md)
provides independent sessions and ordered updates with required Silero VAD.
The [speech fixtures](../../tests/fixtures/speech/README.md) include all five
languages, two English meetings and a Persian–English interview. [Spec 009](../../specs/009-tinylid-language-detection/spec.md)
implements optional TinyLID detection and mixed-language transcription.

Build with `dotnet build TinyAsr.NET.sln -c Release`. Run the test executables
from the repository root with `dotnet run --project tests/TinyAsr.Tests -c Release --no-build`
and `dotnet run --project tests/TinyAsr.IntegrationTests -c Release --no-build`.

Run `pwsh -NoProfile -File scripts/build-native.ps1` to rebuild the DLL.
Run `python tests/native/smoke.py` with the local models to repeat the offline check.

Use `git status --short` to inspect local changes and `git ls-files` to list tracked files. For documentation changes, verify the referenced paths and review the changed files.


[Spec 006](../../specs/006-integration-cpu-benchmarks/verification.md) records
the accuracy baseline, one-hour test and native versus SDK benchmarks.
Use `--meetings`, `--quality`, `--stream` or `--long` with the integration runner.


The [deployment guide](../DEPLOYMENT.md) covers NuGet runtime assets for Windows
and Linux x64, Windows embedding and native update checks. Use
`pwsh -NoProfile -File scripts/package.ps1` to produce the verified local package.


The [README](../../README.md) covers the standalone CLI, offline recognition,
explicit model installation, the console demo and live transcript replay.


[Language detection](../LANGUAGE_DETECTION.md) uses the verified TinyLID pair
under models/lid. Run the integration tests with `--lid` for real language
classification, mixed turns, availability and disposal checks.


Use `--lid-windows` with the integration runner to check 30-second meeting
detection, adaptive growth, both limits and cancellation. The [window comparison](../../specs/009-tinylid-language-detection/window-comparison.md)
records the measured coverage and tradeoffs.


The [speaker guide](../SPEAKERS.md) documents the optional TinyAsr.Speakers
assembly. Install pinned models with `pwsh -NoProfile -File scripts/download-speakers.ps1`
and run `--speakers` in the integration test executable. The [model audit](../SPEAKER_MODEL_AUDIT.md)
records the tensor contracts and the [evaluation](../../specs/010-speaker-diarization/verification.md)
records the full AMI meeting and interview results.

For [two-source separation](../SEPARATION.md), install the optional model with
`pwsh -NoProfile -File scripts/download-speakers.ps1 -Separation` and run
`--separation` in the integration test executable. The [evaluation](../../specs/011-speaker-separation/verification.md)
records the three controlled mixtures and the real excerpts. The model outputs
require shared level correction before writing PCM16.

The [meeting guide](../MEETINGS.md) covers the combined workflow. The
`--meeting-transcript` integration suite checks both full recordings with
names, turn and word clocks, overlap attribution and language evidence.

The [deployment guide](../DEPLOYMENT.md) lists AliHm.TinyAsr and the optional
packages. The local feed is obj/packages. Build it with scripts/package.ps1
and verify the consumer with scripts/test-package.ps1. The publishing script
uses a NuGet.org API key outside the checkout.

The shared release version is `TinyAsrReleaseVersion` in Directory.Build.props.
The [deployment guide](../DEPLOYMENT.md) explains the version bump, release
record and migration from the old package IDs. The [0.2.0 evidence](../../specs/014-model-pack-names/verification.md)
covers the English fallback and dependency-only compatibility packages.


The SDK, TinyLID and speaker APIs search ordered external model directories.
Use explicit download settings to populate the first directory. The repository
mirrors the pinned assets for fallback. The SDK and companion packages ship
without model weights. Release signing uses the private key under .signing.

The [0.2.0 CLI release](../../specs/015-cli-release/quickstart.md) uses a per-user
cache. The [0.3.0 build](../../specs/016-external-model-distribution/spec.md) defaults
to ./models in the working directory for the SDK and CLI. Use `--offline` to require existing assets.
Build Windows x64 and Linux x64 archives with scripts/build-cli-release.ps1.

The [automatic transcription workflow](../../specs/017-automatic-transcription/spec.md)
uses TinyLID for recorded audio. Run `auto meeting.wav` for speaker labels,
word times and text. The [speaker guide](../SPEAKERS.md) maps commands to
SDK methods and model paths.
