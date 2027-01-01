# Tasks: TinyLID language detection and mixed-language transcription

**Input** [Spec](spec.md), [plan](plan.md), [research](research.md),
[data model](data-model.md), [contract](contracts/behavior.md) and [quickstart](quickstart.md).

## Phase 1: Setup

- [x] T001 Verify the C header, Rust implementation, model and license in Docs/UPSTREAM_API_AUDIT.md.

## Phase 2: Foundations

- [x] T002 Add verified acquisition in models/manifest.json and src/TinyAsr.NET/ModelInstaller.cs.
- [x] T003 Implement safe TinyLID bindings in src/TinyAsr.NET/Native/.

## Phase 3: User story 1 — Detect language (P1)

**Independent test** Compare confidence and known labels with the local recordings.

- [x] T004 [US1] Implement detection for WAV and memory in src/TinyAsr.NET/TinyAsrLanguageDetector.cs.
- [x] T005 [US1] Validate all five languages and explicit mode in tests/TinyAsr.IntegrationTests/.

## Phase 4: User story 2 — Mixed speech (P2)

**Independent test** Verify ordered output and record missed or uncertain intervals.

- [x] T006 [US2] Route bounded intervals with original offsets in src/TinyAsr.NET/.
- [x] T007 [US2] Test bilingual turns and the real interview in tests/fixtures/speech/.

## Phase 5: User story 3 — Failure handling (P3)

**Independent test** Verify offline reuse and safe cancellation.

- [x] T008 [US3] Test uncertainty, silence, missing assets and lifecycle in tests/TinyAsr.IntegrationTests/.
- [x] T009 [US3] Expose setup, detection and auto transcription in src/TinyAsr.Cli/.

## Phase 6: Review

- [x] T010 Document commands, limits, results and provenance in Docs/ and specs/009-tinylid-language-detection/verification.md.
- [x] T011 Review and update Docs/CHANGELOG.md and Docs/memory/.

## Phase 7: Configurable and adaptive windows

- [x] T012 Test option bounds and adaptive growth in tests/TinyAsr.Tests/Program.cs.
- [x] T013 Implement fixed and adaptive detection and routing in src/TinyAsr.NET/TinyAsrLanguageDetector.cs and Native/DetectorMethods.cs.
- [x] T014 Expose the settings and validate incompatible requests in src/TinyAsr.Cli/Commands.cs.
- [x] T015 Verify both caps and 30-second recognition with real recordings in tests/TinyAsr.IntegrationTests/LanguageTests.cs.
- [x] T016 Recheck the CLI and document results in Docs/LANGUAGE_DETECTION.md and specs/009-tinylid-language-detection/verification.md.

## Dependencies

Complete setup and prerequisites before the stories. Run each story's independent
test before final acceptance. The last phase collects the evidence and reviews the commit.

**Evidence** [Verification](verification.md).
