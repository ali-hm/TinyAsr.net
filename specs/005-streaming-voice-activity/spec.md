# Feature Specification: Streaming and voice activity

**Feature Branch**: `main` (specification draft)

**Created**: 2026-12-31

**Status**: Draft

**Input**: User description: "Offer incremental recognition and optional speech detection only where upstream evidence supports them."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Recognize live speech (Priority: P1)

As a live-caption developer, I need to feed successive audio chunks and finish a session with a transcript.

**Why this priority**: Incremental processing determines whether live use is possible.

**Independent Test**: Feed one known utterance in uneven chunks and stop the session.

**Acceptance Scenarios**:

1. **Given** verified streaming support and a loaded model, **When** the caller starts, feeds and stops a session, **Then** the engine processes chunks in order and returns final text.
2. **Given** a session already stopped, **When** the caller submits another chunk, **Then** the engine rejects the invalid transition without changing the result.
3. **Given** a supported sequence of provisional and final updates, **When** the client replays it, **Then** the displayed text matches the final result without duplicated words.

---

### User Story 2 - Detect speech (Priority: P2)

As a developer, I need the required voice activity detector to distinguish speech from silence.

**Why this priority**: Speech detection affects which audio reaches recognition.

**Independent Test**: Compare speech and silence with the required detector and verify that a missing VAD asset prevents initialization.

**Acceptance Scenarios**:

1. **Given** the recognizer and required VAD assets, **When** the caller feeds speech and silence, **Then** the documented speech and silence behavior is observable.
2. **Given** a missing VAD file, **When** the caller creates the engine, **Then** the error identifies the required companion file.

---

### User Story 3 - Discover limitations (Priority: P3)

As an integrator, I need to know which optional capabilities I may rely on.

**Why this priority**: Accurate limitations prevent unsupported integrations.

**Independent Test**: Compare the published feature list with the audit and observed behavior.

**Acceptance Scenarios**:

1. **Given** an unsupported streaming or detection mode, **When** the developer checks the SDK and documentation, **Then** the limitation is explicit and no unsupported option is advertised.

### Edge Cases

- Empty chunks, invalid rates, duplicate starts, premature stops and late writes follow documented state rules.
- Cancellation, disposal or model switching during a session must protect active buffers and prevent cross-session leakage.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Determine streaming support and VAD requirements independently from the audit. For each unsupported capability document the limitation and omit its public controls.
- **FR-002**: Where supported, provide asynchronous start, ordered audio processing and stop with final output. Report interim results only where verified. Never present whole-file buffering as native streaming.
- **FR-003**: Enforce the verified input format, chunk constraints and session state. Bound pending work and preserve ordering and ownership through cancellation and shutdown.
- **FR-004**: Validate required VAD assets before recognition. Expose a VAD switch only if the audited mode supports disabling detection. Document detector behavior and report incompatible configurations before processing.
- **FR-005**: Expose timing and segment information only when supported. Document its units and relation to the session audio.
- **FR-006**: For verified streaming events, define the lifetime and ordering of provisional text, committed words and final replacements. Replace superseded provisional text, append each commitment once and apply final replacements to their declared scope. Document how consumers obtain the authoritative final transcript.

### Key Entities *(include if feature involves data)*

- Session — Model, state, ordered chunks and supported output.
- Detector configuration — Verified capability, required assets and enabled state.
- Streaming update — Order, text, provisional or committed status and replacement scope.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Every advertised optional capability has a verified upstream contract and a passing real test. Unsupported capabilities have documented limitations and zero exposed controls.
- **SC-002**: Where streaming is available, two different valid chunk layouts each produce the expected Persian words with one final result per session.
- **SC-003**: Where VAD is required or enabled, speech and silence fixtures meet the documented behavior and missing required assets produce a clear failure.
- **SC-004**: All tested invalid transitions preserve session integrity and all terminated sessions release resources.
- **SC-005**: For each supported event sequence, replaying updates yields exactly the final transcript, including Persian spacing and punctuation. Test revised provisional text, repeated words, final replacements where supported and termination with an open utterance.

## Assumptions

- Requires [001](../001-upstream-api-audit/spec.md) and [003](../003-managed-file-transcription/spec.md). The audit decides which paths apply.
- No interim text or timing precision is assumed. If neither capability exists, the deliverable is the verified limitation record. A required detector is a dependency even when no user control exists.
- [Constitution](../../.specify/memory/constitution.md) principles I, II, III, IV, V apply. Acceptance requires the evidence in the measurable outcomes above.
