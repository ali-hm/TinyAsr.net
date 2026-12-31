# Verification

The .NET 10 Release solution built with zero warnings and errors. The CLI
built independently. The console demo compiles the shared commands directly,
without referencing the CLI executable. A new console project installed
TinyAsr.NET 0.1.0 from the local feed, compiled the README example and
recognized all ten Persian digits offline.

## Commands

Both executables passed transcribe, benchmark and models in text and JSON.
The transcript matched the SDK output, including Persian punctuation. JSON
contained ten timed words, language and durations. Listing found five packs.
Benchmark output included initialization, first use, three repeats and RTF.
The demo also transcribed two files with the original positional invocation.

Explicit Persian setup into an empty directory fetched and verified both
assets. The recognizer was 40,114,515 bytes and VAD was 2,204,103 bytes.
Both SHA-256 values matched the [manifest](../../models/manifest.json).
A second install reused the pair. A subsequent offline request resolved the
versioned path. A missing root returned exit status 1 and created no files.
Missing input, invalid WAV and unsupported language returned 1. Invalid
thread count returned 2. See [model recovery](../../Docs/MODEL_MANAGEMENT.md).

## Deployment and samples

The [README](../../README.md) commands passed on Windows. The streaming sample
replayed the full reference sentence from Neyshekar 054756. Both single-file
CLI builds passed Persian transcription. Linux x64 on Ubuntu WSL2 also
transcribed the ES2002b English meeting excerpt. Windows transcribed ES2002a.
The [deployment guide](../../Docs/DEPLOYMENT.md) records the verified flags
and the Windows extraction path requirement. macOS remains unverified.

An initial cross-publish copied the Windows DLL into the Linux output. The CLI
now forwards the specified RID to its SDK project reference. The corrected
Linux executable ran with the bundled ELF library and no sidecar.
