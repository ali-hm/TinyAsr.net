# Quickstart

From the checkout use .NET 10 and PowerShell 7.

```powershell
pwsh -NoProfile -File scripts/package.ps1
pwsh -NoProfile -File scripts/test-package.ps1
```

To verify the combined packages, use the fixtures from the repository root.

```powershell
dotnet run --project tests/packaging-all/AllModels.csproj -c Release -- tests/native/fixtures/persian-digits.wav tests/fixtures/speech/en/jfk.wav tests/fixtures/speech/ar/hummus-simple-context_ar.wav tests/fixtures/speech/de/test_de.wav tests/fixtures/speech/it/test_it.wav
```

The [deployment guide](../../Docs/DEPLOYMENT.md) explains the package IDs
and local model layout. Run the publishing script only with the approved
NuGet.org credentials and verified outputs.

```powershell
pwsh -NoProfile -File scripts/publish-packages.ps1
```
