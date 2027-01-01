# Implementation Plan: TinyLID language detection and mixed-language transcription

**Feature** `009-tinylid-language-detection` · **Date** 2027-01-01 · [Spec](spec.md)

## Summary

Add opt-in offline language identification, verified detector setup and automatic routing of single recordings or successive bounded intervals.

## Technical Context

Use the existing Windows and Linux TinyASR libraries with their TinyLID exports, .NET 10, pinned tinylid.bin and Silero VAD. Verify the actual model and both native libraries.

## Constitution Check

Pass. Keep explicit-language recognition independent, reuse verified assets and engines, bound processing and disclose uncertainty. No new native adapter or alternative recognizer.

## Project Structure

### Documentation (this feature)

[Research](research.md) · [Data model](data-model.md) · [Contract](contracts/behavior.md) · [Quickstart](quickstart.md) · [Tasks](tasks.md)

### Source Code (repository root)

```text
models/manifest.json
src/TinyAsr.NET/Native/
src/TinyAsr.NET/
src/TinyAsr.Cli/
tests/TinyAsr.IntegrationTests/
Docs/
```

**Structure decision** Add detection to the SDK and CLI. Use the existing model installer, converters and engine lifecycle.

## Complexity Tracking

No constitution exceptions.


## Configurable windows

The SDK exposes a window policy for interval detection and segmented recognition.
The CLI accepts fixed or adaptive settings. Preserve the existing single-decision
API, eight-second segmented default, native VAD and offline model selection.
Use a bounded input buffer with exact source positions. Test both caps and
30-second recognition on the original AMI meeting. No constitution exceptions.
