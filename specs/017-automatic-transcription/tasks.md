# Tasks: Automatic transcription

**Input** [Spec](spec.md), [plan](plan.md), [research](research.md), [data model](data-model.md), [contract](contracts/behavior.md) and [quickstart](quickstart.md).

## Phase 1: Setup
- [x] T001 Confirm routing and ownership in specs/017-automatic-transcription/research.md.

## Phase 2: Foundations
- [x] T002 Configure automatic engine selection in src/TinyAsr.NET/TinyAsrOptions.cs.

## Phase 3: User story 1 — Transcription
- [x] T003 [US1] Reuse detector routing for files and buffers in src/TinyAsr.NET/TinyAsrEngine.cs and TinyAsrLanguageDetector.cs.
- [x] T004 [US1] Implement automatic CLI selection in src/TinyAsr.Cli/Commands.cs.
- [x] T005 [US1] Test real recordings and lifecycle in tests/TinyAsr.IntegrationTests/LanguageTests.cs.

## Phase 4: User story 2 — Speakers
- [x] T006 [US2] Add a one-call meeting workflow and defaults in src/TinyAsr.Speakers.
- [x] T007 [US2] Support a single-input meeting command and output controls in src/TinyAsr.Cli/SpeakerCommands.cs.
- [x] T008 [US2] Verify speaker transcripts, explicit controls and output collision behavior in tests/TinyAsr.IntegrationTests.
- [x] T009 [US2] Document speaker model paths and commands in Docs/SPEAKERS.md, README.md and package guides.

## Phase 5: Review
- [x] T010 Record verification and update Docs/CHANGELOG.md and specs/017-automatic-transcription/verification.md.

- [x] T011 Publish the three verified packages and CLI archives. Record release hashes and listing status in specs/017-automatic-transcription/verification.md.

## Dependencies
Verify the automatic engine before speaker operations. Check real recordings and local package consumers before committing.

**Evidence** [Verification](verification.md).
