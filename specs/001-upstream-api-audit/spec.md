# Feature Specification: TinyASR upstream audit

**Feature Branch**: `main` (specification draft)

**Created**: 2026-12-31

**Status**: Draft

**Input**: User description: "Establish which TinyASR capabilities the SDK can safely offer before writing implementation code."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Verify the source (Priority: P1)

As an SDK maintainer, I need a reproducible record of the engine and model revisions so I can check every integration decision.

**Why this priority**: Source provenance determines whether every later decision is reproducible.

**Independent Test**: Follow the audit references from a clean checkout of both recorded revisions.

**Acceptance Scenarios**:

1. **Given** the official source and model repositories, **When** a reviewer follows the recorded revisions and paths, **Then** the reviewer locates the header, Rust sources, build scripts, examples and model documentation.
2. **Given** a claim with conflicting sources, **When** the reviewer compares the sources, **Then** the audit records the discrepancy and blocks reliance on the disputed behavior.
3. **Given** a candidate Persian pack, **When** the reviewer traces the loading contract, **Then** the audit identifies required companion assets and whether VAD is configurable.

---

### User Story 2 - Choose the native boundary (Priority: P2)

As an interop engineer, I need verified contracts to decide whether direct calls cover the required operations.

**Why this priority**: The native boundary depends on verified ownership and signatures.

**Independent Test**: Trace one model from loading through inference and release using the audit alone.

**Acceptance Scenarios**:

1. **Given** a required operation, **When** the reviewer checks the public header and implementation, **Then** the audit identifies the exact contract, a verified adapter gap or an unsupported operation.

---

### User Story 3 - Verify language and platform coverage (Priority: P3)

As a release engineer, I need to know which models and machines can be tested.

**Why this priority**: Pack and platform evidence defines the first test environment.

**Independent Test**: Trace the Persian pack and each target platform to its source evidence.

**Acceptance Scenarios**:

1. **Given** a candidate pack or target platform, **When** the reviewer checks its support, **Then** the audit identifies the evidence, prerequisites and unresolved constraints.

### Edge Cases

- An inaccessible revision, missing Persian pack or ambiguous ownership rule blocks the dependent work until resolved.
- An upstream revision change requires rechecking affected evidence before adoption.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Record both official repositories, immutable revisions and relevant source paths in `Docs/UPSTREAM_API_AUDIT.md` before implementation begins.
- **FR-002**: Trace every relevant native function, type, calling convention, argument, return value, error and ownership rule to the header and implementation. Cover model and context lifetime, buffer validity, cleanup, thread safety and cancellation.
- **FR-003**: Verify sample rate, channel count, sample representation, file and streaming behavior, VAD dependencies, timestamps, segments, language selection and metadata. Distinguish upstream features from SDK responsibilities.
- **FR-004**: Identify actual Persian and multilingual pack names, formats, compatibility, download locations and licensing terms from the official model repository. Flag any unresolved terms before distribution.
- **FR-005**: Record supported operating systems, architectures, CPU features, runtime detection, build tools, flags, output names and linkage dependencies. Check the reference CPU against the requirements.
- **FR-006**: Compare each required operation with the official C surface. Prefer direct access where sufficient. Justify each proposed adapter operation with a verified Rust capability and document unsupported features.

- **FR-007**: Verify the pack and language mapping for Persian, English, German, Arabic and Italian. Distinguish selectable languages from embedded foreign words and identify shared packs. Confirm which native outputs can be distributed and embedded under the applicable terms.
- **FR-008**: Map the complete asset set for each mode, including any required VAD model. Verify whether VAD can be disabled. Record source revisions, trusted digests or how to establish them, compatibility and validation steps. Trace chunk limits, cancellation points and the ordering and meaning of provisional, committed and replacement output.

### Key Entities *(include if feature involves data)*

- Contract evidence — Revision, source location, observed behavior and limitations.
- Capability decision — Required operation, verified support, gap and consequence.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Both repositories have reproducible revision references and every proposed native operation has a source citation.
- **SC-002**: All ten audit topics have findings or explicit blockers. No unresolved contract is approved for use.
- **SC-003**: A second reviewer can trace one Persian model through loading, inference and cleanup and reproduce the boundary decision from the cited sources.
- **SC-004**: All four target platforms have a recorded support decision or explicit blocker.
- **SC-005**: Each of the five requested languages has a verified pack mapping or a documented blocker. The audit records distribution constraints for each proposed native artifact.
- **SC-006**: Each supported mode has an asset inventory and a documented VAD decision. File and streaming findings identify the verified chunk and output contracts or an explicit blocker.

## Assumptions

- The audit covers ten topics. These are native operations, signatures and calling conventions, model lifetime, audio input, file and streaming support, VAD, language packs, builds and linkage, ownership and errors, and platform support.
- The constitution identifies the two official sources. This research precedes all implementation and requires no existing solution.
- The audit path uses the repository’s existing `Docs/` casing.
- [Constitution](../../.specify/memory/constitution.md) principles I, II, III, IV apply. Acceptance requires the evidence in the measurable outcomes above.
