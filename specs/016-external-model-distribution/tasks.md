# Tasks: External model distribution

**Input** [Spec](spec.md), [plan](plan.md), [research](research.md), [data model](data-model.md), [contract](contracts/behavior.md) and [quickstart](quickstart.md).

## Phase 1: Setup
- [x] T001 Confirm payloads and references in specs/016-external-model-distribution/research.md.

## Phase 2: Foundations
- [x] T002 Set the next build version in Directory.Build.props and update the constitution.

## Phase 3: User story 1 — Install lightweight libraries
- [x] T003 [US1] Remove model packages and retain the TinyLID dependency project under packaging.
- [x] T004 [US1] Verify package contents and restrict release IDs in scripts/package.ps1 and scripts/publish-packages.ps1.

## Phase 4: User story 2 — Use external assets
- [x] T005 [US2] Exercise external recognition in tests/packaging and scripts/test-package.ps1.
- [x] T006 [US2] Test TinyLID, speaker analysis and separation in tests/packaging-all.
- [x] T007 [US2] Document cache and migration in README.md, packaging and Docs/DEPLOYMENT.md.
- [x] T008 [US2] Use ./models as the default in TinyAsrOptions, TinyLID, speaker factories and CLI commands. Verify the default and override with real assets.

## Phase 5: Review
- [x] T009 Record test results in specs/016-external-model-distribution/verification.md and update Docs/CHANGELOG.md.

## Dependencies
Prepare the release, verify contents, then restore and exercise the consumers.

**Evidence** [Verification](verification.md).
