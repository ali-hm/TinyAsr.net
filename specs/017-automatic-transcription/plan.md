# Implementation Plan: Automatic transcription

**Feature** `017-automatic-transcription` · **Date** 2027-01-01 · [Spec](spec.md)

## Summary

Reuse TinyLID's verified model selection and engine cache for recorded input.
Expose automatic speaker workflows and short CLI commands.

## Technical Context

.NET 10, TinyASR CPU inference, TinyLID, ONNX speaker models and WAV fixtures.
Verify on Windows x64, including a real bilingual interview and an English meeting.

## Constitution Check

Principles I–V apply. Preserve native ownership, bounded audio, explicit
SDK downloads and deterministic cleanup. Validate Persian first.

## Project Structure

[Research](research.md) · [Data model](data-model.md) · [Contract](contracts/behavior.md) · [Quickstart](quickstart.md) · [Tasks](tasks.md)

Update src/TinyAsr.NET, src/TinyAsr.Speakers, src/TinyAsr.Cli, consumer
and integration tests, the main README and speaker guides.

## Complexity Tracking

Reuse the existing detector, language decisions and speaker workflows.
