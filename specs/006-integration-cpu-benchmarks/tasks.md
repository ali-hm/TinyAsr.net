# Tasks: Integration validation and CPU benchmarks

**Input** [Spec](spec.md), [plan](plan.md), [research](research.md),
[data model](data-model.md), [contract](contracts/behavior.md) and [quickstart](quickstart.md).

## Phase 1: Setup

- [x] T001 Verify the audio references and source notices in tests/fixtures/speech/.

## Phase 2: Foundations

- [x] T002 Implement edit-distance scoring and Persian normalization in tests/TinyAsr.IntegrationTests/Accuracy.cs.
- [x] T003 Add focused scoring tests in tests/TinyAsr.Tests/Program.cs.

## Phase 3: User story 1 — Real recognition (P1)

**Independent test** Check actual output and source identities against the reference corpus.

- [x] T004 [US1] Run all five languages and capture the quality report in specs/006-integration-cpu-benchmarks/quality.json.
- [x] T005 [US1] Verify test prerequisites and outstanding cases in tests/TinyAsr.IntegrationTests/Program.cs.

## Phase 4: User story 2 — Lifetime (P2)

**Independent test** Verify the same engine handles one hour, cancellation and another transcription.

- [x] T006 [US2] Capture long-file memory and cancellation results in tests/TinyAsr.IntegrationTests/Program.cs.
- [x] T007 [US2] Repeat the streaming and model management regressions in tests/TinyAsr.IntegrationTests/.

## Phase 5: User story 3 — Benchmarks (P3)

**Independent test** Compare each thread and concurrency combination with matching inputs.

- [x] T008 [US3] Measure comparable native and SDK runs in tests/TinyAsr.IntegrationTests/Benchmark.cs.
- [x] T009 [US3] Add isolated allocator instrumentation to tests/native/ and scripts/benchmark.ps1.
- [x] T010 [US3] Capture the measured matrix in specs/006-integration-cpu-benchmarks/benchmarks.json.

## Phase 6: Review

- [x] T011 Document limitations, thresholds and acceptance evidence in specs/006-integration-cpu-benchmarks/verification.md.
- [x] T012 Review the intended changes and update Docs/memory/ and Docs/CHANGELOG.md.

## Dependencies

Complete setup and prerequisites before the stories. Run each story's independent
test before final acceptance. The last phase collects the evidence and reviews the commit.

**Evidence** [Verification](verification.md).
