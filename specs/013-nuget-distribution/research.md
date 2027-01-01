# Research

## IDs and distribution

NuGet.org lists [TinyAsr.NET](https://www.nuget.org/packages/TinyAsr.NET/1.1.0)
under another publisher. The owner selected the AliHm.TinyAsr prefix. The
eight matching identifiers returned 404 on the public flat container before
packing. The [NuGet publishing guide](https://learn.microsoft.com/en-us/nuget/nuget-org/publish-a-package)
describes the size limit and authentication. Use a user-scoped encrypted
NuGet API key. Keep credentials outside the project.

## Native libraries and assets

Use [runtime-specific native paths](https://learn.microsoft.com/en-us/nuget/create-packages/native-files-in-net-packages)
for the audited DLL and SO. Use transitive build targets for opt-in model
files. Preserve the [verified packs](../../models/README.md) and their
terms. Each model package supplies its own Silero VAD. The speaker assembly
depends on CPU ONNX Runtime. Its separately licensed weights remain external.
