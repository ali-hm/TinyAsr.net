# Verification — external model distribution

2027-01-01. The .NET 10 solution built with zero warnings and errors.
The unit and integration test executables passed. The local 0.3.0 build
produced three packages and two CLI archives. See the [package record](release.json)
and [archive checksums](SHA256SUMS).

- The three packages contain no model weights, transitive model targets or
  model package dependencies. The two managed assemblies contain only the
  expected JSON catalogs, checked against the source hashes. TinyLID has
  one exact SDK dependency. Strong names and native library digests passed.
- A clean Windows consumer restored all three packages. All four factories
  resolved the default working-directory root. External folders supplied
  Persian, English, Arabic, German and Italian recognition, English from
  the alternate pack, TinyLID, speaker diarization, meeting transcripts
  and separation. Framework-dependent, self-contained and single-file
  consumers transcribed the Persian digits without publishing model files.
- Windows x64 and Linux x64 under WSL used fresh working directories.
  An offline cache miss created no files. The first transcription acquired
  the Persian pair into ./models and the repeat worked offline. An explicit
  root took precedence. The final archives also reused the same external
  directory across both systems. Listing after TinyLID installation reported
  only the one valid recognizer.
- Windows `dumpbin` confirmed the shipped DLL's 14.51 linker and
  VCRUNTIME140.dll dependency. Tests used runtime 14.51.36247.0.
  Each package README and the CLI instructions include the [official x64 download](https://aka.ms/vc14/vc_redist.x64.exe).
  The documented minimum follows the [MSVC build version](../../Docs/UPSTREAM_API_AUDIT.md)
  and [Microsoft's guidance](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist/).
- A simulated upstream HTTP 503 exercised the live repository mirror for
  Persian, TinyLID and both VAD files. An earlier stalled transfer exposed
  the need to apply the HTTP client's timeout to the streamed body. After
  the fix, the SDK reused the verified Persian pair, completed the detector
  download, transcribed the digits and identified fa. A local replay of all
  four mirror responses also passed with an empty working directory.

See the [deployment guide](../../Docs/DEPLOYMENT.md) and [package verification](../../scripts/package.ps1).
