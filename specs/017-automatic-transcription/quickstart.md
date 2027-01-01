# Quickstart

Download an archive from [GitHub Releases](https://github.com/ali-hm/TinyAsr.net/releases/tag/v0.3.0)
and verify it against [SHA256SUMS](SHA256SUMS). Extract it, then use
`TinyAsr.Cli.exe auto meeting.wav` on Windows or `./TinyAsr.Cli auto meeting.wav`
on Linux. Add `--json` for word times. The release acquires missing assets
under `./models`. Use `--offline` to require existing files.

Run these examples from the repository root with the checked-in assets.

```powershell
dotnet build TinyAsr.NET.sln -c Release
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- transcribe tests/fixtures/speech/fa/neyshekar_054756.wav
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- diarize tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav --json
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- auto tests/fixtures/speech/en/ami-es2002b-3min.wav --json
```

See the [speaker guide](../../Docs/SPEAKERS.md) and [language guide](../../Docs/LANGUAGE_DETECTION.md).
