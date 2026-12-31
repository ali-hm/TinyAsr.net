# Implementation Plan: Standalone CLI, SDK samples and deployment guides

**Feature** `008-samples-and-documentation` · **Date** 2027-01-01 · [Spec](spec.md)

## Summary

Deliver independent executable projects, explicit model setup, real recognition examples and tested guides.

## Technical Context

Use .NET 10, TinyAsr.NET, System.Text.Json and the existing model catalog. Verify Windows and Linux by running the published CLI with real recordings.

## Constitution Check

Pass. The CLI and samples use only public TinyAsr.NET inference. Downloads occur only in explicit setup. Retain the actual recognition output and report limitations.

## Project Structure

### Documentation (this feature)

[Research](research.md) · [Data model](data-model.md) · [Contract](contracts/behavior.md) · [Quickstart](quickstart.md) · [Tasks](tasks.md)

### Source Code (repository root)

```text
src/TinyAsr.Cli/
samples/ConsoleDemo/
samples/StreamingDemo/
README.md
Docs/
```

**Structure decision** Compile the common commands into both executables. Keep model installation in the CLI and the streaming demonstration independent.

## Complexity Tracking

No constitution exceptions.
