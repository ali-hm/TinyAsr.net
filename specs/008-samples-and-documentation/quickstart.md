# Quickstart

From the repository root, build and run the CLI.

```powershell
dotnet build TinyAsr.NET.sln -c Release
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- transcribe --model models/fa/model.tzf --language fa --input tests/native/fixtures/persian-digits.wav
```


See the [README](../../README.md) for all three commands and streaming replay.
The [deployment guide](../../Docs/DEPLOYMENT.md) includes standalone publication.
