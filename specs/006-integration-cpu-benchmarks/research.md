# Research

## Accuracy

**Decision** Use edit distance on words and Unicode characters. Report summed
errors divided by summed reference units for raw and normalized text. **Rationale**
Averaging per-clip rates would overweight short clips. Preserve the actual text.
Synthetic background noise is a labeled derivative of real speech.

## Comparison

**Decision** Benchmark direct file-context calls and the managed engine in separate
processes with identical input, model, threads and request count. Warm up before
five measured batches. **Rationale** Python timing and WAV decoding introduce
unrelated overhead. Record per-request latency and wall time separately.

## Allocation accounting

**Decision** Use precise GC byte deltas and a test-only Rust global allocator
counter in an isolated copy of the audited source. **Rationale** The current host
cannot collect privileged heap traces. Allocation timing is separate from the
release timing run. The counters cover native Rust allocation requests, not
every operating-system allocation. Managed object counts require a profiler.
