# Feature Specification: Offline speaker diarization

**Feature Branch**: `main` (specification draft)

**Created**: 2027-01-01

**Status**: Draft

**Input**: User description: "Identify who spoke when in the English meeting and Persian–English interview, with optional language and text per turn."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Identify speakers (Priority: P1)

As a meeting reviewer, I need a timeline with stable anonymous labels within a recording.

**Why this priority**: A speaker may return after long pauses.

**Independent Test**: Run offline on the full AMI meeting and compare with its timed speaker annotations.

**Acceptance Scenarios**:

1. Given a meeting, when diarization runs, then recurring voices receive consistent labels and source times.
2. Given simultaneous voices, when overlap is detected, then the timeline can contain multiple active speakers.

---

### User Story 2 - Read speaker turns (Priority: P2)

As a bilingual reviewer, I want text and language decisions attached to speaker turns.

**Why this priority**: The interview switches languages.

**Independent Test**: Run the bilingual interview with automatic language selection.

**Acceptance Scenarios**:

1. Given a supported turn, when recognition is requested, then the result includes speaker, language, timed text and original offsets.
2. Given uncertain or unavailable language, when routing runs, then the turn retains the status and times.

---

### User Story 3 - Operate offline (Priority: P3)

As an application developer, I need bounded processing and clear failures.

**Why this priority**: Meetings can be long and assets may be missing.

**Independent Test**: Run with a missing model, silence and cancellation.

**Acceptance Scenarios**:

1. Given installed assets, when multiple files run, then the models are reused and labels start fresh per recording.
2. Given an interrupted request, when the caller cancels or disposes, then the SDK releases resources safely.

### Edge Cases

- Silence, short turns, overlapping speech and speaker changes at chunk boundaries need explicit handling.
- A person's language can change. Identity labels are local to the file.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Provide opt-in speaker diarization through the SDK and CLI on local PCM WAV audio.
- **FR-002**: Verify model origin, rights, checksums, input and output contracts, CPU execution and explicit acquisition. Keep speech recognition on TinyASR and language detection on TinyLID.
- **FR-003**: Return ordered anonymous speaker intervals with support for overlap. Preserve time offsets and allow an optional known speaker count.
- **FR-004**: Support optional explicit-language and automatic-language transcription of speaker turns. Preserve uncertain and unavailable outcomes.
- **FR-005**: Bound audio storage independent of recording length. Support cancellation, repeated calls and disposal. Keep model assets outside the default NuGet package.
- **FR-006**: Compare predictions with the AMI word annotations using speaker-label matching. Report missed speech, false alarms, confusion, overlap and speaker count. Test the real interview separately and disclose reference limits.

### Key Entities *(include if feature involves data)*

- Speaker interval — Local label, source times and optional language and transcript.
- Diarization evaluation — Reference policy, label mapping, overlap and error measures.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Report speaker count and time-based error components for the full four-speaker meeting and results for the bilingual interview.
- **SC-002**: Verify returned intervals remain inside each source file, including overlapping intervals, and distinguish silence from speech.
- **SC-003**: Demonstrate real Persian and English recognition with the original audio clock. Report missed or uncertain turns.
- **SC-004**: Verify offline reuse, cancellation, missing and corrupt assets, silence and release of owned resources.

## Assumptions

- Use the [meeting](../../tests/fixtures/speech/en/README.md) and [interview](../../tests/fixtures/speech/fa/README.md) with their original attribution.
- Use the existing [TinyLID feature](../009-tinylid-language-detection/spec.md). Speaker names and identity across files are out of scope.
- [Constitution](../../.specify/memory/constitution.md) principles I–V apply. Verify the stated outcomes with real assets and retain the evidence.
