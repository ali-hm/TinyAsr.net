# Research

TinyAsrLanguageDetector already classifies bounded audio windows, verifies
packs and caches recognizers by language. The managed engine currently
requires one model. Route automatic file and buffer requests through the
detector while preserving the explicit native engine path. For a live session
a language is required before audio arrives.

Diarization and separation already accept an automatic language. The
meeting workflow uses it by default. Give the other commands the same
default and preserve explicit label-only and audio-only operation. Use
the existing atomic output directory checks for separation.

The English meeting had ten uncertain turn-level decisions. A single
recording-level TinyLID pass can provide stronger evidence. Apply it only
when the turn is uncertain and the recording identifies a supported language.
Retain the original turn decision and flag the alternative evidence.
