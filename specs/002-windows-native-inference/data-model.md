# Data model

- **Native artifact** — Source revision, build command, target, toolchain,
  exports, imports and SHA-256. Only a verified release DLL can be installed.
- **Asset pair** — Local recognizer and VAD paths, digests and enumerated language.
  Both files are required. The model stays alive until every file context is freed.
- **Fixture** — Source revision, recording identity, license, reference words,
  PCM format, sample count and SHA-256.
- **Smoke run** — One process, one artifact, one asset pair and one fixture.
  Record ABI version, language, timed words, comparison, cleanup and exit status.
  A failed input must preserve its diagnostic and release any acquired handles.
