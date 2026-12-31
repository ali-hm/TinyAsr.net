# Research

## Distribution

**Decision** Use NuGet runtime native assets and an optional embedded Windows
profile. **Rationale** Separate assets support multiple RIDs. A resource works
without a DLL next to the executable. Use the existing explicit override first.
[NuGet native assets](https://learn.microsoft.com/en-us/nuget/create-packages/native-files-in-net-packages)
and [single-file deployment](https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/overview)
describe the probing and extraction behavior.

## Verification

**Decision** Use the pinned Git blobs for both scripts, inspect actual exports,
architecture and dependencies, then run the offline Persian smoke test before
activation. **Rationale** A successful build alone cannot verify inference.
Use WSL2 for Linux and require macOS hosts for the Apple release claims.

## Embedded extraction

**Decision** Store each version in a per-user content-addressed directory, verify
its SHA-256 and publish a temporary copy by atomic rename. **Rationale** Concurrent
launches and upgrades must never load partially written content. Reject a bad cache
entry before loading.
