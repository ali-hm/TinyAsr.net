# Tasks: Reusable C# transcription engine

**Input** [Spec](spec.md), [plan](plan.md), [research](research.md),
[data model](data-model.md), [contract](contracts/behavior.md) and [quickstart](quickstart.md).

## Phase 1: Setup

- [x] T001 Create TinyAsr.NET.sln, global.json and Directory.Build.props for .NET 10.
- [x] T002 Set up SDK, sample and offline tests in src/TinyAsr.NET, samples/ConsoleDemo and tests/.

## Phase 2: Foundations

- [x] T003 Implement validated options and error categories in src/TinyAsr.NET/TinyAsrOptions.cs and TinyAsrException.cs.
- [x] T004 Bind audited native functions, resolution and owning handles in src/TinyAsr.NET/Native/.

## Phase 3: User story 1 — Persian WAV files (P1)

**Independent test** Compare two transcripts with the fixture reference and verify mono and stereo duration.

- [x] T005 [US1] Validate and decode PCM chunks in src/TinyAsr.NET/AudioFileReader.cs.
- [x] T006 [US1] Convert rates and channels in src/TinyAsr.NET/AudioConverter.cs.
- [x] T007 [US1] Implement native recognition and result assembly in src/TinyAsr.NET/TinyAsrEngine.cs and TinyAsrResult.cs.
- [x] T008 [US1] Run the sample in samples/ConsoleDemo/Program.cs against two files and record the load count.

## Phase 4: User story 2 — Samples (P2)

**Independent test** Submit the fixture samples and compare words, timing and duration.

- [x] T009 [US2] Implement validated memory input in src/TinyAsr.NET/TinyAsrEngine.cs.
- [x] T010 [US2] Exercise PCM and sample input equivalence in tests/TinyAsr.IntegrationTests/Program.cs.

## Phase 5: User story 3 — Lifetime (P3)

**Independent test** Cancel queued and active work, then release the engine while requests are outstanding.

- [x] T011 [US3] Bound active requests and coordinate shutdown in src/TinyAsr.NET/TinyAsrEngine.cs.
- [x] T012 [US3] Test malformed inputs and conversion boundaries in tests/TinyAsr.Tests/Program.cs.
- [x] T013 [US3] Test concurrent requests, cancellation, UI responsiveness and disposal in tests/TinyAsr.IntegrationTests/Program.cs.

## Phase 6: Review

- [x] T014 Run the one-hour scenario and record the buffer bound and verified output in specs/003-managed-file-transcription/verification.md.
- [x] T015 Update sample instructions, Docs/memory/ and Docs/CHANGELOG.md, verify acceptance and review the commit.

## Dependencies

Complete setup and prerequisites before the stories. Run each story's independent
test before final acceptance. The last phase collects the evidence and reviews the commit.

**Evidence** [Verification](verification.md).
