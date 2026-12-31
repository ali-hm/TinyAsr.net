# Feature Specification: Reusable C# transcription engine

**Feature Branch**: `main` (specification draft)

**Created**: 2026-12-31

**Status**: Draft

**Input**: User description: "Deliver the first milestone with a reusable offline engine, Persian WAV and sample input, and a runnable consumer."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Transcribe several Persian files (Priority: P1)

As a C# developer, I want to open one engine and await transcripts for multiple recordings without paying the model load cost again.

**Why this priority**: Repeated Persian file recognition is the first milestone.

**Independent Test**: Run the consumer against two distinct Persian WAV files with one engine and record model loads.

**Acceptance Scenarios**:

1. **Given** a valid local Persian pack and two spoken recordings, **When** the developer transcribes both files in sequence, **Then** each result contains the corresponding Persian text and the model loads once.
2. **Given** a stereo PCM recording with a different supported sample rate, **When** the developer submits it, **Then** the engine converts it to the verified input format and reports the original audio duration.
3. **Given** a long recording with speech crossing chunk boundaries, **When** the developer transcribes it, **Then** the engine preserves the speech sequence while keeping audio buffers bounded.

---

### User Story 2 - Transcribe in-memory audio (Priority: P2)

As an application developer, I need to submit samples without writing temporary files.

**Why this priority**: Sample input lets applications work without temporary files.

**Independent Test**: Submit a known sample buffer and compare its transcript with the equivalent file.

**Acceptance Scenarios**:

1. **Given** valid samples and their rate, **When** the caller awaits recognition, **Then** the result includes text and durations while the calling UI remains responsive.

---

### User Story 3 - Control engine lifetime (Priority: P3)

As a host developer, I need bounded work and predictable cleanup under cancellation and failure.

**Why this priority**: Predictable shutdown protects long-running applications.

**Independent Test**: Overlap requests, cancel queued work and dispose during a running request.

**Acceptance Scenarios**:

1. **Given** a busy engine with queued work, **When** the caller cancels a queued request and disposes the engine, **Then** cancelled work stays out of inference, active resources remain valid until safe to release and later calls fail predictably.

### Edge Cases

- Reject empty, truncated or compressed WAV data, invalid sample rates and non-finite samples. Leave a healthy engine usable after invalid input.
- Repeated disposal, a full request queue and cancellation during blocking work must preserve ownership and report the documented outcome.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Provide an asynchronous C# engine for creation, file and floating-point sample transcription, cancellation and disposal. Validate model path, language, supported thread settings, concurrency limit, optional native location and any required audio rate before initialization.
- **FR-002**: Resolve the audited native library from an explicit override or the verified distribution mode in 007 and preserve its exact call and ownership contracts. Each engine owns its model and context. Release resources deterministically, including after partial failure.
- **FR-003**: Load once per engine and reuse across requests. Bound concurrent work, document whether excess requests wait or fail, serialize unsafe operations and allow independent engines only where safety is verified. Keep blocking work off the calling UI thread.
- **FR-004**: Parse WAV PCM by declared encoding. Validate channels, lengths, rates and samples. Convert to mono, resample and convert sample representation as required. Reject unsupported codecs and malformed input with specific errors.
- **FR-005**: Return text, processing duration, audio duration and known language. Include segments, timestamps and other metadata only when verified. Expose only settings the engine honors.
- **FR-006**: Distinguish missing native library, missing or invalid model, invalid audio, unsupported language, initialization failure, recognition failure and cancellation where reliably detectable. Preserve native diagnostics.
- **FR-007**: Document cancellation boundaries. Never claim active inference stopped without confirmation. Protect buffers until native access ends and reject new calls after disposal begins.
- **FR-008**: Provide a runnable C# sample and tested instructions for Windows x64. Record the native build, managed load, real Persian model, distinct WAV transcripts, single load count and cleanup as first-milestone evidence.
- **FR-009**: Process supported WAV recordings incrementally using bounded audio buffers, including during conversion. Preserve resampling state and timing across chunks. Check cancellation between chunks, stop accepting new audio after cancellation and release resources safely. Preserve original Persian text, including half-spaces.

### Key Entities *(include if feature involves data)*

- Engine — Validated settings, model lifetime, request capacity and disposal state.
- Transcription — Input identity, text, durations, known language and supported metadata.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: On Windows x64 a developer follows the sample instructions and obtains matching Persian transcripts for at least two distinct WAV files with exactly one model load and one final release.
- **SC-002**: One file and its equivalent sample input yield the same expected spoken words without network access.
- **SC-003**: All invalid-input cases produce actionable failures and a subsequent valid request succeeds.
- **SC-004**: The configured concurrency limit is respected throughout an overlapping run. No call uses released resources and the UI processes input during inference.
- **SC-005**: A short WAV and a one-hour WAV run on the same engine with one model load. Peak buffered audio stays within the documented bound for both. Reference utterances spanning chunk boundaries appear in order without omissions or duplication. Cancellation between chunks stops further input and releases per-request resources.

## Assumptions

- Requires [001](../001-upstream-api-audit/spec.md) and [002](../002-windows-native-inference/spec.md). This is the first milestone gate.
- Start with a complete local Persian asset set. Pack discovery and switching follow in 004. Streaming and optional VAD follow in 005. The first-milestone sample stays independent of the standalone CLI in 008. Assembly embedding is evaluated in 007.
- [Constitution](../../.specify/memory/constitution.md) principles I, II, III, IV, V apply. Acceptance requires the evidence in the measurable outcomes above.
