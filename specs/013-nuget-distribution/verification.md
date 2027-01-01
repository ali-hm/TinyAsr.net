# NuGet release verification

Version 0.1.0 uses the requested AliHm.TinyAsr namespace. The native SDK
package includes the managed assembly and the verified win-x64 DLL and
linux-x64 shared library. The package inspection checked the digests and
confirmed that model files and speech fixtures were absent from the SDK.
The optional speaker assembly depends on the SDK and CPU ONNX Runtime.
Its speaker weights are separate. The [model guide](../../models/README.md)
lists the source revisions and licenses.

| Package | Bytes | Contents |
| --- | ---: | --- |
| AliHm.TinyAsr | 1,362,840 | Managed and native libraries |
| AliHm.TinyAsr.Speakers | 44,778 | Speaker companion |
| AliHm.TinyAsr.Models.Fa | 37,649,897 | Persian |
| AliHm.TinyAsr.Models.En | 35,275,804 | English, Russian and Ukrainian |
| AliHm.TinyAsr.Models.Ar | 33,164,171 | Arabic |
| AliHm.TinyAsr.Models.De | 34,139,640 | German and French |
| AliHm.TinyAsr.Models.It | 34,083,729 | Italian, Spanish, English and Portuguese |
| AliHm.TinyAsr.Models.Lid | 5,812,136 | TinyLID |

The five recognizers and TinyLID each include the verified Silero VAD
and the license texts. The [release hashes](release-sha256.json) cover the
original local packages before NuGet.org signing.

## Consumer verification

The Release build passed with zero warnings and errors. The
[Persian consumer](../../tests/packaging/Consumer.csproj) passed Windows x64
framework-dependent, self-contained and single-file publishing. The native
library loaded and the Persian digit transcript matched the fixture.
Model assets were copied into the published directory in each mode.

The [combined consumer](../../tests/packaging-all/AllModels.csproj) restored
all eight packages into an isolated cache from the local feed. On Windows x64
and Ubuntu WSL2 Linux x64 it recognized Persian digits, the JFK excerpt, the
Arabic shopping command and the German and Italian sentences. TinyLID
identified English and the speaker assembly loaded. The tests used real
speech and locally installed models.

## Publishing

NuGet.org returned HTTP 201 Created for each of the eight uploads. The
[public feed](https://api.nuget.org/v3/index.json) is the source for checking
availability after indexing. All eight version indexes contained 0.1.0.
A Windows consumer restored the SDK and Persian model from NuGet.org alone,
then transcribed the digit sample. A separate clean public restore installed
all eight packages without using a local source or HTTP cache. The consumer
recognized all five speech samples again and loaded TinyLID and the speaker
assembly. SHA-256 matched the originals for the two managed assemblies,
Windows native DLL and all twelve model and VAD files.

[SDK](https://www.nuget.org/packages/AliHm.TinyAsr/0.1.0) ·
[Speaker companion](https://www.nuget.org/packages/AliHm.TinyAsr.Speakers/0.1.0) ·
[Persian](https://www.nuget.org/packages/AliHm.TinyAsr.Models.Fa/0.1.0) ·
[English](https://www.nuget.org/packages/AliHm.TinyAsr.Models.En/0.1.0) ·
[Arabic](https://www.nuget.org/packages/AliHm.TinyAsr.Models.Ar/0.1.0) ·
[German](https://www.nuget.org/packages/AliHm.TinyAsr.Models.De/0.1.0) ·
[Italian](https://www.nuget.org/packages/AliHm.TinyAsr.Models.It/0.1.0) ·
[TinyLID](https://www.nuget.org/packages/AliHm.TinyAsr.Models.Lid/0.1.0)
