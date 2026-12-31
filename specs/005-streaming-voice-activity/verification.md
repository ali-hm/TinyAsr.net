# Spec 005 verification

Windows 11 x64, .NET 10, TinyASR API 10. The solution built with zero warnings
and errors. The [quickstart](quickstart.md) shows the integration command.

- **SC-001 and SC-002** Two native sessions processed
  [Neyshekar 054756](../../tests/fixtures/speech/fa/neyshekar_054756.wav)
  using 777 and 4096 samples per chunk. The 6.78-second sentence matched the
  source reference in both runs. The runs emitted 16 and 17 provisional updates.
- **SC-003** Two seconds of silence yielded empty text and zero words. Missing
  VAD prevented initialization. The required detector has no disable switch.
- **SC-004** Empty, nonfinite and wrong-rate input, a premature finish, a second
  start at capacity, overlapping writes and post-finish calls were rejected.
  Cancellation released capacity. Shutdown closed an idle session. Model counts balanced.
- **SC-005** Replaying all push and finish events reproduced the final transcript
  including punctuation. A focused unit test covered superseded partials, repeated
  words and whole-transcript replacement. The optional paragraph model is not used
  in this configuration, so the replacement case used a constructed event.

**Final text** پسر دومم آرمان دبیرستانی است و دلش پر از شور جوانی.

The native probe on the [isolated digit fixture](../../tests/native/fixtures/README.md)
committed only six digits in both chunk layouts. The remaining provisional words
were withdrawn. The recorded-file API recognized all ten. The streaming wrapper
preserves the native distinction between tentative and committed output.
