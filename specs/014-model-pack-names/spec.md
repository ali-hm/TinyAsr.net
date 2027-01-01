# Feature Specification: Model pack names and resolution

**Feature Branch**: `main`

**Created**: 2027-01-01

**Status**: Published and verified

**Input**: Publish complete model names with compatibility IDs, signed assemblies, ordered external directories and opt-in downloads.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Select a model (Priority: P1)

A developer chooses a model by its complete language coverage.

**Independent Test** Install EnEsItPt alone and transcribe English and Italian.

**Acceptance Scenarios**

1. EnRuUk, FrDe and EnEsItPt install the corresponding upstream models and VAD.
2. Fa, Ar and Lid retain their established names.

### User Story 2 - Upgrade an existing project (Priority: P2)

A consumer upgrades En, De or It without changing its package ID.

**Independent Test** Restore all three aliases in a clean project and compare the output to the full names.

**Acceptance Scenarios**

1. Each alias brings in the corresponding model and VAD through a dependency.
2. Installing both names produces only one pair of files for the model.

### User Story 3 - Resolve and publish (Priority: P3)

A consumer requests a language and receives a usable model from installed assets.

**Independent Test** Exercise English with either or both packs, a corrupt preferred pack and a versioned installation. Verify the public NuGet release.

**Acceptance Scenarios**

1. A verified English pack works alone. EnRuUk wins when both are verified.
2. An invalid pair cannot displace a verified alternate.
3. The public release restores and transcribes real speech through both naming schemes.

### User Story 4 - Use external models (Priority: P2)

An application can use the SDK, detector and speaker companion without installing any model packages.

**Independent Test** Run recognition, detection and speaker analysis with disjoint external directories and no copied model assets.

**Acceptance Scenarios**

1. One or more directories supply all required files. Explicit model paths remain available.
2. When opted in, missing models download to the first directory. The pinned source has priority and GitHub provides a checked fallback.
3. When offline or cancelled, no partial install is activated.

### Edge Cases

Missing files, invalid pointers, digest mismatches, unsupported languages and inconsistent package dependencies require explicit handling.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001** Name each model package after the upstream pack and retain its complete coverage.
- **FR-002** Preserve all three old IDs as dependency-only packages.
- **FR-003** Resolve a verified installed pair, retaining the existing English priority and versioned layout.
- **FR-004** Distinguish unsupported codes from missing or invalid installations.
- **FR-005** Test and publish the new SDK, companion and models to NuGet.org.

- **FR-006** Share a release version across all packages and managed DLLs. Verify strong names and keep the private key out of Git.
- **FR-007** Support external directories for the SDK, TinyLID, diarization and separation. Preserve default offline behavior.
- **FR-008** Provide a model-free TinyLID entry point and document the models included in each package.
- **FR-009** Publish verified fallback assets to GitHub and test the runtime download path.

### Key Entities *(include if feature involves data)*

- Pack — upstream language list, model, VAD and digests.
- Compatibility package — old ID and a dependency on the corresponding new ID.
- Release — versioned packages with tested artifacts.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001** Three renamed packages each install exactly one verified pair. All three aliases contain zero model binaries.
- **SC-002** English resolves in either single-pack configuration and prefers EnRuUk when both are valid.
- **SC-003** An invalid preferred model, VAD or pointer cannot prevent use of the verified alternate.
- **SC-004** All twelve release IDs appear on NuGet.org at 0.2.0. Test actual recognition from the public feed.

- **SC-005** The signed SDK and companion pass verification. No private key appears in Git.
- **SC-006** A model-free consumer uses external assets. Verify all 15 GitHub files and demonstrate the fallback with a simulated upstream outage.

## Assumptions

The [previous release](../013-nuget-distribution/verification.md) provides the published IDs. Model bytes stay pinned to the existing [manifest](../../models/manifest.json). The [constitution](../../.specify/memory/constitution.md) governs verification and publication.
