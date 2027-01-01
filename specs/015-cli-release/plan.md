# Implementation Plan: Downloadable CLI

**Feature** `015-cli-release` · **Date** 2027-01-01 · [Spec](spec.md)

## Summary

Publish self-contained archives with verified native assets and a first-use
model cache. Reuse SDK download and verification logic for every operation.

## Technical Context

.NET 10, Windows x64, Linux x64, PowerShell 7 and GitHub Releases. Use
existing release version, strong names, TinyASR and ONNX Runtime. Verify
the extracted archives on Windows and Ubuntu under WSL.

## Constitution Check

Principles I–V apply. Preserve the audited implementation, CPU execution,
ownership and offline SDK. Apply the owner's CLI download policy only to
the distributed executable. Validate the Persian reference before testing
other commands. Publish checksums and test the actual downloads.

## Project Structure

[Research](research.md) · [Data model](data-model.md) · [Contract](contracts/behavior.md) · [Quickstart](quickstart.md) · [Tasks](tasks.md)

Update src/TinyAsr.Cli, scripts, documentation and spec evidence. Use
obj/cli-release for archives and verification.

## Complexity Tracking

Use the SDK factories, current manifests and external model cache. Keep
one CLI implementation and select the release default at publish time.
