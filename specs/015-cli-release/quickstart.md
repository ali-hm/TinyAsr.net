# CLI quickstart

Download the archive for your system from [GitHub Releases](https://github.com/ali-hm/TinyAsr.net/releases/tag/v0.2.0).
Compare its SHA-256 with `SHA256SUMS` before extracting. Use a WAV file
named speech.wav in the extracted folder.

## Windows x64

Install the x64 Visual C++ runtime. In PowerShell, run

```powershell
Get-FileHash TinyAsr.Cli-0.2.0-win-x64.zip
Expand-Archive TinyAsr.Cli-0.2.0-win-x64.zip tinyasr
Set-Location tinyasr
./TinyAsr.Cli.exe transcribe --input speech.wav --language fa
./TinyAsr.Cli.exe transcribe --input speech.wav --language fa --offline
```

## Linux x64

Use glibc 2.34 or newer and libgcc_s.so.1. Keep the executable and
companion files together.

```bash
sha256sum TinyAsr.Cli-0.2.0-linux-x64.tar.gz
mkdir tinyasr
tar -xzf TinyAsr.Cli-0.2.0-linux-x64.tar.gz -C tinyasr
cd tinyasr
./TinyAsr.Cli transcribe --input speech.wav --language fa
./TinyAsr.Cli transcribe --input speech.wav --language fa --offline
```

Use `models --json` to see the cache root. Pass `--root DIR` to change it.
For a release build, use `pwsh -NoProfile -File scripts/build-cli-release.ps1`
from the repository root with the release signing key and Windows SDK tools.
