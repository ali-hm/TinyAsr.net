# TinyAsr.net conventions

## Confirmed

- Follow the repository workflow in `AGENTS.md`.
- Use the local Spec Kit skills for feature work and commit each completed spec separately.
- Commit owner-approved model packs with provenance, digests and license notices. Keep weights outside all NuGet packages and assemblies.
- Use `Docs/memory/` for durable project knowledge. Update the relevant entry when its evidence changes.
- Record user-facing and operational changes in `Docs/CHANGELOG.md` by calendar month, newest first. Use the categories defined in section 21 of `AGENTS.md`.

## Managed SDK

The shared build settings target .NET 10 with nullable references and warnings as
errors. Keep native imports and release logic in `src/TinyAsr.NET/Native/`.
Use the [managed tests](../../tests/TinyAsr.Tests/Program.cs) for input validation
and conversion. The [integration suite](../../tests/TinyAsr.IntegrationTests/Program.cs)
exercises the actual library and models.
