# Architecture

The CLI and both demos call the public SDK. The SDK handles input, scheduling,
managed results and lifetime. TinyASR handles recognition and Silero VAD.
See the [verified ABI](UPSTREAM_API_AUDIT.md) and [ownership rules](NATIVE_INTEROP.md).

## Engine lifetime

One engine owns one model, one VAD and one language selection. Create an engine
per active language in a service and reuse it across requests. Different
engines can run concurrently. A shared engine accepts up to
`MaximumConcurrentRequests` active operations, default one. Each file has an
independent context. Sessions occupy a slot until stopped or disposed.
A busy engine queues file requests. Opening a session with no slot fails.
Use `await using` and cancel via the token. Disposal waits for native calls
to return. `ModelManager.SwitchAsync` loads a replacement first and lets
accepted requests finish on the previous engine. `UnloadAsync` releases it.

## Audio

File recognition accepts RIFF/WAVE integer PCM, 8, 16, 24 or 32 bits, 1–8
channels and 8–192 kHz. A valid nonempty data chunk must contain complete
frames. The reader skips padded metadata chunks, averages channels and converts
to mono floats. The resampler uses a windowed sinc filter and maintains phase
across blocks. The RIFF size field limits recordings to the 32-bit container
size. Use integer PCM for float WAV, compressed audio or RF64 sources.
`TranscribeAsync` takes mono finite samples in [-1, 1] with an explicit rate.
Keep the buffer unchanged until completion. Results retain original Unicode
text, word timings, language and durations. Normalization is used for scoring.

## Streaming

Use `StartStreamingAsync`, then send mono 16 kHz floats via
`ProcessAudioAsync`. Await each call before reusing its buffer. Apply events
in order with `TinyAsrTranscript.Apply`. Partial updates replace the provisional
display. Commit appends confirmed words and clears provisional text. Replace
resets committed text to the replacement. EndOfTurn carries timing and
probability. Finish once with `StopStreamingAsync` and replay its
`FinalUpdates`. The display should match the final result.

The [streaming sample](../samples/StreamingDemo/Program.cs) uses blocks of
777 samples. The [live tests](../specs/005-streaming-voice-activity/verification.md)
also verified 4,096 samples. The isolated digit fixture returned six committed
digits in streaming and ten in file mode. Use file mode for that recording.
Meeting speaker labels come from the reference annotations.

## Performance

Measure thread counts and concurrent requests together. A higher thread count
can increase contention across engines. Start with one engine per language and
bound the request count. The [CPU report](../specs/006-integration-cpu-benchmarks/verification.md)
records the matched native and managed results, allocation limits, raw and
normalized Persian error rates and the one-hour test.
