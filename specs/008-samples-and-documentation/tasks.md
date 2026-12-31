# Tasks: Standalone CLI, SDK samples and deployment guides

**Input** [Spec](spec.md), [plan](plan.md), [research](research.md),
[data model](data-model.md), [contract](contracts/behavior.md) and [quickstart](quickstart.md).

## Phase 1: Setup

- [x] T001 Verify the existing public API and fixtures in src/TinyAsr.NET/ and tests/fixtures/.

## Phase 2: Foundations

- [x] T002 Add independent projects and shared command handling to TinyAsr.NET.sln and src/TinyAsr.Cli/.

## Phase 3: User story 1 — Persian transcription (P1)

**Independent test** Run both consumers independently with a real local pack.

- [x] T003 [US1] Implement offline file recognition in src/TinyAsr.Cli/ and samples/ConsoleDemo/.
- [x] T004 [US1] Verify errors and native text parity with tests/native/fixtures/persian-digits.wav.

## Phase 4: User story 2 — Automation (P2)

**Independent test** Verify the three commands in text and JSON, plus explicit acquisition.

- [x] T005 [US2] Implement models, explicit setup, benchmark and JSON in src/TinyAsr.Cli/.
- [x] T006 [US2] Exercise real installation and offline reuse with the CLI from src/TinyAsr.Cli/.

## Phase 5: User story 3 — Deployment (P3)

**Independent test** Run streaming and reproduce the offline deployment commands.

- [x] T007 [US3] Replay live updates in samples/StreamingDemo/.
- [x] T008 [US3] Verify published consumers on both supported targets using src/TinyAsr.Cli/.
- [x] T009 [US3] Document tested commands, setup and recovery in README.md and Docs/.

## Phase 6: Review

- [x] T010 Document results and limitations in specs/008-samples-and-documentation/verification.md.
- [x] T011 Review changes and update Docs/CHANGELOG.md and Docs/memory/.

## Dependencies

Complete setup and prerequisites before the stories. Run each story's independent
test before final acceptance. The last phase collects the evidence and reviews the commit.

**Evidence** [Verification](verification.md).
