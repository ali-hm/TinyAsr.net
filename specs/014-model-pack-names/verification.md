# Verification — 0.2.0

2027-01-01. The .NET 10 Windows solution built successfully. Unit and
integration suites passed. The [release record](release.json) identifies
the original package hashes, native and model revisions and signed DLLs.

- Full, Legacy and Both installs produced the same twelve verified files.
  Each of the three aliases adds only a dependency. English works with
  EnEsItPt alone and defaults to EnRuUk when available. Unit tests cover
  damaged models, VAD files, pointers, missing packages and unknown codes.
- The model-free consumer used ordered external directories for all five
  language examples, TinyLID, speaker diarization, meeting transcription
  and separation. No model files were copied to its output.
- Windows framework-dependent, self-contained and single-file consumers
  transcribed Persian. Linux x64 also recognized the five language samples
  and English with the alternative pack.
- The empty-cache opt-in test acquired Persian, TinyLID and the three speaker
  models. All 15 raw files from the GitHub mirror matched the pinned SHA-256
  values. A simulated upstream HTTP 503 used the live GitHub mirror for
  Persian, VAD and TinyLID. The recognizer transcribed the Persian digits
  and TinyLID reported fa.
- NuGet.org accepted all twelve packages. A clean restore using only
  the public v3 feed resolved all twelve at 0.2.0. All original package
  entries matched the uploaded bytes. NuGet repository signatures verified.
  The published consumer transcribed fa, en, ar, de and it, repeated English
  using only EnEsItPt and identified en with TinyLID. The v2 feed also passed.
- Windows SDK `sn.exe -vf` verified the SDK and speaker DLLs from the public
  feed. Both report 0.2.0.0 with public key token `1dbaa38993725bbd`. The
  signing key is excluded from Git. Native binaries use pinned hashes.

See [deployment](../../Docs/DEPLOYMENT.md), [model management](../../Docs/MODEL_MANAGEMENT.md)
and [consumer tests](../../tests/packaging-all/Program.cs).
