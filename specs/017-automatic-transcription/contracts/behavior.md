# Automatic behavior

With no language or explicit model, select a language from recorded speech.
Use a known language for a live session. Unknown or uncertain speech must
not select an arbitrary recognizer. An explicit model uses the established
Persian default when no code is supplied. The CLI accepts a positional path
or --input. Speaker counts are inferred when omitted. Use --no-transcript
for labels or audio alone. Separation defaults to a new directory named
after the input stem with a -tracks suffix. Never overwrite an existing folder.

Use auto FILE or SpeakerDiarizer.TranscribeMeetingFileAsync for automatic
speaker counting and timed text. An uncertain speech turn can use the
confident recording language. The output marks it with UsedRecordingLanguage.
Silence and unavailable packs remain unresolved. The meeting command retains
strict per-turn decisions.
