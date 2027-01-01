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


## Two-source separation

The optional `separation.onnx` is the [Conv-TasNet ONNX export by welcomyou](https://huggingface.co/welcomyou/convtasnet-libri2mix-16k-onnx/tree/da50e0fa7789356790994bc898290134fef5d42d)
under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/).
The file is renamed only. The [original model by Joris Cosentino](https://huggingface.co/JorisCos/ConvTasNet_Libri2Mix_sepclean_16k)
was trained with Asteroid on Libri2Mix sepclean. Its metadata lists CC BY-SA
4.0 and its license notice specifies [CC BY-SA 3.0 Unported](https://creativecommons.org/licenses/by-sa/3.0/).
The original notice credits Vassil Panayotov's [LibriSpeech corpus](https://www.openslr.org/12/)
under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The model
retains these upstream attribution and license notices.

Use `pwsh -NoProfile -File scripts/download-speakers.ps1 -Separation` for
explicit acquisition. A local copy can be supplied with `-SeparationFile`.
The [manifest](manifest.json) pins its SHA-256, revision and byte size.
See [separation](../../Docs/SEPARATION.md) for usage and limitations.
