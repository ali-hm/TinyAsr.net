# Implementation Plan: Offline model pack management

**Feature** `004-model-pack-management` · **Date** 2026-12-31 · [Spec](spec.md)

## Summary

Discover local packs, select a language and switch models without disturbing in-flight requests. Provide explicit, verified acquisition and update checks.

## Technical Context

- **Runtime** .NET 10 SDK and the audited native API 10.
- **Inputs** Pinned model manifest, TZF and VAD pair, explicit language.
- **Storage** Direct checked-in packs and managed immutable generations under a user-selected root.
- **Network** Only explicit setup and upstream checks. No traffic during discovery or inference.
- **Verification** Real pack enumeration, failed replacements, active leases, repeat acquisition and interrupted downloads.

## Constitution Check

Principles I, II, III and V require pinned hashes, verified language codes and
mandatory VAD. Use the existing native loader and one model per engine. No model
files in default packages.

## Project Structure

### Documentation (this feature)

[Research](research.md) · [Data model](data-model.md) · [Contract](contracts/behavior.md) · [Quickstart](quickstart.md) · [Tasks](tasks.md)

### Source Code (repository root)

```text
src/TinyAsr.NET/ModelManager.cs
src/TinyAsr.NET/ModelCatalog.cs
src/TinyAsr.NET/ModelInstaller.cs
tools/TinyAsr.Models/
scripts/download-model.ps1
scripts/download-model.sh
tests/TinyAsr.IntegrationTests/
```

**Structure decision** Use the SDK for both the maintenance tool and consumers. Preserve explicit file path support.

## Complexity Tracking

No constitution exceptions.
