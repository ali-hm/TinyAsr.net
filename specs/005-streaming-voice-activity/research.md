# Research

## Streaming

**Decision** Use the native session API and copy returned JSON immediately.
**Rationale** The file API produces different results and cannot supply live
events. The native digit probe produced provisional and committed words with
both 777 and 4096 samples per chunk. Only six digits were committed, so use
continuous speech as a second fixture and report the digit limitation.

## Lifetime

**Decision** Reserve capacity for the full session. Reject overlapping writes.
Close idle sessions on engine shutdown and wait for in-flight native calls.
**Rationale** A session has mutable decoder state. A separate context per stream
allows independent streams to reuse the same model.

## VAD

**Decision** Require the same model pair as file recognition. **Rationale**
Both audited loaders require Silero VAD. An enable switch would be misleading.
