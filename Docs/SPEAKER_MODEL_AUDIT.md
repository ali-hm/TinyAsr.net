# Speaker model audit

The original TinyASR and TinyLID libraries provide recognition and language
detection. The [speaker companion](SPEAKERS.md) runs separate CPU models on
local audio. The [asset manifest](../models/speakers/manifest.json) pins the
actual artifacts. Their metadata and successful runs established the following
contracts on Windows x64 with Microsoft.ML.OnnxRuntime 1.32.0.

| Model | Input | Output | Processing |
| --- | --- | --- | --- |
| Pyannote segmentation 3.0 | x, float [1,1,160000] | y, float [1,589,7] | 10 seconds, 16 kHz, mono |
| WeSpeaker ResNet34 LM | feats, float [1,T,80] | embs, float [1,256] | Mean-normalized log-mel filterbank |

The segmentation classes represent silence, three individual local speaker
slots and their three possible pairs. Frame centers are 495 + 270 × index
samples. The receptive field is 991 samples. Windows advance by 148 frames.
The final block is padded, and frames outside the actual audio are excluded.
The [segmentation model card](https://huggingface.co/pyannote/segmentation-3.0)
documents the class layout.

WeSpeaker uses 400-sample Hamming windows with 160-sample hops. Remove DC,
apply 0.97 pre-emphasis, scale to PCM16 units and compute a 512-point power
spectrum. Apply 80 mel filters from 20 to 8,000 Hz, take logs and subtract
per-band means. The [feature extraction reference](https://github.com/huggingface/transformers.js/blob/main/packages/transformers/src/models/wespeaker/feature_extraction_wespeaker.js)
describes the frontend. The graph metadata specifies 16 kHz and 256 outputs.
Embeddings are normalized before cosine comparison. Prefer non-overlapping
samples for speaker profiles, using a bounded representative set for clustering.

Each session owns its model. Tensors and run options are scoped to a call.
Copy output before disposing native results. No native speech engine was
introduced. The existing [TinyASR audit](UPSTREAM_API_AUDIT.md) governs text.

## Two-source separation

The [ONNX export](https://huggingface.co/welcomyou/convtasnet-libri2mix-16k-onnx/tree/da50e0fa7789356790994bc898290134fef5d42d)
contains 20,154,131 bytes. The SDK checks the SHA-256 against its embedded
manifest before loading. The [asset notes](../models/speakers/README.md)
document the original model and its license notices.

ONNX Runtime reported float32 `mixture` with dynamic shape [batch, samples]
and float32 `sources` with dynamic shape [batch, sources, samples]. The
SDK supplies [1, 64000] at 16 kHz and checks every output for [1, 2, 64000].
A four-second AMI probe with a peak of 0.0417 produced estimates with peaks
above 20,000. Direct PCM16 conversion clipped both tracks. A shared gain
matches combined output energy to the mixture and limits peaks to 0.999
before alignment and crossfade. The [evaluation](../specs/011-speaker-separation/verification.md)
reports the effect of this correction on controlled mixtures.
