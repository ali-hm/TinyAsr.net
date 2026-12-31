# Feature Specification: Integration validation and CPU benchmarks

**Feature Branch**: `main` (specification draft)

**Created**: 2026-12-31

**Status**: Draft

**Input**: User description: "Establish repeatable evidence for correctness, resource safety and CPU performance on representative Persian audio."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Verify real recognition (Priority: P1)

As a maintainer, I need to distinguish genuine native inference from isolated tests.

**Why this priority**: The release depends on real recognition evidence.

**Independent Test**: Run the integration suite with a real model, then repeat with the model unavailable.

**Acceptance Scenarios**:

1. **Given** a valid native library and licensed Persian fixtures, **When** the suite runs, **Then** the report identifies real transcripts, model reuse and cleanup.
2. **Given** an unavailable prerequisite, **When** the suite evaluates the affected cases, **Then** each skipped case names its missing prerequisite and remains outstanding.

---

### User Story 2 - Exercise lifecycle failures (Priority: P2)

As a host developer, I need evidence that repeated and concurrent requests preserve engine state.

**Why this priority**: Lifecycle failures threaten application stability.

**Independent Test**: Repeat overlapping transcriptions and race disposal with active work.

**Acceptance Scenarios**:

1. **Given** a bounded engine under load, **When** requests overlap and shutdown starts, **Then** the results follow the documented lifecycle with no stale access or leaked handles.
2. **Given** a one-hour WAV, **When** the tester compares it with a short recording and cancels a separate run, **Then** the report shows bounded audio buffers, boundary continuity and cleanup.

---

### User Story 3 - Measure performance (Priority: P3)

As an operator, I need reproducible CPU measurements to choose thread settings.

**Why this priority**: Repeatable measurements support informed tuning.

**Independent Test**: Repeat the same corpus and settings on the reference machine.

**Acceptance Scenarios**:

1. **Given** a recorded hardware and model configuration, **When** the benchmark completes, **Then** the report distinguishes initialization, first use and repeat use and gives resource measurements.
2. **Given** matched native and SDK configurations, **When** the operator changes request concurrency at a fixed thread count, **Then** the report separates queue time, inference time and allocation costs.
3. **Given** a licensed corpus with reference text, **When** the reviewer scores the transcripts, **Then** the report shows raw and normalized error rates by category.

### Edge Cases

- A skipped real test leaves the corresponding gate open. A passing mock cannot replace it.
- Zero-duration audio cannot produce a meaningful real-time factor. Exclude it from timing and report the input failure.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Cover configuration, file validation, model resolution, conversion, error translation and lifecycle with unit tests. Keep simulated results distinct from real inference.
- **FR-002**: Exercise native loading, Persian initialization, short Persian WAV recognition, repeated calls, disposal, invalid audio, missing models, concurrent calls and cancellation. Include supported pack switching, streaming and VAD.
- **FR-003**: Use representative Persian samples with documented expected content. Record output, load counts and resource release. Test independent engines only when verified safe.
- **FR-004**: Benchmark CPU-only execution on Windows 11 x64 with an Intel Core i7-4790, 24 GB RAM and integrated graphics. Identify substitute hardware and verify SIMD compatibility.
- **FR-005**: Record build, model, corpus, audio duration, thread count, initialization, first and repeated latency, real-time factor, peak memory and CPU utilization. Define real-time factor as processing time divided by audio duration.
- **FR-006**: Report pass, fail and skip reasons separately. Reproduce and correct memory, concurrency and correctness defects before acceptance. Support comparisons with matched workloads and settings.
- **FR-007**: Verify explicit Persian setup, optional language selection, shared-pack reuse and offline execution. For every advertised language in the initial five, compare recognition against a known utterance in that language.
- **FR-008**: Use a small licensed Persian corpus with reference transcripts covering formal and conversational speech, noise, numbers, names and Persian mixed with English. Record provenance, permissions and fixture versions. Report word and character error rates for raw and normalized text by category and overall. Document normalization, including half-spaces, and retain original output. Set regression thresholds after measuring the baseline.
- **FR-009**: Compare a short recording with a one-hour WAV on the same engine. Record peak process memory, audio buffer high-water marks and retained transcript size separately. Check known utterances crossing chunk boundaries and cancel a separate run between chunks. Verify cleanup and subsequent engine reuse.
- **FR-010**: Compare direct native and SDK runs using identical audio, model, native build, hardware, recognition settings and thread count. Measure latency, peak memory and allocations for both paths, separating managed allocations. Record warm-up, repetitions and measurement methods. Test one and two simultaneous requests at fixed thread counts within verified safety limits. Report queue time separately from inference and disclose serialization.

### Key Entities *(include if feature involves data)*

- Validation run — Environment, fixture, expected result, observed result and status.
- Benchmark record — Workload, hardware, settings, timings and resource measurements.
- Accuracy baseline — Corpus version, reference transcripts, scoring rules and error rates.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Every required test category has an explicit result and zero required native checks are skipped for release acceptance.
- **SC-002**: At least two distinct Persian files complete with one model load and matching expected words. All acquired handles are released after repeated and overlapping runs.
- **SC-003**: Each reported configuration includes all six required measurements and enough information for a second operator to repeat the run.
- **SC-004**: Every performance comparison identifies a matched baseline and any changed variable.
- **SC-005**: Each advertised language among Persian, English, German, Arabic and Italian has a recorded real transcript and a verified pack identity. No model is downloaded during recognition.
- **SC-006**: Every corpus category has a reference and measured word and character error rates for both scoring modes. The baseline records the corpus, model, scoring rules and results before regression limits are set.
- **SC-007**: The short and one-hour runs stay within the same documented audio buffer bound. Every boundary reference appears once in order. A cancelled run stops consuming chunks, releases request resources and permits another transcription.
- **SC-008**: Each tested thread setting has matched native and SDK results for one and two submitted requests, including latency, peak memory, allocation counts and bytes, and observed concurrency. Report any safety restriction or unavailable measurement as a blocker.

## Assumptions

- Requires [003](../003-managed-file-transcription/spec.md), [004](../004-model-pack-management/spec.md) and the capability decisions in [005](../005-streaming-voice-activity/spec.md).
- No minimum speed or accuracy threshold was supplied. Use the first measured baseline to propose regression limits for approval.
- [Constitution](../../.specify/memory/constitution.md) principles II, III, IV, V apply. Acceptance requires the evidence in the measurable outcomes above.
