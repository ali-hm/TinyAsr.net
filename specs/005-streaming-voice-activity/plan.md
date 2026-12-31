# Implementation Plan: Streaming and voice activity

**Feature** `005-streaming-voice-activity` · **Date** 2027-01-01 · [Spec](spec.md)

## Summary

Expose real native sessions with ordered updates, timed words, explicit finish and a replayable final result.

## Technical Context

- **Runtime** .NET 10, TinyASR API 10, Windows x64.
- **Input** Mono 16 kHz float PCM with the required Silero VAD pair.
- **Output** Provisional, committed, replacement and end-of-turn events.
- **Testing** Real offline speech, silence, uneven chunks, disposal, cancellation and replay.
- **Constraints** One active operation per session. A session occupies one engine slot.

## Constitution Check

Principles I–V apply. Validate the [native contract](../../Docs/UPSTREAM_API_AUDIT.md).
Keep each model alive until the session closes. No new ASR backend or VAD toggle.

## Project Structure

### Documentation (this feature)

[Research](research.md) · [Data model](data-model.md) · [Contract](contracts/behavior.md) · [Quickstart](quickstart.md) · [Tasks](tasks.md)

### Source Code (repository root)

```text
src/TinyAsr.NET/Native/
src/TinyAsr.NET/TinyAsrEngine.cs
src/TinyAsr.NET/TinyAsrStream.cs
src/TinyAsr.NET/TinyAsrUpdate.cs
tests/TinyAsr.IntegrationTests/StreamingTests.cs
```

**Structure decision** Expose a disposable session for each stream, sharing the existing model and native lifetime rules.

## Complexity Tracking

No constitution exceptions.
