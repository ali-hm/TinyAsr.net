# Research

The [model manifest](../../models/manifest.json) lists two English-capable
packs. The installation catalog selects EnRuUk first. The recognition
catalog already checks each installed pair for automatic routing. Share
that ordering and verification in ResolvePath. Preserve the distinction
between unsupported languages and unusable installations.

The [previous release](../013-nuget-distribution/verification.md) uses
three abbreviated names. New IDs are available. NuGet.org rejects an
existing ID and version. Publish 0.2.0 with dependency-only compatibility
packages. The [NuGet build documentation](https://learn.microsoft.com/en-us/nuget/concepts/msbuild-props-and-targets)
describes the transitive target behavior. Test direct and transitive
installation before uploading. The [publication contract](https://learn.microsoft.com/en-us/nuget/api/package-publish-resource)
governs the release.

The [strong-name guidance](https://learn.microsoft.com/en-us/dotnet/standard/assembly/strong-named)
covers managed assembly identity. Use a private key protected by the local
Windows account and a committed public key for public-sign development
builds. Verify the full signatures for packages. Keep the native ABI and
upstream hashes distinct from the release version.

The project repository supplies raw files. The official recognizer and
TinyLID sources use gzip. Speaker models use the pinned ONNX exports and
a verified bzip2 archive. Use the [speaker manifest](../../models/speakers/manifest.json)
to identify the one required member. The release includes SharpZipLib for
bzip2 decompression in the speaker companion. Explicit downloads use
verified files from either source and preserve existing pairs on failure.
