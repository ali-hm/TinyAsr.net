# TinyAsr.net known issues

The Windows x64 build prerequisite issue was resolved. See the
[verified build and model load](../UPSTREAM_API_AUDIT.md#windows-x64-verification).
No open build blockers are recorded.

The GitHub Source Link task in SDK 10.0.402 rejects this repository's 64-character
SHA-256 Git revision IDs. [Directory.Build.props](../../Directory.Build.props)
disables Source Link until the task accepts them. Recheck after an SDK update.

The [native streaming probe](../../specs/005-streaming-voice-activity/verification.md)
committed six of ten isolated digits in the PASR fixture. The file API recognized
all ten. Use the recorded-file API for that workload.
