# Feature Specification: NuGet distribution

**Feature Branch**: `main`

**Created**: 2027-01-01

**Status**: Published and verified

**Input**: Publish the SDK with required native libraries and separate packages for language models.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Install the SDK (Priority: P1)

A developer installs the SDK on .NET 10 and loads the native library on Windows or Linux x64.

**Independent Test** Install from a local feed in a clean consumer application.

**Acceptance Scenarios**

1. Given the SDK package, a consumer can load the correct native library on supported systems.
2. Given a model package, recognition works offline without manual copying.

### User Story 2 - Choose languages (Priority: P2)

A developer selects Persian, English, German, Arabic or Italian independently.

**Independent Test** Install one language, then all five together.

**Acceptance Scenarios**

1. Each package includes its original model and required VAD.
2. Multiple packages coexist in separate directories and survive publishing.

### User Story 3 - Publish a release (Priority: P3)

The maintainer publishes the verified packages using an authorized account.

**Independent Test** Check package identifiers and versions against the public feed.

**Acceptance Scenarios**

1. With authorized credentials, upload the tested release and verify public availability.
2. With no credentials, preserve the tested packages for publication.

### Edge Cases

Existing IDs, unavailable credentials, incomplete assets, native architecture mismatches and invalid hashes must be detected.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001** Package the SDK with verified Windows and Linux x64 assets.
- **FR-002** Distribute five separate language packages, each with its required VAD and upstream notices.
- **FR-003** Preserve verified local paths in build and publish outputs.
- **FR-004** Verify package contents, consumer behavior and public release status.

### Key Entities *(include if feature involves data)*

- SDK package — managed API and native libraries.
- Model package — independently installable language assets and source information.
- Release — versioned, verified packages and publishing results.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001** A fresh consumer recognizes real speech on Windows and Linux x64.
- **SC-002** Five separate model packages install with all required assets, with zero digest mismatches.
- **SC-003** Compare the release IDs and versions against NuGet.org and verify publication when access is available.

## Assumptions

Use the existing model packs with their multilingual capabilities intact. The optional language detector and speaker assembly may be installed independently. Use the existing version 0.1.0 and an available publisher-specific prefix. Follow the [constitution](../../.specify/memory/constitution.md).
