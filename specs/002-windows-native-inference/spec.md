# Feature Specification: Windows native Persian inference

**Feature Branch**: `main` (specification draft)

**Created**: 2026-12-31

**Status**: Draft

**Input**: User description: "Prove that official TinyASR can transcribe a real Persian recording on the primary Windows machine."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Run Persian inference (Priority: P1)

As an integrator, I need a reproducible native run to establish that the engine and model work together.

**Why this priority**: Real Persian output establishes the baseline for managed integration.

**Independent Test**: Build from the audited revision and run a known Persian fixture offline.

**Acceptance Scenarios**:

1. **Given** a compatible local Persian model and known speech, **When** the smoke test runs on Windows x64, **Then** the shared library loads and returns text matching the expected utterance.
2. **Given** a missing or invalid model, **When** the test attempts to load it, **Then** the failure identifies the cause and releases partial resources.

---

### User Story 2 - Verify the native boundary (Priority: P2)

As a maintainer, I need to verify the callable surface and ownership rules before binding it.

**Why this priority**: A verified boundary protects the consumer from incompatible binaries.

**Independent Test**: Compare exported operations and runtime dependencies with the audit, then exercise success and failure paths.

**Acceptance Scenarios**:

1. **Given** a built library, **When** the reviewer checks its exports and dependencies, **Then** the required operations and runtime prerequisites match the documented contract.

---

### User Story 3 - Repeat the smoke test (Priority: P3)

As a tester, I need to distinguish reliable runs from stale artifacts.

**Why this priority**: A clean rebuild catches undeclared prerequisites.

**Independent Test**: Repeat the documented build and test in a clean environment.

**Acceptance Scenarios**:

1. **Given** a clean checkout with declared prerequisites, **When** the tester follows the instructions, **Then** the tester reproduces the transcription and observes cleanup.
2. **Given** a missing linker or incompatible Rust version, **When** the maintainer checks build readiness, **Then** the check identifies the missing or incompatible component and gives a corrective action before compilation.
3. **Given** a configured build host, **When** the maintainer runs the Rust probe, **Then** the report distinguishes compilation, linking and execution.

### Edge Cases

- Missing dependencies and incompatible CPU features require actionable diagnostics.
- Invalid pointers, malformed input and partial initialization must leave the process and subsequent runs usable.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Build the original CPU-only Windows x64 TinyASR DLL from the audited TinyASR revision using the verified toolchain and flags. Record actual filenames, exports and runtime dependencies.
- **FR-002**: Use the official interface for supported operations. Limit any adapter to verified gaps and document its public contract, ownership, errors and cleanup.
- **FR-003**: Validate adapter inputs, contain panics at the boundary, return explicit status and preserve readable UTF-8 diagnostics with unambiguous ownership.
- **FR-004**: Provide a native smoke test that loads a local Persian pack, submits representative speech in the audited format, reports the transcript and releases resources on success and failure.
- **FR-005**: Provide reproducible build and run commands and capture model identity, input identity, output and cleanup evidence. Verify CPU compatibility before running.
- **FR-006**: Before compiling, check installed Rust, Cargo, rustup, the Windows x64 target, MSVC compiler and linker, Windows SDK headers and libraries, and other audited prerequisites. Compare installed versions with upstream requirements and check for available updates. Distinguish required fixes from optional updates and report unavailable update checks. Keep toolchain changes explicit.
- **FR-007**: Record the original DLL’s source revision, build settings and digest for downstream packaging. When an adapter is required, document how it links to TinyASR and which binaries the consumer must load.
- **FR-008**: Before the native build, compile, link and execute a minimal Rust program for the active Windows x64 MSVC target. Record the compiler version, target, exit status and diagnostics. Verify that the smoke test uses every required Persian asset from 001.

### Key Entities *(include if feature involves data)*

- Native artifact — Verified revision, architecture, exports and prerequisites.
- Smoke run — Model, speech fixture, expected words, transcript and cleanup record.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: One clean Windows x64 build produces a loadable artifact with every required dependency accounted for.
- **SC-002**: Two independent offline runs produce recognizable Persian text matching the fixture’s documented key words.
- **SC-003**: Every tested success and failure path releases its acquired resources exactly once.
- **SC-004**: A second operator can reproduce the smoke test using only the documented prerequisites and commands.
- **SC-005**: The readiness report covers every audited prerequisite and distinguishes a missing linker, an incompatible compiler and an optional update. Missing required tools block the build.
- **SC-006**: The prerequisite probe produces its expected output and exits successfully. A failed stage identifies the missing prerequisite and leaves native build readiness open.

## Assumptions

- Requires [001](../001-upstream-api-audit/spec.md) with a verified Windows path and Persian pack. A missing prerequisite blocks the demonstration.
- The native test uses prepared audio meeting the audited input contract. General WAV handling belongs to 003.
- [Constitution](../../.specify/memory/constitution.md) principles I, II, III, IV, V apply. Acceptance requires the evidence in the measurable outcomes above.
