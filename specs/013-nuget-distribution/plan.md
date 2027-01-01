# Implementation Plan: NuGet distribution

**Feature** `013-nuget-distribution` · **Date** 2027-01-01 · [Spec](spec.md)

## Summary

Create a native SDK package, a speaker companion and independent model packages.

## Technical Context

.NET 10, PowerShell 7, NuGet.org and the existing model manifest. Use native
runtime assets and transitive build targets for model files. Test a clean
consumer with the approved packages and local speech fixtures.

## Constitution Check

Principles I–V apply. Preserve the audited DLL and SO, verify model hashes,
keep explicit model installation and exercise real inference. Only publish
verified packages to the approved account.

## Project Structure

### Documentation (this feature)

[Research](research.md) · [Data model](data-model.md) · [Contract](contracts/behavior.md) · [Quickstart](quickstart.md) · [Tasks](tasks.md)

### Source Code (repository root)

Update the two library projects, packaging/, scripts/ and tests/packaging/.
Keep release outputs in obj/packages.

## Complexity Tracking

No exceptions. The engine and offline model contracts remain unchanged.
