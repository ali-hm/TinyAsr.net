# Feature Specification: Automatic spoken language detection

**Feature Branch**: `main` (specification draft)

**Created**: 2027-01-01

**Status**: Draft

**Input**: User description: "Add TinyLID support for automatic language selection and multilingual recordings."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Select a language automatically (Priority: P1)

As an application developer, I want to identify the spoken language of a recording
and select an installed recognizer without asking the user for a language code.

**Why this priority**: A recording can arrive without reliable language metadata.

**Independent Test**: Detect the language of labeled speech clips with the detector
and the five installed packs while offline.

**Acceptance Scenarios**:

1. **Given** a supported single-language recording, **When** automatic detection is requested, **Then** the result identifies a language, a confidence score and the matching pack.
2. **Given** an explicit language choice, **When** the user transcribes a file, **Then** the SDK uses that language without loading the detector.

---

### User Story 2 - Transcribe language changes (Priority: P2)

As a meeting organizer, I want to read a transcript in chronological order when
successive speakers use different languages.

**Why this priority**: One language selection for an entire meeting can lose later speech.

**Independent Test**: Play a labeled recording containing alternating Persian and
English turns and compare the output with the known time ranges.

**Acceptance Scenarios**:

1. **Given** distinct speech turns in two supported languages, **When** segmented detection runs, **Then** each recognized turn carries its language and original timestamps.
2. **Given** an overlapping or ambiguous passage, **When** the detector cannot make a confident selection, **Then** the result marks the passage as uncertain and preserves its time range.

---

### User Story 3 - Handle unavailable or unclear speech (Priority: P3)

As a developer, I need a clear outcome for silence, an unsupported language or
a missing detector so that I can offer a manual choice.

**Why this priority**: A guessed language can produce misleading text.

**Independent Test**: Run silence, an unsupported language, low-confidence speech
and a missing detector through the same workflow.

**Acceptance Scenarios**:

1. **Given** an unavailable detector, **When** automatic recognition is requested, **Then** the user receives setup guidance and explicit recognition remains usable.
2. **Given** no speech or a result below the selected confidence threshold, **When** detection finishes, **Then** the SDK reports the appropriate status without guessing a language.

### Edge Cases

- A speaker can change language without a pause. Report uncertainty when the evidence is insufficient.
- Overlapping voices may share a time range. Avoid assigning speaker identities.
- Preserve offsets across silence and chunk boundaries. Reject malformed audio and unsupported thresholds.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Use TinyLID for opt-in offline language identification. Verify its native contract and model revision, license, checksum and compatibility before implementation. Provide explicit acquisition and deterministic disposal of the detector and required VAD.
- **FR-002**: Expose detection for prepared samples and supported WAV files. Return the selected language, confidence, analyzed duration and a no-speech or uncertain outcome when applicable. Document the first 30 seconds of speech limit for a single decision.
- **FR-003**: Use the installed language inventory to resolve a verified pack. Distinguish an unavailable language from insufficient evidence. Never silently substitute a fallback language or download assets during recognition.
- **FR-004**: Offer separate single-language and segmented modes. In segmented mode, preserve original time offsets, detect successive speech intervals and route each supported interval to a reusable engine for its language.
- **FR-005**: Preserve chronological order, punctuation and original Persian spelling. Report unsupported and uncertain intervals with their time ranges. Document the limits of overlap and within-turn language changes. Speaker identification is outside scope.
- **FR-006**: Support bounded audio processing, cancellation and safe disposal during concurrent detection. Reuse the detector across requests. Keep explicit-language recognition available without detector assets.
- **FR-007**: Provide examples and CLI access to opt-in detection and mixed-language transcription. Document confidence interpretation and test against licensed reference recordings.

- **FR-008**: Expose fixed windows of 1–60 whole seconds in SDK and CLI. Default to eight seconds for segmented recognition.
- **FR-009**: Offer adaptive intervals starting at eight seconds. Extend only uncertain decisions by five seconds at a time, clamping at 40 seconds by default or 60 seconds on request. Begin a new interval at the previous end.
- **FR-010**: Apply the native 30-second prediction limit to each speech block. Preserve all speech in longer intervals. Reject incompatible window settings before loading assets.

### Key Entities *(include if feature involves data)*

- Language decision — Language, confidence, speech duration and status.
- Speech interval — Original start and end, decision and associated transcript.
- Detector assets — Verified revision, digest, VAD and compatible language inventory.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: All five requested languages have a recorded detection result, confidence and measured correctness against labeled speech. Report errors per language.
- **SC-002**: A labeled Persian–English recording produces ordered, time-aligned language decisions and transcripts for both turns. The report identifies any missed or incorrectly labeled intervals.
- **SC-003**: Silence, unavailable packs, low confidence and missing assets each return an explicit outcome with zero silent fallback selections.
- **SC-004**: Two parallel detections and a cancelled run complete with balanced native resource counts. Explicit-language transcription succeeds without a detector.
- **SC-005**: An offline run with local assets makes zero network requests. Detection and recognition preserve the documented audio buffer limit on long files.

- **SC-006**: The full English meeting produces 43 contiguous 30-second intervals including the final partial window. Adaptive retries respect both caps, preserve original offsets, and stop at EOF.

## Assumptions

- Requires the [native audit](../001-upstream-api-audit/spec.md), [engine](../003-managed-file-transcription/spec.md), [model management](../004-model-pack-management/spec.md), [streaming](../005-streaming-voice-activity/spec.md), [speech fixtures](../006-integration-cpu-benchmarks/spec.md) and [CLI](../008-samples-and-documentation/spec.md).
- The [pinned detector header](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/include/tinylid.h) describes one decision per call. The SDK must preserve source offsets across segmentation.
- Set confidence defaults from measured evidence. Keep user-supplied language selection as the default workflow.
- [Constitution](../../.specify/memory/constitution.md) principles I–V apply. Acceptance requires the evidence above.
