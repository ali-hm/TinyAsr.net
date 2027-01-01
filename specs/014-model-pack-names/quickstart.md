# Quickstart

Run from the root with .NET 10 and PowerShell 7.

```powershell
dotnet build TinyAsr.NET.sln -c Release
dotnet run --project tests/TinyAsr.Tests -c Release --no-build
pwsh -NoProfile -File scripts/package.ps1
pwsh -NoProfile -File scripts/test-package.ps1
```

Install AliHm.TinyAsr and AliHm.TinyAsr.Models.EnEsItPt 0.2.0 in a
consumer. Request English using ModelCatalog.ResolvePath and verify
the returned path ends with en-es-it-pt/model.tzf. Repeat with Models.It
at the same version. Both should yield the same pair.

See the [deployment guide](../../Docs/DEPLOYMENT.md) for all IDs.
Use `dotnet publish tests/packaging-all/AllModels.csproj -c Release -r win-x64 -p:PackNames=Both -o obj/all`.
Repeat with Full, Legacy and External in separate directories. Pass five
WAVs ordered by fa, en, ar, de and it to AllModels.exe. For External,
supply the absolute models directory as the sixth argument. Inspect the
[release record](release.json) for the upload hashes and signing identity.
