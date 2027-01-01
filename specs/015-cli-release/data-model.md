# Data model

A release has a version, a platform and a SHA-256 digest for each archive.
Each CLI command uses a model directory and a download policy. The per-user
cache contains the same verified model pairs and speaker files as an
external root. A language code selects a verified pack. Explicit file
selection bypasses acquisition.
