# Tasks: NuGet distribution

**Input** [Spec](spec.md), [plan](plan.md), [research](research.md), [data model](data-model.md), [contract](contracts/behavior.md) and [quickstart](quickstart.md).

## Phase 1: Setup
- [x] T001 Confirm package IDs and approved model assets in specs/013-nuget-distribution/research.md.

## Phase 2: Foundations
- [x] T002 Configure versioned package metadata in src/TinyAsr.NET/ and src/TinyAsr.Speakers/.

## Phase 3: User story 1 — Install SDK
- [x] T003 [US1] Verify two native runtime assets in scripts/package.ps1.
- [x] T004 [US1] Test the SDK in tests/packaging/.

## Phase 4: User story 2 — Choose languages
- [x] T005 [US2] Package the required model and VAD pair for each language in packaging/Models.csproj.
- [x] T006 [US2] Copy model assets to build and publish outputs in packaging/Models.targets.
- [x] T007 [US2] Run offline recognition from a local feed in scripts/test-package.ps1.

## Phase 5: User story 3 — Publish
- [x] T008 [US3] Prepare a verified release via scripts/publish-packages.ps1.
- [x] T009 [US3] Publish authorized packages and verify feed versions in specs/013-nuget-distribution/verification.md.

## Phase 6: Review
- [x] T010 Update Docs/DEPLOYMENT.md, Docs/CHANGELOG.md and Docs/memory/project.md.

## Dependencies
Prepare the verified SDK and models before consumer tests. Publish only tested artifacts.

**Evidence** [Verification](verification.md).
