# Feature Specification: Meeting transcript

**Feature Branch**: `main`

**Created**: 2027-01-01

**Status**: Implemented and verified

**Input**: Combine diarization, separation and TinyLID into a single transcript with speaker names, language and timestamps for each turn. Test both recordings.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Read a meeting (Priority: P1)

A reviewer needs one chronological transcript with a speaker, language, start, end and text for every turn. A caller can supply display names keyed by recording-local labels. With no supplied names the transcript uses the labels.

**Independent Test** Run the full AMI meeting with four names and check the introductions against the reference.

**Acceptance Scenarios**

1. Given overlapping turns, both appear on the recording clock, including timed words.
2. Given partial names, unmapped turns keep their speaker labels.

### User Story 2 - Review simultaneous voices (Priority: P2)

A reviewer needs to distinguish speakers in an overlap and see when attribution is uncertain.

**Independent Test** Verify the two voices at 553.78–558.06 seconds in the AMI recording.

**Acceptance Scenarios**

1. Given a reliable local match, the transcript uses the separated voice for that speaker's overlap.
2. Given weak evidence, retain the turn and flag the mixed audio.

### User Story 3 - Follow language changes (Priority: P3)

A bilingual reader needs the language of each turn and the original script of its words.

**Independent Test** Transcribe the full Persian–English interview with both names.

**Acceptance Scenarios**

1. Given a supported language, show its code and the recognized text.
2. Given no speech, an uncertain language or a missing pack, show the status. A known language supplied by the caller may guide recognition with its provenance retained.

### Edge Cases

Silence returns no turns. Ties use deterministic speaker order. Long turns may be split at 30 seconds. Separating more than two simultaneous voices is unsupported. Cancellation must release resources.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001** Provide a reusable offline meeting workflow through the SDK and CLI.
- **FR-002** Preserve all diarized turns, including unresolved ones, and report names, labels, language decisions and timestamps.
- **FR-003** Apply two-source separation locally and match estimates to the voices. Flag mixed audio where a reliable assignment is unavailable.
- **FR-004** Detect language per turn and distinguish caller-provided language from detected language.
- **FR-005** Return a readable transcript and a structured representation. Validate input, reuse models and support cancellation.

### Key Entities *(include if feature involves data)*

- Meeting transcript — an ordered set of turns on one recording clock.
- Turn — speaker label, display name, time range, language evidence, audio source and recognized words.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001** Both real recordings yield a transcript. All turns and word times are ordered and within the recording.
- **SC-002** Four named speakers appear on AMI and two on the interview. Check the names using the supplied sources.
- **SC-003** Both Persian and English are recognized in the interview. Report uncertain decisions and unsupported languages.
- **SC-004** Demonstrate real overlap separation and report ambiguous cases. Verify no speaker identity is derived solely from track order.

## Assumptions

Names come from the caller. The test maps use introductions and source credits. Language detection applies to a turn or its bounded piece. The [constitution](../../.specify/memory/constitution.md) and [speaker](../010-speaker-diarization/spec.md) and [separation](../011-speaker-separation/spec.md) specifications govern the workflow.
