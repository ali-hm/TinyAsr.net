# Research

The [deployment guide](../../Docs/DEPLOYMENT.md) establishes the verified
targets and CPU prerequisites. The CLI references the SDK and speaker project.
The console demo shares Commands.cs and must remain offline. The SDK already
supports ordered roots, verified installation and a mirror, so the CLI only
needs to choose the download policy. Speaker factories and TinyLID accept
that policy and can acquire their own dependencies.

Use self-contained directory publication to keep native dependencies adjacent
to the app. A Windows ZIP and Linux tarball preserve the appropriate launch
format. The Windows build environment can publish both targets and verify
the Linux archive using WSL. The [release record](../014-model-pack-names/release.json)
provides the pinned native hashes and signing identity.
