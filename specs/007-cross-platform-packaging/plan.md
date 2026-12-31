# Implementation Plan: Cross-platform builds and NuGet distribution

**Feature** `007-cross-platform-packaging` · **Date** 2027-01-01 · [Spec](spec.md)

## Summary

Package audited native libraries by RID. Support verified Windows assembly embedding and guarded updates.

## Technical Context

C# and .NET 10, Rust 1.101.0, PowerShell 7, Bash and Python for developer verification. Test Windows x64 and Linux x64 in Ubuntu WSL2. macOS requires a separate host.

## Constitution Check

Pass. Keep models separate from distribution. Use only audited TinyASR source and verify true recognition on every advertised platform. Preserve the C ABI, explicit overrides and offline execution.

## Project Structure

### Documentation (this feature)

[Research](research.md) · [Data model](data-model.md) · [Contract](contracts/behavior.md) · [Quickstart](quickstart.md) · [Tasks](tasks.md)

### Source Code (repository root)

```text
src/TinyAsr.NET/Native/
scripts/build-native.ps1
scripts/build-native.sh
scripts/package.ps1
runtimes/<rid>/native/
tests/native/smoke.py
tests/packaging/
```

**Structure decision** Use the current resolver and verified build scripts. Keep the optional embedded profile separate from NuGet.

## Complexity Tracking

No constitution exceptions.
