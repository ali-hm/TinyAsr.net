# Implementation Plan: External model distribution

**Feature** `016-external-model-distribution` · **Date** 2027-01-01 · [Spec](spec.md)

## Summary

Retire model packaging, keep the SDK and two companions, and validate external model use.

## Technical Context

.NET 10, PowerShell 7, Windows and Linux x64. Inspect NuGet payloads,
manifest resources and app output. Run the existing speech fixtures.

## Constitution Check

Principles I–V apply. Preserve audited native assets, model provenance,
offline operation and explicit SDK acquisition. Verify Persian first.

## Project Structure

[Research](research.md) · [Data model](data-model.md) · [Contract](contracts/behavior.md) · [Quickstart](quickstart.md) · [Tasks](tasks.md)

Update packaging, scripts, tests/packaging, tests/packaging-all and
the deployment guides. Keep models in the repository as the verified mirror.

## Complexity Tracking

Use the existing model discovery and download APIs. Remove the obsolete
packaging targets and alias generation.
