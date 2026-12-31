# TinyAsr.net decisions

The initial commit (`ce03a51`) establishes the MIT license. See the root `LICENSE` for the terms.

## 2026-12-31 — Persian transcription quality and resource limits

The project owner approved [constitution v1.1.0](../../.specify/memory/constitution.md)
to make offline setup, long recordings, streaming output and Persian accuracy verifiable.
The SDK must install complete verified assets, bound audio buffering and preserve original
text. Validation compares native and SDK runs, scores a licensed Persian corpus and checks
streaming replay. The first baseline will inform regression limits.

These requirements extend the draft specifications before implementation. Existing clients
and data require no migration. The upstream audit determines mandatory dependencies and
supported streaming behavior. See [validation](../../specs/006-integration-cpu-benchmarks/spec.md).

## 2026-12-31 — Native interface and local models

The [upstream audit](../UPSTREAM_API_AUDIT.md) supports direct use of TinyASR's C
exports. Build a shared library from the pinned source for P/Invoke. A separate
Rust adapter requires a verified gap. Both file and streaming recognition require
Silero VAD. Keep the [Persian asset pair](../../models/README.md) visible in Git
status and out of commits, as requested by the project owner.
