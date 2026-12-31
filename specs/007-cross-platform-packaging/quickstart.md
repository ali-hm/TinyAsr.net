# Quickstart

From the root run the native build on its target, then package the verified outputs.

```powershell
pwsh -NoProfile -File scripts/build-native.ps1 -Check
pwsh -NoProfile -File scripts/build-native.ps1
pwsh -NoProfile -File scripts/package.ps1
```

On Linux or macOS run `bash scripts/build-native.sh` with the host toolchain.


Test the package on the target with `pwsh -NoProfile -File scripts/test-package.ps1`.
To test embedding, publish with
`dotnet publish samples/ConsoleDemo -c Release -r win-x64 --self-contained false -p:TinyAsrEmbedWindows=true`.
See [deployment](../../Docs/DEPLOYMENT.md) for prerequisites and cache recovery.
