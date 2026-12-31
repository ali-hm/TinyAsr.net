# Verification

The SDK targets net10.0. The package is TinyAsr.NET 0.1.0, built using .NET SDK
10.0.402. The offline consumer installed the package from the local feed in a
fresh cache. No model or audio files are packaged. The only native assets are
the two verified libraries below. The package includes the managed assembly and
license notices. Release build passed with zero warnings and errors.

| Target | Native library | Framework-dependent | Self-contained | Single-file |
| --- | --- | --- | --- | --- |
| Windows 11 x64 | tinyasr.dll | Passed | Passed | Passed |
| Ubuntu 22.04 x64 on WSL2 | libtinyasr.so | Passed | Passed | Passed |
| macOS ARM64 | Candidate build script | Unverified | Unverified | Unverified |
| macOS x64 | Candidate build script | Unverified | Unverified | Unverified |

The six target runs recognized all ten Persian digits offline. The portable
Windows consumer also passed without specifying a RID. The Linux tests used the
Windows SDK to publish Linux targets and the official 10.0.13 runtime for
framework-dependent execution. All three passed with an empty environment except
for the .NET runtime, extraction directory and a nonexistent PATH. This isolated
the consumer from developer tools. A separate clean Windows VM was unavailable.
No macOS host was available. Apple assets remain outside the package.

## Library identification

Both builds used Rust 1.101.0 and the audited revision
`c2e03f26442ab2e4b9e14c3919a85eede2f86d84`. The smoke probe verified ABI 10, all ten
reference words and balanced context and model cleanup. Both export 26 ASR
functions. Windows requires the x64 Visual C++ runtime, including
VCRUNTIME140.dll, and Windows system libraries. The ELF x86-64 binary depends
on libgcc_s.so.1, libm.so.6, libc.so.6 and ld-linux-x86-64.so.2. The highest
required glibc symbol version is 2.34.

- Windows SHA-256 `2220C809B65BC77C6A46D25714061D85A2AB72A528B4C20593723C5FD91F0B50`
- Linux SHA-256 `E274EBE877C01A2AC1A50473B329183B393CE915125E075C11056147F4DC1CDB`

The Windows check reported upstream revision
`388ffb2eb7d3ba39d9c6b39272f2d6a47b1dc454`. The installed digest stayed intact.
Both an unapproved revision and a corrupted source cache were rejected.
An approved rebuild passed the staged Persian check and replaced the library.
Its digest was `9D23811ACEF544F2284B70C60314CAB26C1A14964DCF690329F18D902F064E3E`.
The original audited DLL was restored for packaging and embedding. An explicit
override using the rebuild passed. Missing and malformed overrides returned
NativeLibraryNotFound and NativeInitializationFailed respectively.

## Embedding

Two concurrent Windows launches, one framework-dependent and one single-file,
used the embedded original with no native sidecar. The extracted file matched
the original digest. A deliberately incomplete cache entry was rejected before
loading. Restoring the verified copy allowed the next run to succeed.
The [deployment guide](../../Docs/DEPLOYMENT.md) covers dependencies, update
commands and recovery. The [package test](../../scripts/test-package.ps1) runs
the three deployment modes on the host.
