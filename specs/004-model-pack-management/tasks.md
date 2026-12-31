# Tasks: Offline model pack management

**Input** [Spec](spec.md), [plan](plan.md), [research](research.md),
[data model](data-model.md), [contract](contracts/behavior.md) and [quickstart](quickstart.md).

## Phase 1: Setup

- [x] T001 Verify the approved inventory in models/manifest.json and native language list.
- [x] T002 Set up tools/TinyAsr.Models and include it in TinyAsr.NET.sln.

## Phase 2: Foundations

- [x] T003 Implement manifest mapping and validation in src/TinyAsr.NET/ModelCatalog.cs.

## Phase 3: User story 1 — Discovery (P1)

**Independent test** Inspect a named file and the five existing packs offline.

- [x] T004 [US1] List and validate local files in src/TinyAsr.NET/TinyAsrModelInfo.cs and ModelCatalog.cs.
- [x] T005 [US1] Check the five packs and invalid inputs in tests/TinyAsr.IntegrationTests/ModelTests.cs.

## Phase 4: User story 2 — Switching (P2)

**Independent test** Switch from Persian to English during a Persian request and verify both languages.

- [x] T006 [US2] Implement lease-based switch and unload in src/TinyAsr.NET/ModelManager.cs.
- [x] T007 [US2] Test replacement, failure, unloading and active requests in tests/TinyAsr.IntegrationTests/ModelTests.cs.

## Phase 5: User story 3 — Explicit setup and updates (P3)

**Independent test** Check for changes and exercise a temporary installation with a failed update.

- [x] T008 [US3] Verify archives, stage pairs and publish an active selection in src/TinyAsr.NET/ModelInstaller.cs.
- [x] T009 [US3] Provide list, check and install in tools/TinyAsr.Models/Program.cs and scripts/download-model.ps1 and scripts/download-model.sh.
- [x] T010 [US3] Verify installation and recovery in tests/TinyAsr.IntegrationTests/ModelTests.cs.

## Phase 6: Review

- [x] T011 Document the evidence in specs/004-model-pack-management/verification.md and update Docs/CHANGELOG.md and Docs/memory/.
- [x] T012 Verify all acceptance criteria and review the intended Git changes.

## Dependencies

Complete setup and prerequisites before the stories. Run each story's independent
test before final acceptance. The last phase collects the evidence and reviews the commit.

**Evidence** [Verification](verification.md).
