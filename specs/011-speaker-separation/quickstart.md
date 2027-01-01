# Quickstart

From the root install the optional separation model and run the test suite.

```powershell
pwsh -NoProfile -File scripts/download-speakers.ps1 -Separation
dotnet build TinyAsr.NET.sln -c Release
dotnet run --project tests/TinyAsr.IntegrationTests -c Release --no-build -- --separation
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- separate --input tests/fixtures/speech/en/ami-es2002a-full.wav --start 552 --end 560 --output obj/ami-pair --language en --json
```

For the full recording checks, use new output directories and omit the time
range and language options. Track numbers are local to the result.

```powershell
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- separate --input tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav --output obj/interview-full --json
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- separate --input tests/fixtures/speech/en/ami-es2002a-full.wav --output obj/ami-full --json
```
