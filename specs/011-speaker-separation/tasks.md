# Tasks: Overlapping speaker separation

**Input** [Spec](spec.md), [plan](plan.md), [research](research.md),
[data model](data-model.md), [contract](contracts/behavior.md) and [quickstart](quickstart.md).

## Phase 1: Setup

- [x] T001 Verify model provenance and tensor dimensions in models/speakers/ and Docs/SPEAKER_MODEL_AUDIT.md.

## Phase 2: Foundations

- [x] T002 Extend explicit setup in scripts/download-speakers.ps1 and models/speakers/manifest.json.
- [x] T003 Implement bounded audio separation in src/TinyAsr.Speakers/.

## Phase 3: User story 1 — Separate voices (P1)

**Independent test** Measure SI-SDR improvement over the mixture.

- [x] T004 [US1] Align and crossfade tracks and preserve PCM length in src/TinyAsr.Speakers/.
- [x] T005 [US1] Validate two real voice sources with tests/TinyAsr.IntegrationTests/.

## Phase 4: User story 2 — Review overlap (P2)

**Independent test** Check source offsets, audio duration and optional text.

- [x] T006 [US2] Add interval and transcription support in src/TinyAsr.Speakers/ and src/TinyAsr.Cli/.
- [x] T007 [US2] Run both real recordings using tests/fixtures/speech/.

## Phase 5: User story 3 — Reliability (P3)

**Independent test** Check no partial output is published.

- [x] T008 [US3] Verify cancellation, unsupported counts, invalid assets and cleanup in tests/TinyAsr.IntegrationTests/.
- [x] T009 [US3] Test a long recording with the bounded reader in src/TinyAsr.Speakers/.

## Phase 6: Review

- [x] T010 Document limitations, results and model provenance in Docs/ and specs/011-speaker-separation/verification.md.
- [x] T011 Review and update Docs/CHANGELOG.md and Docs/memory/.

## Dependencies

Complete setup and prerequisites before the stories. Run each story's independent
test before final acceptance. The last phase collects the evidence and reviews the commit.

**Evidence** [Verification](verification.md).
