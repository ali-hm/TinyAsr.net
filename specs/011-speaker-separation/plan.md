# Implementation Plan: Overlapping speaker separation

**Feature** `011-speaker-separation` · **Date** 2027-01-01 · [Spec](spec.md)

## Summary

Add two-source offline separation with synchronized WAV output, optional TinyASR transcription and measured quality.

## Technical Context

Use the existing speaker companion and CPU ONNX Runtime. Verify the pinned Conv-TasNet export at 16 kHz. Keep separation assets separate from recognition models.

## Constitution Check

Pass. Speaker separation produces audio only. TinyASR handles recognition and TinyLID handles optional language decisions. Verify the model, use bounded audio and release all native resources.

## Project Structure

### Documentation (this feature)

[Research](research.md) · [Data model](data-model.md) · [Contract](contracts/behavior.md) · [Quickstart](quickstart.md) · [Tasks](tasks.md)

### Source Code (repository root)

```text
src/TinyAsr.Speakers/
src/TinyAsr.Cli/
models/speakers/
scripts/download-speakers.ps1
tests/TinyAsr.IntegrationTests/
Docs/
```

**Structure decision** Extend the companion assembly and CLI. Use the existing audio reader and model verification path.

## Complexity Tracking

No constitution exceptions.
