# Feature Specification: Standalone CLI, SDK samples and deployment guides

**Feature Branch**: `main` (specification draft)

**Created**: 2026-12-31

**Status**: Draft

**Input**: User description: "Provide a standalone speech-to-text CLI powered by the SDK, independent examples and tested deployment guides."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Run a Persian transcription (Priority: P1)

As a new SDK user, I want to follow a short guide and obtain Persian text from my recording.

**Why this priority**: The first successful transcript verifies the setup.

**Independent Test**: Follow the installation and model setup guide on a clean machine.

**Acceptance Scenarios**:

1. **Given** a compatible local pack and WAV file, **When** the user runs the CLI transcription command, **Then** the CLI prints recognized text and reports errors clearly.
2. **Given** an unavailable model or unsupported recording, **When** the user runs the same command, **Then** the CLI returns a failure status and actionable guidance.

---

### User Story 2 - Automate model and benchmark checks (Priority: P2)

As an operator, I need readable output and structured results for automation.

**Why this priority**: Structured output supports repeatable checks.

**Independent Test**: Run all three commands with and without JSON output.

**Acceptance Scenarios**:

1. **Given** a local model collection and a representative recording, **When** the operator lists models and benchmarks recognition, **Then** the output identifies available packs and measured performance.
2. **Given** an empty model directory, **When** the operator explicitly requests a language download, **Then** the CLI reports the selected pack and validates the installed copy. Listing alone stays offline.

---

### User Story 3 - Deploy and troubleshoot (Priority: P3)

As a developer, I need platform-specific instructions and accurate capability examples.

**Why this priority**: Deployment guidance makes platform differences visible.

**Independent Test**: Reproduce a deployment and diagnose a missing dependency using the guide.

**Acceptance Scenarios**:

1. **Given** a supported platform and its documented prerequisites, **When** the developer follows the guide, **Then** the sample runs and the guide explains supported options and limitations.
2. **Given** an interrupted model update, **When** the operator follows the recovery guide, **Then** the previous verified installation remains usable.

### Edge Cases

- Invalid command arguments, missing files and unavailable languages must produce actionable failures. JSON output must preserve Persian text.
- When streaming is unavailable, the guide states the limitation and the sample set omits the unsupported workflow.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Provide a separate `TinyAsr.Cli` project that references TinyAsr.NET as its sole speech engine. Build and publish the CLI independently of the samples. Support `transcribe`, `benchmark` and `models` with explicit model, language and input options where applicable.
- **FR-002**: Support optional JSON for all CLI commands, including model acquisition. Keep structured output parseable, separate diagnostics and return meaningful failure status.
- **FR-003**: Use the public SDK for all recognition. Demonstrate reusable engines, deterministic cleanup and asynchronous calls. Provide a streaming consumer only for verified support.
- **FR-004**: Document installation, solution and native builds, model acquisition and licenses, Persian and multilingual usage, audio constraints, CPU tuning, benchmarks, packaging, deployment and troubleshooting.
- **FR-005**: Cover Windows, Linux and macOS with the verified platform matrix. Explain runtime dependencies, model locations, supported publishing modes, limitations and unsupported capabilities.
- **FR-006**: Publish exact tested commands and expected outcomes. Keep architecture, model management, native ownership and deployment guides consistent with the audit and observed behavior.
- **FR-007**: Provide explicit model setup and language selection through the CLI using the same acquisition rules as 004. List installed packs offline and explain how to install missing packs. Never initiate downloads from transcription or benchmarking.
- **FR-008**: Keep the original console demo as a runnable SDK example with its three commands. Document CLI installation, native distribution choices, Persian setup and the optional English, German, Arabic and Italian downloads.
- **FR-009**: Document the complete Persian setup, required versus optional VAD assets, integrity checks and recovery from interrupted updates. Explain supported recording limits, original Persian text preservation and how streaming clients reconcile provisional, committed and replacement text. Publish the accuracy methodology and native versus SDK benchmark conditions.

### Key Entities *(include if feature involves data)*

- Sample invocation — Command, options, output format and exit status.
- Guide example — Prerequisites, tested command, platform and verified result.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: All three core CLI commands succeed on valid fixtures in text and JSON modes. All three JSON results parse and preserve the corresponding values.
- **SC-002**: A new user follows the guide and transcribes a Persian recording offline on each advertised target without undocumented setup.
- **SC-003**: Every published command has a recorded successful run for its stated environment. Every documented failure example identifies a recovery step.
- **SC-004**: Every supported streaming workflow has a runnable example. If streaming is unavailable, the guide records the verified limitation.
- **SC-005**: The CLI builds and runs without the sample projects. Its transcript matches the SDK result for the same recording and settings. The standalone sample still runs without the CLI.
- **SC-006**: Explicit setup installs the selected pack. A later offline transcription succeeds and a missing pack yields a nonzero exit status without downloading anything.
- **SC-007**: A clean setup installs the complete verified asset set and completes offline recognition. The guides reproduce the supported streaming replay and explain how to interpret the Persian quality and comparative performance reports.

## Assumptions

- Requires the sample in [003](../003-managed-file-transcription/spec.md), model management in [004](../004-model-pack-management/spec.md), the capability decisions in [005](../005-streaming-voice-activity/spec.md), measurements in [006](../006-integration-cpu-benchmarks/spec.md) and deployment evidence in [007](../007-cross-platform-packaging/spec.md).
- Examples use verified local paths supplied by the operator. No sample filename implies an official download name.
- [Constitution](../../.specify/memory/constitution.md) principles I, III, IV, V apply. Acceptance requires the evidence in the measurable outcomes above.
