# Speaker analysis model assets

The [manifest](manifest.json) records the release files, archive member and
verified SHA-256 values. The assets run locally with the CPU ONNX Runtime.
The [installation guide](../../Docs/SPEAKERS.md) explains how to obtain them.

- `segmentation.onnx` uses [Pyannote segmentation 3.0](https://huggingface.co/pyannote/segmentation-3.0),
  copyright 2022 CNRS, under the [MIT license](SEGMENTATION-LICENSE.txt).
  The [K2 release](https://github.com/k2-fsa/sherpa-onnx/releases/tag/speaker-segmentation-models)
  contains the converted graph. The original model is used for activity classification.
- `embedding.onnx` uses [WeSpeaker VoxCeleb ResNet34 LM](https://huggingface.co/Wespeaker/wespeaker-voxceleb-resnet34-LM)
  by the WeSpeaker project, under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
  The [K2 release](https://github.com/k2-fsa/sherpa-onnx/releases/tag/speaker-recongition-models)
  supplies the ONNX export. The file is renamed for this project. The weights
  and graph are unchanged from the release.

Both graphs are used exclusively for speaker analysis. The applications use
TinyASR for text and TinyLID for optional language detection. Assets are
separate from the default SDK package.
