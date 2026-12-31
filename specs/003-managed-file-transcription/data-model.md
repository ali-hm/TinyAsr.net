# Data model

- **Options** Recognizer, VAD, language, native location, worker count and request limit.
  Validate before loading and resolve paths once.
- **Engine** One loaded model, immutable settings and a lifecycle from ready through
  closing to disposed. Each admitted request owns one context.
- **Transcription** Text, language, input duration, processing time and timed words.
  Preserve the native join flag and Unicode text.
- **Audio block** Original frame count, input rate and normalized mono samples.
  The converter's phase and filter history belong to one request.
