# Research

## Model selection

**Decision** Use the [segmentation release](https://github.com/k2-fsa/sherpa-onnx/releases/tag/speaker-segmentation-models)
and [WeSpeaker release](https://github.com/k2-fsa/sherpa-onnx/releases/tag/speaker-recongition-models)
as data for a CPU-only speaker component. Their verified graph names are x/y
and feats/embs. **Rationale** The original TinyASR and TinyLID headers expose
recognition and language identification. Neither exposes speaker embeddings.
The published speaker assets loaded locally and have documented provenance.

## Segmentation and clustering

Use overlapping 10-second windows, local speaker masks and one normalized
embedding per active speaker from clean speech when available. Cluster voices
across a recording and match distinct local speakers to global labels. Aggregate
overlapping activity and preserve simultaneous voices. A known speaker count
is optional. Keep bounded representative embeddings for clustering long files.

## Evaluation

Use a recording-wide optimal label mapping, including simultaneous speech and
zero collar, with word timings merged per speaker. Score both the full file
and the annotated span. Report the interview separately because its speakers
lack independent timing labels.
