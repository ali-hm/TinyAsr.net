# Quickstart

Run from the root with the installed [speaker assets](../../models/speakers/README.md)
and [language packs](../../models/README.md). Check the chronological output
and compare the names to the introductions. Omit `--json` for text.

```powershell
dotnet build TinyAsr.NET.sln -c Release
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- meeting --input tests/fixtures/speech/en/ami-es2002a-full.wav --speakers 4 --names "Laura,Andrew,David,Craig" --language en --json
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- meeting --input tests/fixtures/speech/fa/wikimedia-advocacy-interview.wav --speakers 2 --names "Mohsen Salek,Anass Sedrati" --json
```
