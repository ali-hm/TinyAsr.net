# Research

## Interop

**Decision** Use direct P/Invoke and SafeHandle. Resolve a verified library path explicitly
or use the application-local asset. Reject conflicting overrides after the first successful
load. **Rationale** A single assembly resolver owns the native mapping. A Rust adapter
would duplicate supported operations. The C ABI borrows each model for the lifetime of
its contexts and returns short-lived UTF-8 data.

## Audio

**Decision** Validate RIFF boundaries, convert PCM in blocks and use a stateful low-pass
resampler for rate changes. **Rationale** Whole-file decoding scales with duration.
Simple interpolation alone can alias downsampled speech. Direct 16 kHz audio bypasses
resampling.

## Lifetime

**Decision** Use a bounded number of independent contexts with a cancellable queue.
**Rationale** The upstream model supports concurrent independent contexts. Never
mutate the model during requests. Shutdown cancels queued work and waits for active
calls to release their resources. Use asynchronous worker dispatch for CPU work.

## Verification

**Decision** Use dependency-free executable test projects. **Rationale** Local runtime
and SDK are sufficient for offline runs. External test packages require additional
restores. Real inference evidence comes from the licensed fixture, not test doubles.
