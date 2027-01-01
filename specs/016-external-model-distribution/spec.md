# Feature Specification: External model distribution

**Feature Branch**: `main`

**Created**: 2027-01-01

**Status**: Implemented and verified

**Input**: Distribute the SDK, TinyLID and speaker tools without model packages or embedded weights.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Install lightweight libraries (Priority: P1)

A developer installs the SDK or a companion without receiving model files.

**Independent Test** Build the packages, inspect their dependencies, archives and managed resources, then publish a consumer.

**Acceptance Scenarios**

1. The release includes only AliHm.TinyAsr, AliHm.TinyAsr.Lid and AliHm.TinyAsr.Speakers.
2. Recognition, VAD, detector and speaker binaries stay external.

### User Story 2 - Use external assets (Priority: P1)

A user can reuse a model folder or acquire missing files on demand.

**Independent Test** Run recognition, detection and speaker analysis with an external root. Use an empty cache to verify first-use downloads and offline reuse.

**Acceptance Scenarios**

1. The SDK and companions load verified folders without network access by default.
2. Explicit acquisition populates a writable cache. The CLI continues to acquire missing assets on demand.

### Edge Cases

Legacy aliases, stale release records and transitive dependencies must not reintroduce packaged models. Missing files produce actionable errors.

The SDK and CLI use the working directory's models folder when no directory
is supplied. Explicit paths and ordered roots override this default.

## Requirements *(mandatory)*

- **FR-001** Stop building model packages and their aliases.
- **FR-002** Preserve native libraries, verified manifests, and the repository mirror.
- **FR-003** Reject model payloads during packaging and consumer verification.
- **FR-004** Document migration from package references to external roots and opt-in downloads.
- **FR-005** Use ./models for the SDK and CLI. Fetch missing assets from the pinned source with a verified GitHub fallback.

## Success Criteria *(mandatory)*

- **SC-001** Three libraries or dependency packages pass archive and resource inspection.
- **SC-002** Framework-dependent, self-contained and single-file consumers transcribe Persian from an external root.
- **SC-003** The SDK, TinyLID, diarization and separation pass real external-model checks.
- **SC-004** A fresh working directory receives a verified model pair on first use and supports an offline repeat. Custom roots remain independent.

## Assumptions

This changes future builds. Existing versions are historical releases. The
[constitution](../../.specify/memory/constitution.md) governs model verification.
