# Quickstart

From the root install the verified model pair, build Release and run the meeting test.

```powershell
dotnet build TinyAsr.NET.sln -c Release
dotnet run --project tests/TinyAsr.IntegrationTests -c Release --no-build -- --speakers
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- diarize --input tests/fixtures/speech/en/ami-es2002a-full.wav --speakers 4 --json
```
