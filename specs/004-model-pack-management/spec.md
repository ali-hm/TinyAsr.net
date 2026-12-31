# Feature Specification: Offline model pack management

**Feature Branch**: `main` (specification draft)

**Created**: 2026-12-31

**Status**: Draft

**Input**: User description: "Discover, validate, acquire and switch verified Persian and multilingual packs explicitly."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Select a local model (Priority: P1)

As a developer, I need to identify compatible packs before opening an engine.

**Why this priority**: Selecting the right model prevents invalid requests.

**Independent Test**: List a local collection containing valid and invalid files while offline.

**Acceptance Scenarios**:

1. **Given** a Persian pack and a verified multilingual pack, **When** the developer lists available models, **Then** each pack shows its location, supported languages and available metadata.
2. **Given** an incompatible language or corrupt pack, **When** the developer selects it, **Then** validation explains the mismatch before inference.

---

### User Story 2 - Switch safely (Priority: P2)

As an application operator, I need to change languages without disrupting active requests.

**Why this priority**: Safe replacement preserves work in progress.

**Independent Test**: Switch packs while a request is running, then try an invalid replacement.

**Acceptance Scenarios**:

1. **Given** a running request and a compatible replacement, **When** the switch completes, **Then** the active request finishes with its original model and subsequent work uses the new one.

---

### User Story 3 - Acquire a pack explicitly (Priority: P3)

As a deployer, I need to install a licensed pack from its documented source.

**Why this priority**: Explicit acquisition gives operators control of downloads.

**Independent Test**: Follow the published download instructions and use the pack offline.

**Acceptance Scenarios**:

1. **Given** a verified download and applicable terms, **When** the operator explicitly requests the pack, **Then** the complete asset set passes validation before becoming available.
2. **Given** a fresh installation, **When** the operator runs explicit model setup without a language selection, **Then** the Persian pack and its required dependencies are acquired without unrelated language packs.
3. **Given** a verified shared pack, **When** the user requests one of its languages, **Then** setup shows the full coverage and downloads the pack once.
4. **Given** a usable installation, **When** a replacement asset fails digest verification, **Then** the original installation remains usable offline.

### Edge Cases

- An interrupted download cannot replace a valid pack. An empty directory yields an empty listing with setup guidance.
- During unload, active work retains its model and new requests require a loaded pack.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Discover local packs and resolve explicit model paths. Report identity, location, compatibility, supported languages and available metadata without assuming filenames.
- **FR-002**: Validate pack format, required files and selected language. Distinguish missing, corrupt and incompatible inputs.
- **FR-003**: Allow safe switching and explicit unloading. Preserve active work, retain the previous usable model on failed replacement and release retired resources when safe.
- **FR-004**: Provide explicit PowerShell and shell download commands for verified packs with source, revision, terms and validation instructions. Keep verified repository models outside default packages.
- **FR-005**: Keep listing, initialization and recognition offline. Never trigger a download during engine creation.
- **FR-006**: Offer a Persian-only default for explicit setup. Let users request English, German, Arabic and Italian individually or together. Provide instructions for other verified languages. Show the selected pack, all covered languages, download size, destination and terms before acquisition.
- **FR-007**: Resolve language requests against the audited catalog. Reuse an existing valid pack, deduplicate shared downloads and report unavailable languages without substituting a different language. Validate the downloaded artifact before installation.
- **FR-008**: Resolve the full required asset set per mode, including VAD when required. Pin source revisions and verify each downloaded asset against a trusted digest and the audited compatibility rules. Stage the complete set before activation. Preserve the previous usable installation if verification, download or activation fails.
- **FR-009**: Provide an explicit update tool that checks upstream model revisions and reports changed assets without modifying the installation. Apply selected updates only after verifying the source, digests, licenses and compatibility with the current DLL. Preserve the previous working pair on failure.

### Key Entities *(include if feature involves data)*

- Pack — Local path, verified origin, format, languages and compatibility.
- Asset set — Required files, revisions, trusted digests and activation status.
- Model selection — Active pack, pending replacement and outstanding requests.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Every valid fixture is listed with its verified languages and every invalid fixture is rejected with a reason.
- **SC-002**: One successful switch and one failed switch preserve all active transcripts and leave exactly the intended model usable.
- **SC-003**: Explicit unload releases all retired resources. A subsequent request reports the missing model.
- **SC-004**: After explicit acquisition, listing and transcription complete with zero network requests.
- **SC-005**: Default setup acquires one Persian recognizer and its required dependencies. Each optional language request resolves to its verified pack or reports an explicit blocker. Repeating setup with valid local copies transfers zero model bytes.
- **SC-006**: Explicit Persian setup installs every required asset and validates every digest before activation. Tests with an interrupted transfer, a mismatched digest and a missing dependency leave the previous installation usable offline.
- **SC-007**: A check-only run changes zero local assets. A verified update replaces the selected pair together. A failed update preserves both previous hashes.

## Assumptions

- Requires [001](../001-upstream-api-audit/spec.md) and [003](../003-managed-file-transcription/spec.md). Multilingual tests depend on an officially verified pack.
- Local directory names are user choices. The official catalog determines supported languages.
- The initial default is Persian (`fa`). English (`en`), German (`de`), Arabic (`ar`) and Italian (`it`) are opt-in. Confirm the [official catalog](https://huggingface.co/TelegramMessenger/TinyASR/tree/main/models) against the pinned audit before publishing mappings.
- [Constitution](../../.specify/memory/constitution.md) principles I, II, III, V apply. Acceptance requires the evidence in the measurable outcomes above.
