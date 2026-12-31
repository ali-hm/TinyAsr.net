# Research

## Native build

**Decision** Build the original Rust library with Cargo's `cdylib` override and
`c-api` enabled. Verify source blobs against the pinned tree.
**Rationale** The [audit](../../Docs/UPSTREAM_API_AUDIT.md) establishes the
native contract. The Windows linker and SDK now pass a minimal Rust probe.
**Alternatives** The default static binary cannot be loaded by the SDK. A Rust
adapter would duplicate the verified C surface.

## Smoke test

**Decision** Use a standard-library Python probe with `ctypes` and `wave` for
a prepared PCM fixture. Verify expected words independently of the recognizer.
**Rationale** The probe can exercise the exact DLL used by the future SDK without
creating a public managed API. Python is a test dependency only.
**Alternatives** A mock cannot establish speech recognition. A full WAV converter
would expand the first native milestone beyond its scope.

## Speech fixture

**Decision** Use actual Persian digit recordings from the
[PASR corpus](https://github.com/samadvalipour/PASR/tree/818cdfe367e9dfb5fb83661690e9126448b4ba88).
The [label extractor](https://github.com/samadvalipour/PASR/blob/818cdfe367e9dfb5fb83661690e9126448b4ba88/asr.py)
uses the leading digit in each filename. Prepare 16 kHz mono PCM offline and
document the source and conversion. Include the corpus license.
**Rationale** The recordings have known labels and a reproducible origin.
**Alternatives** Synthetic speech and unlabeled recordings do not establish the
requested real-speech comparison. A broader corpus is reserved for 006.
