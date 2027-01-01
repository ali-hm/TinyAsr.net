# Implementation Plan: Meeting transcript

**Feature** `012-meeting-transcript` · **Date** 2027-01-01 · [Spec](spec.md)

## Summary

Extend the speaker companion with a single ordered meeting transcript.

## Technical Context

.NET 10, existing CPU ONNX models, TinyLID and native TinyASR. Reuse the
speaker pipeline. Resolve overlap locally with recording-specific profiles.
Use bounded audio windows and keep the original timestamps.

## Constitution Check

Principles I–V apply. Preserve the audited speech engine, verified models,
bounded buffers, serialized calls, deterministic disposal and real offline tests.

## Project Structure

### Documentation (this feature)

[Research](research.md) · [Data model](data-model.md) · [Contract](contracts/behavior.md) · [Quickstart](quickstart.md) · [Tasks](tasks.md)

### Source Code (repository root)

Extend src/TinyAsr.Speakers, src/TinyAsr.Cli and tests/TinyAsr.IntegrationTests.
Use the existing model manifest, fixtures and speaker session.

## Complexity Tracking

No exceptions. The workflow reuses the established native and model contracts.
