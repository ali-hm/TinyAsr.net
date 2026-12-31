# Quickstart

Build the Release configuration and run the test suites from the repository root.
Use the validation runner for corpus accuracy and benchmarks.

```powershell
dotnet run --project tests/TinyAsr.IntegrationTests -c Release --no-build -- --quality
dotnet run --project tests/TinyAsr.IntegrationTests -c Release --no-build -- --meetings
dotnet run --project tests/TinyAsr.IntegrationTests -c Release --no-build -- --stream
dotnet run --project tests/TinyAsr.IntegrationTests -c Release --no-build -- --long
pwsh -NoProfile -File scripts/build-native.ps1 -ProfileAllocations
pwsh -NoProfile -File scripts/benchmark.ps1
```


The diagnostic DLL is built into obj/profiling. The benchmark uses the original
Release DLL for timings and runs the allocator build separately. Run without other
active workloads. The report files are overwritten on successful completion.
