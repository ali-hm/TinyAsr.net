# Reproduce the Windows x64 smoke test

Run the following commands in PowerShell 7 from the repository root. The test
uses x64 Python 3.11 and its standard library. The deployed DLL requires the
Windows runtime libraries listed in [verification.md](verification.md).

1. Install the two local files using the [Persian setup guide](../../models/README.md).
   The recognizer and VAD are deliberately outside the commit.
2. To rebuild the DLL, install the stable Rust MSVC toolchain, Visual Studio
   x64 C++ tools and Windows SDK. The build downloads the pinned source,
   verifies it in a fresh temporary directory, runs a Rust probe and replaces the
   project DLL after checking the exports. The committed DLL can be tested directly.

   ```powershell
   pwsh -NoProfile -File scripts/build-native.ps1
   ```

3. Run two independent offline processes. Each command must exit with code 0.

   ```powershell
   $env:PYTHONUTF8 = '1'
   python tests/native/smoke.py
   python tests/native/smoke.py
   ```

   The default [WAV fixture](../../tests/native/fixtures/README.md) must produce
   `reference_match: true`, `languages: ["fa"]` and one opened and released model
   and file context per process. The JSON includes the original Persian text,
   timed words and SHA-256 values for all inputs.

4. To try another recording, pass a mono 16 kHz PCM16 WAV. Optionally compare
   it with known words using `--expected`. The built-in reference applies only
   to the default fixture.

   ```powershell
   python tests/native/smoke.py .\recording.wav --expected 'سلام دنیا'
   ```

For missing asset diagnostics, pass a nonexistent `--model` or `--vad` path.
A failed run reports an error and exits with code 1. The native source and
the local model files are never modified by the smoke test.
