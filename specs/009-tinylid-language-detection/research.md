# Research

## ABI

**Decision** Use [tinylid_speech](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/include/tinylid.h)
and unrestricted prediction. **Rationale** The detector's candidate restriction
can move probability to a related language. Retain the full class distribution
for the winning score and distinguish unsupported languages from uncertainty.

## Model

**Decision** Use the [pinned archive](https://github.com/dkaraush/tinyasr/tree/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/models)
and the existing VAD. **Rationale** The source is covered by the [pinned license](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/README.md#license).
The native probe loaded 79 classes including other. Verified Git blob IDs and
SHA-256 are recorded in the manifest and verification report.

## Detection and segmentation

**Decision** Use 0.60 as an initial threshold. Detect the first 30 seconds of
speech and use independent eight-second windows for mixed audio. **Rationale**
32 labeled clips scored above 0.81 for the correct language. One Persian clip
scored 0.53 for Uzbek. The VAD concatenates speech and discards source offsets.
Preserve the original windows for transcription and report unclear windows.
This approach has limited resolution for overlap or language changes within a window.


## Window selection

The [window comparison](window-comparison.md) supports keeping eight seconds
for mixed speech. Thirty seconds improves coverage on the English meeting.
Allow longer contexts only by request. For more than 30 seconds of filtered
speech, use balanced blocks and a sample-weighted mean of the full probability
vectors. This avoids giving a short trailing block equal influence.
