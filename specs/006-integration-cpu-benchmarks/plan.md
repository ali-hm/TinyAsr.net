# Implementation Plan: Integration validation and CPU benchmarks

**Feature** `006-integration-cpu-benchmarks` · **Date** 2027-01-01 · [Spec](spec.md)

## Summary

Run real Persian quality and lifetime tests, compare all five language packs and measure the native and SDK paths under matched CPU settings.

## Technical Context

- **Runtime** .NET 10, Windows x64, audited TinyASR API 10.
- **Fixtures** Licensed speech and timed meeting references under tests/fixtures/speech.
- **Benchmarks** Same 16 kHz samples, same 4096-sample blocks and beam, 1 and 4 threads, 1 and 2 requests.
- **Measurements** Initialization, first and repeated latency, queue time, process CPU, peak memory, RTF and allocation deltas.
- **Constraints** Keep native allocation instrumentation isolated from the deployed DLL.

## Constitution Check

Principles II–V. Use the real DLL, original Persian text, audited metadata and
local assets. Preserve evidence for the short and one-hour tests and explain
where the diagnostic allocator differs from the deployed build.

## Project Structure

### Documentation (this feature)

[Research](research.md) · [Data model](data-model.md) · [Contract](contracts/behavior.md) · [Quickstart](quickstart.md) · [Tasks](tasks.md)

### Source Code (repository root)

```text
tests/TinyAsr.IntegrationTests/
tests/TinyAsr.Tests/
tests/fixtures/speech/
tests/native/
scripts/
specs/006-integration-cpu-benchmarks/
```

**Structure decision** Keep the benchmark and scoring tools in the existing integration executable. Isolate allocation instrumentation in a test-only build.

## Complexity Tracking

No constitution exceptions.
