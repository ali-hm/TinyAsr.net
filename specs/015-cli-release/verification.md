# CLI 0.2.0 verification

Tested on 2027-01-01. The .NET 10 solution built with zero warnings and
errors. Unit and integration suites passed. The [build script](../../scripts/build-cli-release.ps1)
verified native hashes and all three managed strong names for each target.
The [checksums](SHA256SUMS) identify the exact archives for
[GitHub Releases](https://github.com/ali-hm/TinyAsr.net/releases/tag/v0.2.0).

- Windows x64 and Ubuntu x64 under WSL reported version 0.2.0.
  Both ran without a separately installed .NET runtime. The Linux executable
  retained its executable permission and `sha256sum -c SHA256SUMS` passed.
- A fresh Windows cache and a fresh Linux user data directory acquired
  the Persian pair on the first transcription. The offline repeat
  produced the same ten Persian digits. Help, listing, missing input,
  unsupported language, conflicting flags and an offline cache miss
  created no model files. The explicit local model worked with an empty root.
- A source build stayed offline on a missing pair and recognized the
  checked-in model. The distribution includes the .NET runtime, TinyASR,
  speaker dependencies and license notices. Model files are external.
- The CLI acquired TinyLID, an English recognizer and all three speaker
  models on demand. A cached run identified English and produced a
  transcript, speaker turns, two separated WAV files and a named Persian
  meeting transcript. The short digit sample gave an uncertain TinyLID
  decision, so the Persian transcription used explicit fa.
- Verify the released files using the [quickstart](quickstart.md) and
  compare them with the committed SHA-256 values.
