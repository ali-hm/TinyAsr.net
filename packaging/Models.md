# TinyASR model assets

Install [AliHm.TinyAsr](https://www.nuget.org/packages/AliHm.TinyAsr)
with the desired language package. Packages copy their own model and Silero
VAD to the application's `models` directory during build and publish.
Use `ModelCatalog.ResolvePath(Path.Combine(AppContext.BaseDirectory, "models"), language)`
to locate the recognizer. The optional Lid package supplies TinyLID for
`TinyAsrLanguageDetector.CreateAsync`.

The [model inventory](https://github.com/ali-hm/TinyAsr.net/blob/main/models/README.md)
lists the available codes. The included manifest identifies the exact
[upstream revision](https://github.com/dkaraush/tinyasr/tree/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/models)
and hashes. TinyASR and TinyLID are under Apache 2.0. Silero VAD is under MIT.
Both license texts are included.
