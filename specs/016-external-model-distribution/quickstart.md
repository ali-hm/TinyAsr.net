# Quickstart

From the repository root, use .NET 10, PowerShell 7 and the Windows SDK
strong-name tools with the release key.

```powershell
pwsh -NoProfile -File scripts/package.ps1
pwsh -NoProfile -File scripts/test-package.ps1
dotnet run --project tests/packaging-all/AllModels.csproj -c Release -- tests/native/fixtures/persian-digits.wav tests/fixtures/speech/en/jfk.wav tests/fixtures/speech/ar/hummus-simple-context_ar.wav tests/fixtures/speech/de/test_de.wav tests/fixtures/speech/it/test_it.wav models
```

See the [deployment guide](../../Docs/DEPLOYMENT.md) for migration and
the [model guide](../../Docs/MODEL_MANAGEMENT.md) for cache management.
