# Tasks: Offline speaker diarization

**Input** [Spec](spec.md), [plan](plan.md), [research](research.md),
[data model](data-model.md), [contract](contracts/behavior.md) and [quickstart](quickstart.md).

## Phase 1: Setup

- [x] T001 Verify model sources and CPU inference contracts in models/speakers/ and Docs/.

## Phase 2: Foundations

- [x] T002 Add the optional CPU component and reference it in TinyAsr.NET.sln.
- [x] T003 Implement windowed audio and verified tensor inference in src/TinyAsr.Speakers/.

## Phase 3: User story 1 — Identify speakers (P1)

**Independent test** Evaluate the full AMI meeting against the source annotations.

- [x] T004 [US1] Decode speaker activity and link local speakers in src/TinyAsr.Speakers/.
- [x] T005 [US1] Measure speaker confusion, missed speech and false alarms in tests/TinyAsr.IntegrationTests/.

## Phase 4: User story 2 — Read speaker turns (P2)

**Independent test** Check times, uncertainty and language selection on the interview.

- [x] T006 [US2] Add optional language and text to turns in src/TinyAsr.Speakers/.
- [x] T007 [US2] Expose diarization in src/TinyAsr.Cli/ and test the interview.

## Phase 5: User story 3 — Operate offline (P3)

**Independent test** Repeat local requests and reject invalid assets.

- [x] T008 [US3] Test model integrity, silence, cancellation and reuse in tests/TinyAsr.IntegrationTests/.
- [x] T009 [US3] Verify explicit acquisition in scripts/ and local model assets.

## Phase 6: Review

- [x] T010 Document measured results in specs/010-speaker-diarization/verification.md and Docs/.
- [x] T011 Review changes and update Docs/CHANGELOG.md and Docs/memory/.

## Dependencies

Complete setup and prerequisites before the stories. Run each story's independent
test before final acceptance. The last phase collects the evidence and reviews the commit.

**Evidence** [Verification](verification.md).
