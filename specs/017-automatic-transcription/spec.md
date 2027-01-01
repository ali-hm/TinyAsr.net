# Feature Specification: Automatic transcription

**Feature Branch**: `main`

**Created**: 2027-01-01

**Status**: Implemented and verified

**Input**: Detect the language, load the appropriate recognizer and transcribe with minimal configuration. Apply automatic processing to speaker tools and document the paths.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Transcribe without a language code (Priority: P1)

A caller submits a recording or samples without choosing a language or model.

**Independent Test** Run the same engine on Persian and English, then repeat English.

**Acceptance Scenarios**

1. The SDK and CLI identify speech with TinyLID and load the matching pack on demand.
2. Explicit language and file choices remain available. No speech and uncertain decisions have clear outcomes.
3. Offline operation uses verified local assets. Opt-in acquisition uses the configured root.

### User Story 2 - Analyze speakers (Priority: P1)

A user can obtain timed speaker text, separate overlapping audio or generate a meeting transcript with only an input file.

**Independent Test** Run the speaker commands on a real recording with defaults, then request labels or audio alone.

**Acceptance Scenarios**

1. Diarization estimates the speaker count and selects a recognizer per turn.
2. Separation uses the full file by default and selects a recognizer per track. An existing output is protected.
3. One CLI command or SDK call gives timed meeting text with local labels when names are omitted. Retain uncertain turns.

### Edge Cases

Cover missing or unsupported packs, ambiguous audio, silence, invalid options, incompatible paths, cancellation and repeated requests.

## Requirements *(mandatory)*

- **FR-001** Support automatic recognition for recordings and sample buffers with reusable models.
- **FR-002** Preserve explicit selection and existing offline controls.
- **FR-003** Apply automatic defaults to diarization, separation and meetings. Provide explicit label-only and audio-only modes.
- **FR-004** Support abbreviated CLI input and safe default separation output.
- **FR-005** Explain the speaker paths, model files, outputs and limits.

## Success Criteria *(mandatory)*

- **SC-001** Real Persian and English recordings transcribe without a supplied language. Repeated requests reuse the recognizer.
- **SC-002** Mixed-language intervals, speaker turns and separated tracks retain their language decisions.
- **SC-003** Offline use, explicit choices, uncertainty, cancellation and output collision checks pass.

## Distribution

Publish the three 0.3.0 packages and the verified CLI archives. Retire the old model package listings separately, subject to NuGet.org permission.

## Assumptions

The [constitution](../../.specify/memory/constitution.md) governs verification and downloads. Automatic selection applies to recorded input. Live streams require a known language before a session opens.
