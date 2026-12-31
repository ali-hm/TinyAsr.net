# Feature Specification: Cross-platform builds and NuGet distribution

**Feature Branch**: `main` (specification draft)

**Created**: 2026-12-31

**Status**: Draft

**Input**: User description: "Ship a CPU-only SDK with verified native assets for each supported target and separately deployed models."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Install the SDK (Priority: P1)

As a .NET developer, I need a package that resolves the correct native library on my machine.

**Why this priority**: Native loading is essential for every consumer.

**Independent Test**: Install the package in a clean consumer project and run a local transcription.

**Acceptance Scenarios**:

1. **Given** a supported machine and a separately installed Persian pack, **When** the developer runs the consumer offline, **Then** the correct native library loads and the expected words are returned.
2. **Given** an incompatible architecture or missing dependency, **When** the developer starts the consumer, **Then** the diagnostic identifies the missing or incompatible component.
3. **Given** a verified embedded Windows build and no adjacent TinyASR DLL, **When** the consumer starts offline, **Then** the engine loads the original DLL from the SDK assembly and transcribes the recording.

---

### User Story 2 - Publish a consumer (Priority: P2)

As a deployer, I need to choose a verified publishing mode.

**Why this priority**: Publication changes where dependencies are resolved.

**Independent Test**: Publish and run a clean consumer in every advertised mode.

**Acceptance Scenarios**:

1. **Given** a supported target, **When** the deployer follows the instructions, **Then** the published app works with the documented runtime prerequisites.
2. **Given** a target where embedding fails feasibility checks, **When** the deployer uses the packaged native assets, **Then** the loader selects the correct library without manual copying.

---

### User Story 3 - Rebuild native assets (Priority: P3)

As a release engineer, I need to reproduce the package from verified source revisions.

**Why this priority**: Repeatable builds let maintainers reproduce releases.

**Independent Test**: Build each supported target and inspect the resulting package.

**Acceptance Scenarios**:

1. **Given** the documented toolchain and pinned sources, **When** the release engineer runs the build and packaging scripts, **Then** each advertised target has the correct shared library and dependencies.

### Edge Cases

- Missing native dependencies, conflicting overrides and architecture mismatches require actionable diagnostics.
- A successful cross-build alone cannot establish runtime compatibility. A missing test host leaves that combination unverified.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Target .NET 10 initially. Provide reproducible PowerShell and shell native builds using audited flags and toolchains for Windows x64, Linux x64 and macOS ARM64. Include macOS x64 only where upstream and dependencies permit it.
- **FR-002**: Verify actual output names, architecture, exports and runtime dependencies. Include or document required runtime libraries, including Windows dependencies.
- **FR-003**: Provide a NuGet packaging script and place verified native assets in the corresponding runtime-specific native directories. Support automatic resolution and the documented optional override.
- **FR-004**: Test framework-dependent and self-contained deployments on each advertised target. Verify single-file publishing before claiming compatibility and document any extraction requirements.
- **FR-005**: Keep models separate. End users must run offline without Python, Rust, a GPU or a native build toolchain. Document package and model prerequisites separately.
- **FR-006**: Record a platform and publishing matrix with build, load and real Persian transcription evidence. Identify unavailable targets and all unverified combinations.
- **FR-007**: Evaluate embedding the original Windows x64 DLL built in 002 as a resource in the C# SDK assembly. Prefer embedding when redistribution, architecture selection, dependency loading and supported publishing modes pass verification. Include any required adapter and document the linkage. Record a concrete blocker if embedding is infeasible.
- **FR-008**: Verify the embedded binary against the original build digest. If extraction is necessary, use a protected location, validate the extracted file before loading and handle concurrent launches, upgrades and incomplete files safely. Document extraction and cleanup behavior.
- **FR-009**: Retain runtime-specific native assets for unsupported embedding cases and the standard NuGet distribution. Document which mode is selected, how an explicit override takes precedence and how failures are reported. Do not silently load an unverified replacement.
- **FR-010**: Extend the update tool to check the engine revision and rebuild from an explicitly approved and audited revision. Stage the binary, verify the ABI, dependencies and real Persian smoke test, then activate it. Keep the previous binary if any check fails.

### Key Entities *(include if feature involves data)*

- Runtime asset — Target, shared library, dependencies and build provenance.
- Deployment record — Platform, publishing mode, prerequisites and observed result.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Every advertised platform has a successful clean build, native load and real offline Persian transcript on its target architecture.
- **SC-002**: Both required publishing modes work per advertised target. Every single-file claim has a corresponding successful run.
- **SC-003**: Package inspection finds zero model binaries and exactly the required native assets per advertised target.
- **SC-004**: A clean end-user environment without Python, Rust or a GPU completes the documented setup and transcription.
- **SC-005**: The Windows embedding decision includes a recorded feasibility result. If viable, two concurrent offline launches without a sidecar TinyASR DLL load the verified build and produce the expected Persian text. Otherwise the verified native package works and the blocker is documented.
- **SC-006**: A damaged extracted copy is rejected or safely replaced before use. An explicit valid override selects the documented library and an invalid override reports a failure.
- **SC-007**: A revision check leaves the installed DLL unchanged. An audited rebuild passes all native checks. A failed or unaudited candidate leaves the previous DLL digest intact.

## Assumptions

- Requires [001](../001-upstream-api-audit/spec.md) and the validated SDK from [006](../006-integration-cpu-benchmarks/spec.md).
- Target names identify intended coverage. Upstream support and real execution determine the published matrix.
- The embedded profile is a separate distribution option. Standard NuGet assets remain available under the constitution. Assembly embedding and single-file application publishing are tested independently.
- [Constitution](../../.specify/memory/constitution.md) principles I, II, III, V apply. Acceptance requires the evidence in the measurable outcomes above.
