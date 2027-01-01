# Tasks: Meeting transcript

**Input** [Spec](spec.md), [plan](plan.md), [research](research.md), [data model](data-model.md), [contract](contracts/behavior.md) and [quickstart](quickstart.md).

## Phase 1: Setup
- [x] T001 Confirm speaker maps and assets in specs/012-meeting-transcript/research.md.

## Phase 2: Foundations
- [x] T002 Share the existing speaker profiles and separator in src/TinyAsr.Speakers/.

## Phase 3: User story 1 — Read a meeting
- [x] T003 [US1] Test timeline and names in tests/TinyAsr.IntegrationTests/MeetingTests.cs.
- [x] T004 [US1] Add required speaker label and display name, optional count from 1 to 16, 30-second limit and timed words in src/TinyAsr.Speakers/MeetingTurn.cs.
- [x] T005 [US1] Publish text and JSON in src/TinyAsr.Cli/SpeakerCommands.cs.

## Phase 4: User story 2 — Review simultaneous voices
- [x] T006 [US2] Match local estimates and mark mixed overlaps in src/TinyAsr.Speakers/MeetingOverlap.cs.
- [x] T007 [US2] Test overlap and original timestamps in tests/TinyAsr.IntegrationTests/MeetingTests.cs.

## Phase 5: User story 3 — Follow language changes
- [x] T008 [US3] Retain TinyLID evidence and nullable text in src/TinyAsr.Speakers/SpeakerDiarizer.cs.
- [x] T009 [US3] Run both full recordings and verify cancellation in tests/TinyAsr.IntegrationTests/MeetingTests.cs.

## Phase 6: Review
- [x] T010 Record outcomes in specs/012-meeting-transcript/verification.md and update Docs/ and README.md.

## Dependencies
Use shared profiles before matching overlaps. Complete the real tests before recording acceptance.

**Evidence** [Verification](verification.md).
