# Tasks: Downloadable CLI

**Input** [Spec](spec.md), [plan](plan.md), [research](research.md), [data model](data-model.md), [contract](contracts/behavior.md) and [quickstart](quickstart.md).

## Phase 1: Setup
- [x] T001 Confirm platform requirements and release policy in specs/015-cli-release/research.md.

## Phase 2: Foundations
- [x] T002 Select the distribution policy in src/TinyAsr.Cli/TinyAsr.Cli.csproj and Program.cs.

## Phase 3: User story 1 — Run a downloaded CLI
- [x] T003 [US1] Route recognition and language detection through SDK acquisition in src/TinyAsr.Cli/Commands.cs.
- [x] T004 [US1] Build both archives and check native binaries and signatures in scripts/build-cli-release.ps1.
- [x] T005 [US1] Verify first-use and cached Persian recognition in specs/015-cli-release/verification.md.

## Phase 4: User story 2 — Control model use
- [x] T006 [US2] Handle offline, cache and explicit paths in src/TinyAsr.Cli/Commands.cs.
- [x] T007 [US2] Apply the same policy in src/TinyAsr.Cli/SpeakerCommands.cs.
- [x] T008 [US2] Exercise invalid inputs, flags, TinyLID and speaker operations in specs/015-cli-release/verification.md.

## Phase 5: User story 3 — Verify a release
- [x] T009 [US3] Document installation, flags and prerequisites in README.md and Docs/DEPLOYMENT.md.
- [x] T010 [US3] Verify release checksums and publish GitHub assets with instructions from specs/015-cli-release/quickstart.md.

## Phase 6: Review
- [x] T011 Record checks and update Docs/CHANGELOG.md and specs/015-cli-release/verification.md.

## Dependencies
Prepare the CLI policy first. Validate both archives before uploading.
Verify published downloads against the local hashes.

**Evidence** [Verification](verification.md).
