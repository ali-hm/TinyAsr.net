# Contract

Automatic modes are explicit. The SDK reports no speech, uncertainty and unavailable
language separately. Only an identified language with a verified pack is routed.
Explicit recognition never loads TinyLID.


Windowed detection returns intervals with null transcripts. Segmented transcription
uses the same decisions. Fixed windows run once per interval. Adaptive retries
use the same start, extend only on uncertainty and stop at the cap or end of file.
