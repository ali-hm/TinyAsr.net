# TinyAsr.net examples

The [console sample](../../samples/ConsoleDemo/Program.cs) demonstrates one
engine for multiple recordings. The [integration suite](../../tests/TinyAsr.IntegrationTests/Program.cs)
shows concurrent engines, memory input, cancellation and repeated disposal.

Use [the native smoke test](../../tests/native/smoke.py) to check C ABI usage,
chunked audio, borrowed output and child-before-parent cleanup. The probe is a
developer test. [The build script](../../scripts/build-native.ps1) shows the
pinned Windows source and export verification process.

For documentation, use `AGENTS.md` for repository policy and `Docs/memory/project.md` for the project map. As implementation patterns emerge, link to the relevant files here and describe when to follow each example.
