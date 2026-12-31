# TinyAsr.NET local models

Persian recognition requires both files below. The native loader reads uncompressed
files. Keep the two assets together and select language `fa`.

| Local file | Official compressed download | SHA-256 of download |
| --- | --- | --- |
| `fa/model.tzf` | [Persian recognizer](https://raw.githubusercontent.com/dkaraush/tinyasr/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/models/fa.tzf.gz) | `aaec798b1752cac92070a21f76ade1eb5773d118990345006f92891978a81514` |
| `fa/silero_vad.onnx` | [Silero VAD](https://raw.githubusercontent.com/dkaraush/tinyasr/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/models/silero_vad.onnx.gz) | `4f4fd094f7d05a852d037c5c190c91fd2c0b87047f4f788da63ad7322e7fbc13` |

This checkout uses the pinned TinyASR engine repository for both downloads.
The Persian archive in the separate model catalog has a different digest.
Use the links above to reproduce the installed files.

| Uncompressed file | Bytes | SHA-256 |
| --- | ---: | --- |
| `fa/model.tzf` | 40114515 | `a80a02ad9ebf8d07b44ab748f7117a76406dab060b4db24d919095e4aab18d8e` |
| `fa/silero_vad.onnx` | 2204103 | `f6f4407b41e05e277e7f5cfd9b9ae957b1dfe763c6076a934734c0b448e09b31` |

Download both files into a temporary directory. Compare each compressed file's
SHA-256 with the table before decompressing. For example, use
`Get-FileHash -Algorithm SHA256 .\fa.tzf.gz` in PowerShell or
`sha256sum fa.tzf.gz` in a shell. Extract the gzip streams and place the
uncompressed files at the paths above only after both checks pass.

The [pinned model card](https://huggingface.co/TelegramMessenger/TinyASR/blob/0b8ad96c026b90e3d47e20fa2b3d7b0c87a68239/README.md)
identifies Apache 2.0 for TinyASR models and MIT for Silero VAD. The
[upstream audit](../Docs/UPSTREAM_API_AUDIT.md) lists additional language packs.
The model files are visible to Git. Keep them unstaged and out of commits and
default NuGet packages. Each checkout needs its own local copies.
