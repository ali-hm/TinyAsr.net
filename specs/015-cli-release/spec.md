# Feature Specification: Downloadable CLI

**Feature Branch**: `main`

**Created**: 2027-01-01

**Status**: Implemented and tested

**Input**: Publish a CLI on GitHub Releases that fetches the models required by the user's command.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Run a downloaded CLI (Priority: P1)

A user extracts the archive for their system and transcribes a Persian WAV
without installing a development toolchain.

**Independent Test** Run the Windows and Linux executables in empty directories
and compare their Persian output with the reference.

**Acceptance Scenarios**

1. The release includes the runtime, native inference and speaker dependencies.
2. A first transcription installs the needed pair. A second run works offline.
3. Help, version and listing have no network side effects.

### User Story 2 - Control model use (Priority: P1)

A user can select a cache, reuse existing files or disable downloads.

**Independent Test** Run the CLI with an empty root, then with cached models
and an explicit model file. Check what changed on disk.

**Acceptance Scenarios**

1. The release may download missing assets for a requested operation. The SDK
   and source builds retain offline defaults.
2. Offline mode reports a missing asset and exits without installation.
3. Detection and speaker commands request the assets they use. Invalid arguments
   and unavailable languages produce meaningful errors.

### User Story 3 - Verify a release (Priority: P2)

A user checks the archive against the published SHA-256 digest and sees the
same version in the executable and release tag.

**Independent Test** Download the published files, verify the checksums and
run the extracted CLI.

**Acceptance Scenarios**

1. Windows x64 and Linux x64 archives include license notices and instructions.
2. Release notes explain the cache, system dependencies, network usage and offline mode.

### Edge Cases

Handle missing input, conflicting options, unavailable sources, interrupted or
invalid downloads, existing model files and a cache that cannot be written.

## Requirements *(mandatory)*

- **FR-001** Publish self-contained Windows x64 and Linux x64 CLI archives with checksums.
- **FR-002** Use the shared version and verified managed and native assets.
- **FR-003** Fetch only required missing assets into a per-user cache or explicit root.
- **FR-004** Verify assets before use and retain the existing upstream and mirror policy.
- **FR-005** Support offline execution, explicit acquisition and an explicit model path.
- **FR-006** Preserve JSON output, exit statuses and existing source-build defaults.
- **FR-007** Document the supported operations and prerequisites in the release and README.

## Success Criteria *(mandatory)*

- **SC-001** Both binaries report the release version and transcribe the digit fixture.
- **SC-002** A clean first run creates a verified pair. A cached offline run returns the same text.
- **SC-003** Listing, help, missing input and an offline cache miss create no models.
- **SC-004** TinyLID, speaker analysis and separation operate with required assets.
- **SC-005** The downloaded GitHub archives match the published checksums.

## Assumptions

The [constitution](../../.specify/memory/constitution.md) governs offline SDK
operation. The owner requested automatic acquisition for the distributed CLI.
Use the [verified catalog](../../models/manifest.json) and the existing
[release record](../014-model-pack-names/release.json).
