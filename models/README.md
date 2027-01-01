# TinyAsr.NET model packs

The repository includes five verified TinyASR packs. Each directory includes
`model.tzf` and `silero_vad.onnx`. Both files are required for recognition.
The [manifest](manifest.json) records the source revision, language codes reported
by the Windows DLL, compressed and uncompressed SHA-256 digests and file sizes.

| Requested language | Local recognizer | Other selectable codes |
| --- | --- | --- |
| ar | `ar/model.tzf` | ar-EG, ar-Levantine, ar-Gulf, ar-IQ, ar-MA, ar-DZ, ar-TN, ar-LY, ar-SD, ar-YE, ar-MR |
| it | `en-es-it-pt/model.tzf` | en, es, pt |
| en | `en-ru-uk/model.tzf` | ru, uk |
| fa | `fa/model.tzf` | None |
| de | `fr-de/model.tzf` | fr |

For Persian use `models/fa/model.tzf` with `models/fa/silero_vad.onnx`. The English
pack is `en-ru-uk`. English is also selectable in `en-es-it-pt` according to
the loaded model, although the upstream web demo lists only Spanish, Italian and
Portuguese for that pack. The native language list takes precedence.

## Reproduce the assets

Use the [pinned TinyASR source tree](https://github.com/dkaraush/tinyasr/tree/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/models).
Download the corresponding `<pack>.tzf.gz` and [silero_vad.onnx.gz](https://raw.githubusercontent.com/dkaraush/tinyasr/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/models/silero_vad.onnx.gz)
into temporary storage. Check the compressed hashes in the manifest, decompress
the files and verify their uncompressed hashes before installing the pair.
Use `Get-FileHash -Algorithm SHA256` in PowerShell or `sha256sum` in a shell.
The separate Hugging Face catalog has different compressed hashes for Persian and
Arabic. Reproduce this checkout using the pinned GitHub revision.

TinyASR recognizers use [Apache 2.0](../runtimes/win-x64/native/TinyASR-LICENSE.txt)
and Silero VAD uses [MIT](Silero-VAD-LICENSE.txt). See the
[model card](https://huggingface.co/TelegramMessenger/TinyASR/blob/0b8ad96c026b90e3d47e20fa2b3d7b0c87a68239/README.md)
and [upstream audit](../Docs/UPSTREAM_API_AUDIT.md). The default NuGet package
requires separate model deployment.

## Setup and updates

Use the [model tool](../specs/004-model-pack-management/quickstart.md) to list
local packs, check upstream changes or install the approved revision. The check
is read-only. Installation verifies both files and publishes the pair together.
When a different revision appears, review its compatibility and license, update
the pinned manifest and rebuild the tool before applying the new assets.


## Optional TinyLID

The detector in `lid/tinylid.bin` uses `lid/silero_vad.onnx`. Its
[archive](https://raw.githubusercontent.com/dkaraush/tinyasr/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/models/tinylid.bin.gz)
comes from the same pinned revision as the recognizers and is covered by the
[upstream Apache 2.0 license](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/README.md#license).
The [manifest](manifest.json) records compressed and expanded hashes. The VAD
is the same MIT-licensed file as in the other packs. Use
`models install-lid` to acquire the pair. See [language detection](../Docs/LANGUAGE_DETECTION.md).


## Speaker analysis

See [speaker assets](speakers/README.md) for the separately verified
segmentation and embedding models, license terms and acquisition steps.
