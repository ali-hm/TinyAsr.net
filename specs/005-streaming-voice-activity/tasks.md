# Tasks: Streaming and voice activity

**Input** [Spec](spec.md), [plan](plan.md), [research](research.md),
[data model](data-model.md), [contract](contracts/behavior.md) and [quickstart](quickstart.md).

## Phase 1: Setup

- [x] T001 Verify the audit and speech references in Docs/UPSTREAM_API_AUDIT.md and tests/fixtures/speech/fa/.

## Phase 2: Foundations

- [x] T002 Bind native session calls in src/TinyAsr.NET/Native/NativeMethods.cs and SafeHandles.cs.
- [x] T003 Share word parsing between modes in src/TinyAsr.NET/TinyAsrResult.cs.

## Phase 3: User story 1 — Live recognition (P1)

**Independent test** Verify final words and event replay on continuous human speech.

- [x] T004 [US1] Implement session ownership and admission in src/TinyAsr.NET/TinyAsrEngine.cs and TinyAsrStream.cs.
- [x] T005 [US1] Decode native events and reconcile display text in src/TinyAsr.NET/TinyAsrUpdate.cs.
- [x] T006 [US1] Run two chunk layouts and replay updates in tests/TinyAsr.IntegrationTests/StreamingTests.cs.

## Phase 4: User story 2 — Voice activity (P2)

**Independent test** Compare a real utterance and silence.

- [x] T007 [US2] Test speech, silence and missing VAD in tests/TinyAsr.IntegrationTests/StreamingTests.cs.

## Phase 5: User story 3 — Limitations and lifetime (P3)

**Independent test** Check session disposal and invalid requests without interfering with other sessions.

- [x] T008 [US3] Test overlapping pushes, cancellation, terminal state and engine shutdown in tests/TinyAsr.IntegrationTests/StreamingTests.cs.
- [x] T009 [US3] Verify replacement and repeated word semantics in tests/TinyAsr.Tests/Program.cs.

## Phase 6: Review

- [x] T010 Document limitations, commands and evidence in specs/005-streaming-voice-activity/ and Docs/.
- [x] T011 Verify acceptance and review the intended Git changes.

## Dependencies

Complete setup and prerequisites before the stories. Run each story's independent
test before final acceptance. The last phase collects the evidence and reviews the commit.

**Evidence** [Verification](verification.md).
