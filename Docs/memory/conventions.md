# TinyAsr.net conventions

## Confirmed

- Follow the repository workflow in `AGENTS.md`.
- Use the local Spec Kit skills for feature work and commit each completed spec separately.
- Commit owner-approved model packs with provenance, digests and license notices. Keep them out of default NuGet packages.
- Use `Docs/memory/` for durable project knowledge. Update the relevant entry when its evidence changes.
- Record user-facing and operational changes in `Docs/CHANGELOG.md` by calendar month, newest first. Use the categories defined in section 21 of `AGENTS.md`.

## Open

The initial repository has no implementation or build configuration. Naming, formatting, architecture, error handling and testing conventions remain open. Record observed patterns when code exists and link approved project-wide decisions to `decisions.md`.
