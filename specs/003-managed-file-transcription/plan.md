# Implementation Plan: Reusable C# transcription engine

**Feature** `003-managed-file-transcription` · **Date** 2026-12-31 · [Spec](spec.md)

## Summary

Build the .NET 10 SDK around the verified TinyASR DLL. Demonstrate two Persian files on one model and preserve timing, ownership and bounded audio processing.

## Technical Context

- **Language** C# on .NET 10 with nullable references and checked native boundaries.
- **Dependencies** .NET SDK, API 10 native library and the local recognizer and VAD.
- **Storage** Local PCM WAV files, bounded per-request buffers and ordered timed words.
- **Testing** Offline executable unit and integration suites, plus a console consumer.
- **Platform** Windows 11 x64 first. Use the existing runtime asset.
- **Constraints** CPU only. No download during initialization. Keep models separate from NuGet.
- **Scope** File and memory recognition. Model switching and live events follow in 004 and 005.

## Constitution Check

Principles I–V apply. Check [audit](../../Docs/UPSTREAM_API_AUDIT.md) signatures and the
[verified native fixture](../002-windows-native-inference/verification.md). Retain the
parent through child cleanup, copy borrowed replies and measure real Persian output.
The one-hour test must verify continuity, buffer bounds and cancellation.

## Project Structure

### Documentation (this feature)

[Research](research.md) · [Data model](data-model.md) · [Contract](contracts/behavior.md) · [Quickstart](quickstart.md) · [Tasks](tasks.md)

### Source Code (repository root)

```text
TinyAsr.NET.sln
Directory.Build.props
global.json
src/TinyAsr.NET/
samples/ConsoleDemo/
tests/TinyAsr.Tests/
tests/TinyAsr.IntegrationTests/
```

**Structure decision** Separate the reusable API, sample and tests. Keep native details internal.

## Complexity Tracking

No constitution exceptions.
