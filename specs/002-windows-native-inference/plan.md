# Implementation Plan: Windows native Persian inference

**Feature** `002-windows-native-inference` · **Date** 2026-12-31 · [Spec](spec.md)

## Summary

Build the pinned TinyASR source as a Windows x64 DLL and run the project's Persian
model pair with real recorded speech. Verify the DLL's exports, dependencies, transcript
and cleanup in two independent offline processes.

## Technical Context

- **Language and version** Rust 1.101.0, PowerShell 7 and Python 3.11 for the developer probe.
- **Dependencies** MSVC x64, Windows SDK, Cargo, Git and the official TinyASR C API.
- **Storage** Temporary build tree, one project DLL, two local model files and a small WAV fixture.
- **Testing** Rust linker probe, clean release build, export inspection, invalid inputs and real recognition.
- **Platform** Windows 11 x64, CPU only. Verify the actual host and use baseline runtime dispatch.
- **Project type** Native library and developer smoke test.
- **Performance** Record observed behavior. Comparative benchmarking belongs to 006.
- **Constraints** Use the original C ABI. Offline inference. No end-user Python or Rust dependency.
- **Scope** One Persian model, one VAD and prepared mono 16 kHz PCM. General decoding belongs to 003.

## Constitution Check

Principles I–V pass the design gate. The [audit](../../Docs/UPSTREAM_API_AUDIT.md)
pins the build and defines the ownership rules. The test copies borrowed output
before the next call, releases children first and never downloads assets. Real
speech, a recorded source label, a CPU-only build and observable cleanup are
required for acceptance. Verify model provenance and licenses.

## Project Structure

### Documentation (this feature)

[Research](research.md) · [Data model](data-model.md) · [Contract](contracts/native-smoke.md) · [Quickstart](quickstart.md) · [Tasks](tasks.md)

### Source Code (repository root)

```text
scripts/build-native.ps1
runtimes/win-x64/native/tinyasr.dll
tests/native/smoke.py
tests/native/fixtures/
models/fa/
```

**Structure decision** The DLL occupies the Windows runtime path planned in 007.
The smoke test is a development tool outside the SDK. Build intermediates stay
in a disposable directory. Include the native license with the distributed DLL.

## Complexity Tracking

No exceptions to the constitution are required.
