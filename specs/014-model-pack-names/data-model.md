# Data model

A recognized language maps to one or more ordered candidate packs.
A verified pair contains the pinned model and VAD. An alias depends on
one canonical package. All release IDs use version 0.2.0. The installed
model directory continues to use the upstream name. One release version
drives managed DLL and package versions. The release record contains native
and model source revisions, binary hashes and package digests.

The twelve IDs comprise the SDK, two companions, six asset packages
and three aliases. The managed assemblies share a strong-name identity.
The release record stores only the public key fingerprint and review date.
An ordered list of roots identifies local assets and an optional first-root
download destination. The raw mirror uses the same pinned file digests.
