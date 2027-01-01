# Quickstart

Use the installed model directory from the repository root. The optional detector is separate from ASR packs.

```powershell
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- models install-lid
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- detect --input tests/fixtures/speech/fa/neyshekar_054756.wav --json
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- transcribe --language auto --input tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav --segmented --json
```


Run the [detection suite](verification.md) with
`dotnet run --project tests/TinyAsr.IntegrationTests -c Release --no-build -- --lid`.
See [language detection](../../Docs/LANGUAGE_DETECTION.md) for all statuses.


```powershell
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- detect --input tests/fixtures/speech/en/ami-es2002a-full.wav --window-seconds 30 --json
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- transcribe --language auto --segmented --adaptive --max-window-seconds 60 --input tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav
```

Expect 43 intervals for the 30-second meeting run. Check the interview for
uncertain decisions and original timestamps. See [window results](window-comparison.md).
