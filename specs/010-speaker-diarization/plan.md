# Implementation Plan: Offline speaker diarization

**Feature** `010-speaker-diarization` · **Date** 2027-01-01 · [Spec](spec.md)

## Summary

Produce anonymous speaker intervals, identify overlaps and optionally attach recognized text and language decisions.

## Technical Context

Optional .NET 10 speaker assembly with CPU ONNX Runtime 1.32.0. Use Pyannote segmentation and WeSpeaker embeddings verified from the release artifacts. Audio conversion, TinyLID and TinyASR use the existing SDK.

## Constitution Check

Pass. Speaker features only analyze voices. The original TinyASR engine remains the sole recognizer. Use local verified assets, bounded buffers, cancellation and scoped model ownership.

## Project Structure

### Documentation (this feature)

[Research](research.md) · [Data model](data-model.md) · [Contract](contracts/behavior.md) · [Quickstart](quickstart.md) · [Tasks](tasks.md)

### Source Code (repository root)

```text
src/TinyAsr.Speakers/
src/TinyAsr.Cli/
tests/TinyAsr.IntegrationTests/
models/speakers/
Docs/
```

**Structure decision** Keep CPU model dependencies in a companion project. Reuse SDK audio conversion, speaker turn routing and original timestamps.

## Complexity Tracking

No constitution exceptions.
