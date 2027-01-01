# CLI quickstart

Choose the archive for your system and compare its SHA-256 with
`SHA256SUMS`. The examples assume speech.wav is in the extracted folder.
The CLI downloads required assets into `./models` under the current working
directory, verifies them before use and reuses them offline. Set `--root DIR`
to share a cache or `--offline` to prohibit downloads.

## Windows x64

Windows x64 requires the [Microsoft Visual C++ v14 Redistributable (x64)](https://aka.ms/vc14/vc_redist.x64.exe), version **14.51.36231 or newer**.
In PowerShell, run

```powershell
Get-FileHash TinyAsr.Cli-{{VERSION}}-win-x64.zip
Expand-Archive TinyAsr.Cli-{{VERSION}}-win-x64.zip tinyasr
Set-Location tinyasr
./TinyAsr.Cli.exe transcribe speech.wav
./TinyAsr.Cli.exe transcribe speech.wav --offline
```

## Linux x64

Use glibc 2.34 or newer and libgcc_s.so.1. Keep the executable and
companion files together.

```bash
sha256sum TinyAsr.Cli-{{VERSION}}-linux-x64.tar.gz
mkdir tinyasr
tar -xzf TinyAsr.Cli-{{VERSION}}-linux-x64.tar.gz -C tinyasr
cd tinyasr
./TinyAsr.Cli transcribe speech.wav
./TinyAsr.Cli transcribe speech.wav --offline
```

Use `transcribe speech.wav` for automatic language selection and
`auto meeting.wav` for speaker labels, timestamps and text. Add `--json`
for structured output. Use `--language fa` for a known language.
Use `models --json` to see the cache root. Pass `--root DIR` to change it.
