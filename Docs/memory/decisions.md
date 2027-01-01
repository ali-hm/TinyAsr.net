# TinyAsr.net decisions

The initial commit (`ce03a51`) used the MIT license.

## 2026-12-31 — Project license

The project owner approved Apache 2.0 for TinyAsr.NET to align with TinyASR
and provide an explicit contributor patent grant. The [root license](../../LICENSE)
and [notice](../../NOTICE) apply to the current project. Preserve third-party
licenses and use Apache-2.0 for future SDK package metadata.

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
Silero VAD. The [asset inventory](../../models/README.md) records the verified
recognizers and their shared companion.

## 2026-12-31 — Managed target framework

The project owner selected .NET 10 before the first managed implementation.
Constitution v2.0.0 replaces the earlier .NET 8 target. Use `net10.0` for the
SDK, samples, tests and CLI. Existing native consumers require no migration.
Managed consumers need a compatible .NET 10 runtime.

## 2026-12-31 — Repository model packs

The project owner approved committing the Persian, English, German, Arabic and
Italian packs and their VAD files to provide a ready-to-test checkout. Preserve
source revisions, asset hashes and license notices. This replaces the earlier
local-only rule. Default NuGet packages still require separate model deployment.

## 2027-01-01 — CLI model acquisition

The owner requested automatic downloads for the GitHub CLI release. Constitution
v2.1.0 permits this at the CLI boundary to simplify first use. The SDK and source
builds keep their offline defaults. Users of the distributed CLI can pass
`--offline` to require existing models. No migration of installed models is required.
The [release specification](../../specs/015-cli-release/spec.md) covers the cache,
download policy, integrity checks and published archives.

## 2027-01-01 — External model distribution

The owner selected a shared working-directory default of `./models` for the SDK
and CLI. The 0.3.0 build removes model packages and their aliases. Consumers
can configure external directories or opt in to verified downloads. The
repository retains the mirror. Constitution v2.2.0 records the distribution
rule. See [migration instructions](../DEPLOYMENT.md) and the [specification](../../specs/016-external-model-distribution/spec.md).
