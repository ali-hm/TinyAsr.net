# Tasks: Cross-platform builds and NuGet distribution

**Input** [Spec](spec.md), [plan](plan.md), [research](research.md),
[data model](data-model.md), [contract](contracts/behavior.md) and [quickstart](quickstart.md).

## Phase 1: Setup

- [x] T001 Verify the target toolchains against Docs/UPSTREAM_API_AUDIT.md.

## Phase 2: Foundations

- [x] T002 Share pinned source checks in scripts/ and generalize tests/native/smoke.py.

## Phase 3: User story 1 — Install the SDK (P1)

**Independent test** Run an offline Persian transcription using a separate consumer.

- [x] T003 [US1] Build the verified libraries in runtimes/ and update src/TinyAsr.NET/Native/NativeLibraryResolver.cs.
- [x] T004 [US1] Verify embedded Windows DLL integrity and concurrent loading in tests/packaging/.
- [x] T005 [US1] Inspect RID assets and licenses in scripts/package.ps1.

## Phase 4: User story 2 — Publish a consumer (P2)

**Independent test** Verify each advertised RID on its own architecture.

- [x] T006 [US2] Test framework-dependent, self-contained and single-file deployment with tests/packaging/.

## Phase 5: User story 3 — Reproduce the build (P3)

**Independent test** Compare the installed library digest before and after each failure.

- [x] T007 [US3] Check upstream revisions and stage approved changes in scripts/build-native.ps1 and scripts/build-native.sh.
- [x] T008 [US3] Test rejection and rollback with tests/native/smoke.py.

## Phase 6: Review

- [x] T009 Document verified and outstanding combinations in specs/007-cross-platform-packaging/verification.md and Docs/DEPLOYMENT.md.
- [x] T010 Review packaging and update Docs/CHANGELOG.md and Docs/memory/.

## Dependencies

Complete setup and prerequisites before the stories. Run each story's independent
test before final acceptance. The last phase collects the evidence and reviews the commit.

**Evidence** [Verification](verification.md).
