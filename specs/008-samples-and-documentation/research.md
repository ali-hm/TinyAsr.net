# Research

## Commands

**Decision** Link one shared command file with separate program entry points.
**Rationale** The demo remains standalone and the CLI has no samples dependency.
The existing positional invocation stays available. A JSON document on stdout
is suitable for automation. Use stderr for failures.

## Audio

**Decision** Replay ordered session events from the Persian speech fixture.
**Rationale** Its WAV includes metadata and requires chunk-aware ingestion.
Use the public transcript accumulator to handle provisional revisions and
final events. The isolated digit fixture is a better file recognition check.
