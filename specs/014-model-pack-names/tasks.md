# Tasks: Model pack names and resolution

**Input** [Spec](spec.md), [plan](plan.md), [research](research.md), [data model](data-model.md), [contract](contracts/behavior.md) and [quickstart](quickstart.md).

## Phase 1: Setup
- [x] T001 Confirm package IDs and source revisions in specs/014-model-pack-names/research.md.

## Phase 2: Foundations
- [x] T002 Centralize release version in Directory.Build.props and use it in library and consumer projects.
- [x] T003 Produce version and hash evidence in scripts/package.ps1.

## Phase 3: User story 1 — Select a model
- [x] T004 [US1] Map the three full names to the verified packs in scripts/package.ps1.
- [x] T005 [US1] Check actual English and Italian recognition in tests/packaging-all/Program.cs.

## Phase 4: User story 2 — Upgrade
- [x] T006 [US2] Add dependency-only packages in packaging/Compatibility.csproj.
- [x] T007 [US2] Verify alias-only and combined installation in tests/packaging-all/AllModels.csproj.

## Phase 5: User story 3 — Resolve and publish
- [x] T008 [US3] Test installed and damaged pairs in tests/TinyAsr.Tests/Program.cs.
- [x] T009 [US3] Share verified lookup in src/TinyAsr.NET/ModelCatalog.cs.
- [x] T010 [US3] Publish the validated release through scripts/publish-packages.ps1 and verify public restores.

## Phase 6: User story 4 — External models
- [x] T012 [US4] Add ordered model search and opt-in acquisition in src/TinyAsr.NET/ and src/TinyAsr.Speakers/.
- [x] T013 [US4] Verify the model-free consumer in tests/packaging-all/ and GitHub sources in specs/014-model-pack-names/verification.md.
- [x] T014 [US4] Add private key generation, signed builds and verification in scripts/new-signing-key.ps1 and Directory.Build.props.
- [x] T015 [US4] Add usage examples in README.md and packaging/.

## Phase 7: Review
- [x] T011 Record versioning and verification in Docs/CHANGELOG.md, Docs/DEPLOYMENT.md and specs/014-model-pack-names/verification.md.

## Dependencies
Prepare the release version first. Test packages, aliases and resolution before upload. Verify NuGet indexing before recording completion.

**Evidence** [Verification](verification.md).
