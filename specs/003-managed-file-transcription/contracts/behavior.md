# Contract

Create the engine with `TinyAsrEngine.CreateAsync`. Use `TranscribeFileAsync`
for PCM WAV and `TranscribeAsync` for mono float samples. Supply cancellation tokens
at each entry point. Dispose with `await using`.

Invalid configuration and recognition failures expose actionable diagnostics.
Cancellation uses normal .NET cancellation semantics. Cancellation cannot interrupt
a running native function. Pending work waits for capacity and can be cancelled.
After shutdown, new submissions fail with ObjectDisposedException.

The recognizer uses exactly one language. Both recognizer and VAD are mandatory.
Return timed words and retain punctuation. No optional VAD disable switch exists.
