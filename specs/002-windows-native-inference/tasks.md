# Tasks: Windows native Persian inference

**Input** [Specification](spec.md), [plan](plan.md), [research](research.md),
[data model](data-model.md) and [smoke contract](contracts/native-smoke.md).

## Phase 1: Setup

- [x] T001 Verify the audited source revision and local model hashes in Docs/UPSTREAM_API_AUDIT.md and models/README.md.
- [x] T002 [P] Prepare a labeled real Persian WAV and record attribution in tests/native/fixtures/.
- [x] T003 [P] Set up developer output exclusions in .gitignore while preserving the explicit Git visibility of the DLL and models.

## Phase 2: Foundational checks

- [x] T004 Implement the Windows compiler, SDK, update and Rust execution checks in scripts/build-native.ps1.
- [x] T005 Build the verified TinyASR source as a shared library and install runtimes/win-x64/native/tinyasr.dll with its license.

## Phase 3: User story 1 — Run Persian inference (P1)

**Independent test** Run the local fixture through the project DLL and compare the
result with the source labels, then exercise a missing and invalid model.

- [x] T006 [US1] Implement the offline native smoke test and deterministic cleanup in tests/native/smoke.py.
- [x] T007 [US1] Verify speech, missing and corrupt model diagnostics, and rejected audio in specs/002-windows-native-inference/verification.md.

## Phase 4: User story 2 — Verify the native boundary (P2)

**Independent test** Compare the release exports and dependencies against the audit.

- [x] T008 [US2] Check the native exports and runtime dependencies in scripts/build-native.ps1.
- [x] T009 [US2] Record the ABI version, source, DLL digest and dependency evidence in specs/002-windows-native-inference/verification.md.

## Phase 5: User story 3 — Repeat the smoke test (P3)

**Independent test** Rebuild in clean temporary storage and repeat the documented
command from two separate processes without model downloads.

- [x] T010 [US3] Reproduce the build and capture the prerequisite report in specs/002-windows-native-inference/verification.md.
- [x] T011 [US3] Run the fixture twice and verify both transcripts and cleanup in specs/002-windows-native-inference/verification.md.

## Phase 6: Review

- [x] T012 Update specs/002-windows-native-inference/quickstart.md, Docs/CHANGELOG.md and Docs/memory/project.md with verified usage and limitations.
- [x] T013 Check every acceptance criterion in specs/002-windows-native-inference/spec.md and review the intended Git changes.

## Dependencies and execution order

T001–T003 prepare the inputs. T004 precedes T005. The inference and boundary checks
depend on the verified DLL. Repeatability checks follow both stories. Complete
the review before the per-spec commit. Fixture preparation and developer output
exclusions can be done independently.

**Evidence** [Verification record](verification.md) and [reproduction commands](quickstart.md).
