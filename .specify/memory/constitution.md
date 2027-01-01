# TinyAsr.NET Constitution

## Core Principles

### I. Verify TinyASR Before Implementation

All inference MUST use the official TinyASR implementation and model format. Substituting
another speech engine is prohibited. Before writing implementation code, inspect the
[upstream repository](https://github.com/dkaraush/tinyasr) and the
[official model repository](https://huggingface.co/TelegramMessenger/TinyASR).
Record both revisions and relevant source paths in `Docs/UPSTREAM_API_AUDIT.md`.

The audit MUST trace the C header, Rust implementation, build scripts, examples and model
documentation. It MUST establish exact signatures, calling conventions, ownership, errors,
model lifecycle, language selection, audio formats and rates, VAD, file and streaming support,
platforms, build outputs and linkage. Document limitations and justify the interop choice.
Recheck affected contracts before adopting a new upstream revision.

Identify every required asset for each recognition mode, including any mandatory VAD
model. Verify whether VAD can be disabled. Trace the meaning and ordering of provisional,
committed and replacement text before defining the streaming contract.

Use the official C API wherever sufficient. For verified gaps, expose only the required
Rust operations through a minimal `cdylib` adapter with a stable C ABI. Every P/Invoke
declaration MUST match a verified header. Invented signatures and production stubs are prohibited.

### II. Make Native Ownership Explicit

Keep managed code and native code separate. Each engine MUST own its opaque model and
context handles through `SafeHandle`. Document buffer lifetimes and every allocation and
release pair. Each adapter export MUST validate arguments and pointers, contain Rust panics,
return a status code and make diagnostic text available. Use UTF-8 with caller-owned buffers
or explicit allocation and free functions. Preserve native errors in managed exceptions.

Bound concurrent requests and serialize access per engine unless upstream guarantees safe
parallel use. Require evidence before allowing independent engines to run concurrently.
Avoid global model state unless upstream requires it. Model switching and disposal MUST
protect active calls, reject new work on disposed handles and release resources exactly once.
Cancellation MUST describe when native work can actually stop. Never release a buffer or
handle while inference can still access it.

Process long recordings in bounded chunks. Audio buffering MUST remain bounded as duration
increases. Distinguish retained transcript memory from audio buffers. Check cancellation
between chunks and verify cleanup after interruption.

### III. Persian First, Offline by Default

Persian (`fa`) MUST be the first language validated with a real model. Support other
languages through verified TinyASR packs. Validate model files, metadata and language
compatibility before inference. Document verified download URLs and licenses. Downloads
MUST be explicit in the SDK and source builds. The distributed CLI MAY acquire missing
assets when a user requests an operation that needs them. Document this behavior, keep
listing and help offline and provide an offline switch. Engine creation and transcription
MUST work offline with local assets.
Commit the owner-approved, verified model packs with their licenses and provenance.
Keep model binaries outside all NuGet packages and assemblies. Default to the models
directory under the current working directory for the SDK and CLI. Allow explicit
roots and verify downloads from pinned sources or the repository mirror.

Explicit Persian setup MUST install a complete, compatible asset set. Pin source revisions
and verify each asset against a trusted digest before activation. Failed or interrupted
updates MUST preserve the previous usable installation. Required dependencies MUST be
distinguished from optional controls. Preserve the original Persian text, including
half-spaces, independently of any normalization used for scoring.

Expose an idiomatic asynchronous C# API for engine creation, file and sample transcription,
cancellation and deterministic disposal. Keep blocking native work off the calling UI
thread. Validate options before initialization. Expose streaming, VAD, timestamps, segments
and metadata only where verified support exists. Document unsupported capabilities.

For supported streaming, define how provisional text changes, committed words accumulate
and final replacements supersede prior output. A consumer replaying the updates MUST
reconstruct the final transcript without duplication.

Start with WAV PCM. Validate encoding and sample data, reject unsupported codecs and convert
channels, sample rate and sample type to the audited native contract. FFmpeg is optional.

### IV. Measure CPU Performance

Inference MUST run on CPU without a GPU dependency. Load the model once per engine and
reuse it across requests. Bound concurrency, support verified thread settings and minimize
audio copies without compromising ownership. Verify SIMD requirements and runtime feature
detection against the target CPU.

Benchmark representative Persian audio on Windows 11 x64 with an Intel Core i7-4790,
24 GB RAM and integrated graphics. Identify any substitute hardware. Record model, build,
thread count, audio duration, initialization time, first and repeated transcription latency,
real-time factor, peak memory and CPU utilization. Performance claims MUST cite comparable
measurements and reproducible commands.

Compare direct native and SDK runs using the same audio, model, build, settings and hardware.
Report latency, peak memory and allocations for both paths, with managed allocations identified
separately. Vary request concurrency independently of native thread count. Measure one and
two simultaneous requests within verified safety limits and distinguish queue time from inference.

### V. Require Real Inference Evidence

Unit tests MUST cover configuration, file validation, model paths, audio conversion, error
translation and lifecycle. Integration tests MUST exercise native loading, Persian model
initialization, real Persian WAV transcription, repeated calls, concurrency, disposal,
invalid audio and missing models. Report skipped tests and their reasons. Mocks and skipped
tests cannot establish native inference or satisfy a release gate.

Use a licensed Persian corpus with reference transcripts covering formal and conversational
speech, noise, numbers, names and English code-switching. Report word and character error
rates for raw text and a documented normalization. Establish a baseline before approving
regression thresholds. Compare a short recording with a one-hour WAV on the same engine.
Verify memory behavior, boundary continuity and cancellation, and replay supported streaming
updates against the final result.

The first milestone requires a Windows x64 native build, successful loading from C# and
real Persian WAV transcription across multiple files with one engine and one model load.
Verify native cleanup and provide a runnable sample with reproducible build and usage
commands. Record the evidence for each condition before declaring the milestone complete.

## Platform and Distribution Constraints

- Target `net10.0` initially. Windows 11 x64 is the primary development and test platform.
  Target Linux x64 and macOS ARM64, with macOS x64 conditional on upstream support.
- Build shared libraries using verified upstream tools and flags. Verify filenames, exports,
  dependencies and loading on each advertised platform. Package native assets under
  `runtimes/<rid>/native/` for verified `win-x64`, `linux-x64`, `osx-arm64` and `osx-x64`
  targets. End users MUST be able to run the SDK without Python or Rust.
- Validate framework-dependent and self-contained deployment. Claim single-file compatibility
  only after testing it. Document native prerequisites and separate model deployment.
- Samples MUST consume the SDK. The console sample MUST support transcription, benchmarking,
  model listing and optional JSON output. Provide a streaming sample when supported.

## Development and Validation Workflow

1. **Research** — Complete the upstream audit and decide the interop boundary.
2. **Native** — Verify the Windows x64 toolchain with a minimal Rust build and execution.
   Build TinyASR, load the complete Persian asset set and verify native transcription.
3. **Managed SDK** — Implement verified bindings, ownership, the public API, WAV processing
   and error handling. Exercise the first milestone with a C# sample.
4. **Validation** — Run real integration tests and CPU benchmarks. Resolve lifecycle,
   memory and concurrency failures and repeat affected checks.
5. **Distribution** — Verify additional platforms, NuGet assets, deployment modes and samples.
   Document tested commands for installation, builds, model acquisition, transcription,
   optimization, packaging and troubleshooting. Document known limitations.

At each phase boundary, build the available solution, run relevant tests and report results,
skips and remaining work. During research, record which checks await buildable code.
A failed or missing required check leaves its milestone open.

## Governance

This constitution governs technical decisions. Follow `AGENTS.md` for repository workflow.
Each specification, plan, task list and review MUST identify applicable principles and the
evidence required for acceptance. Reviewers MUST block changes that violate these rules
until corrected or covered by an approved amendment.

Propose amendments with rationale, compatibility impact, migration steps and affected
artifacts. Obtain explicit project owner approval, record the decision in
`Docs/memory/decisions.md` and review affected specifications, plans and tests for alignment.
Preserve the original ratification date and update the amendment date on adoption.

Use semantic versioning. Increment MAJOR for incompatible removals or redefinitions,
MINOR for new principles, sections or material expansions, and PATCH for clarifications
that preserve obligations.

**Version**: 2.2.0 | **Ratified**: 2026-12-31 | **Last Amended**: 2027-01-01
