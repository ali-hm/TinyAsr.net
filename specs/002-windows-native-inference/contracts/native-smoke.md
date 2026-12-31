# Native smoke contract

The [upstream audit](../../../Docs/UPSTREAM_API_AUDIT.md) is authoritative for
signatures. The developer test receives a prepared WAV path and optional expected
words. It loads the project DLL and the two local Persian files using absolute paths.

1. Require ABI 10 and language `fa`. Load the recognizer and VAD together.
2. Open one file context. Feed 16 kHz mono samples in bounded chunks and drain
   available word arrays after each push. Copy each borrowed JSON result immediately.
3. Finish once and drain remaining output. Preserve word order, punctuation and
   spacing. Report text and compare against the reference when provided.
4. Release the context before the model, including on failure. Return a nonzero
   exit code for missing assets, invalid audio, native errors or a failed comparison.

The smoke test runs offline and reports its inputs and transcript as UTF-8 JSON.
