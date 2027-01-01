# Implementation Plan: Model pack names and resolution

**Feature** `014-model-pack-names` · **Date** 2027-01-01 · [Spec](spec.md)

## Summary

Publish complete pack names and compatibility dependencies. Use the same
verified installed-pack lookup for manual and automatic recognition.

## Technical Context

.NET 10, .NET SDK packaging, PowerShell 7, NuGet.org and the local model
manifest. Retain the existing native assets and model directory names.
Validate fresh and upgraded PackageReference consumers.

## Constitution Check

Principles I–V apply. Preserve the audited implementation, native asset
hashes, model provenance and offline behavior. Verify both language and
dependency resolution with real speech before publication.

## Project Structure

### Documentation (this feature)

[Research](research.md) · [Data model](data-model.md) · [Contract](contracts/behavior.md) · [Quickstart](quickstart.md) · [Tasks](tasks.md)

### Source Code (repository root)

Update src/TinyAsr.NET, packaging, scripts and tests. Retain runtime
assets in runtimes and model assets in models. Use obj/packages for release files.

## Complexity Tracking

No exceptions. Use existing digest checks, model priority and build targets.
