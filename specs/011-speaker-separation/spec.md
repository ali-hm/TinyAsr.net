# Feature Specification: Overlapping speaker separation

**Feature Branch**: `main`

**Created**: 2027-01-01

**Status**: Implemented and verified

**Input**: User description: "Separate overlapping speech into usable audio tracks and test real meetings and the bilingual interview offline."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Separate voices (Priority: P1)

As a meeting reviewer, I need two distinct audio streams for overlapping speech.

**Why this priority**: Mixed voices obscure words.

**Independent Test**: Separate an overlapping two-voice recording into two local WAV files.

**Acceptance Scenarios**:

1. Given a supported mixture, when separation runs, then it emits two synchronized mono streams with the original duration.
2. Given a longer recording, when overlapping blocks are joined, then the output order is aligned where evidence permits.

---

### User Story 2 - Review meeting overlaps (Priority: P2)

As a reviewer, I want to inspect simultaneous turns and optionally transcribe their audio.

**Why this priority**: Speaker labels alone cannot recover overlapping words.

**Independent Test**: Use the AMI meeting annotations and the bilingual interview.

**Acceptance Scenarios**:

1. Given overlapping intervals, when separation runs, then the results preserve source time and indicate the number of sources processed.
2. Given more voices than the supported limit, when processing runs, then the limitation is reported.

---

### User Story 3 - Verify quality and safety (Priority: P3)

As an integrator, I need verifiable quality and predictable resource use.

**Why this priority**: A successful file write alone cannot establish separation quality.

**Independent Test**: Measure a known two-source mixture and test interruption.

**Acceptance Scenarios**:

1. Given labeled source signals, when evaluating separated audio, then match the outputs to sources and report signal improvement relative to the mixture.
2. Given cancellation or invalid input, when processing stops, then incomplete outputs are not presented as complete.

### Edge Cases

- A single voice, silence, unmatched channel order, clipped input and more than two simultaneous voices need explicit treatment.
- Track numbers are local to the separated interval. Avoid inferring identity from the output index.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Provide opt-in offline two-source speech separation through SDK and CLI on supported PCM recordings. Use separate, verified assets and explicit acquisition.
- **FR-002**: Produce synchronized mono PCM WAV files, preserve time offsets and handle the final partial block. Use bounded audio buffers and deterministic cleanup.
- **FR-003**: Maintain output order across adjacent blocks when supported by overlap evidence. Report ambiguity where alignment is unreliable.
- **FR-004**: Support selected meeting overlap intervals and optional transcription with the existing TinyASR engine. Keep explicit-language and automatic workflows available.
- **FR-005**: Measure scale-invariant signal-to-distortion ratio against real speech sources in controlled mixtures. Report per-source and mean improvement over the mixture.
- **FR-006**: Test real AMI overlap and the Persian–English interview. Describe evidence limits where isolated reference audio is unavailable. Verify cancellation, model integrity and failed output cleanup.

### Key Entities *(include if feature involves data)*

- Separated pair — Two aligned audio streams, source interval and limitations.
- Separation evaluation — Source assignment, reference quality, timing, resource use and measured improvement.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A known two-source mixture produces two synchronized files and a measured improvement over the mixture for at least one verified overlapping example.
- **SC-002**: Verify every reported interval has the original time range and both files have the expected frame count, including the last partial block.
- **SC-003**: Run real overlapping AMI speech and the interview. Report observed output, unsupported cases and whether clean references exist.
- **SC-004**: Verify offline execution, no partial success on failure and bounded processing on longer recordings.

## Assumptions

- Build on [speaker diarization](../010-speaker-diarization/spec.md). Separate only two sources at a time. Full-room speaker isolation and identity across recordings are outside scope.
- The [speech fixtures](../../tests/fixtures/speech/README.md) provide the evaluation sources.
- [Constitution](../../.specify/memory/constitution.md) principles I–V apply. Verify the stated outcomes with real assets and retain the evidence.
