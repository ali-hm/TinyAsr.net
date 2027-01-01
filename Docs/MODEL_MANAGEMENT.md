# Model management

Each pack requires the recognizer and Silero VAD. Use the [inventory](../models/README.md)
for paths and license links. TinyASR models use Apache 2.0 and Silero VAD uses MIT.
The [manifest](../models/manifest.json) pins archive and expanded hashes, sizes,
source revision and language codes.

| Language | Pack |
| --- | --- |
| Persian | fa |
| English | en-ru-uk or en-es-it-pt |
| German | fr-de |
| Arabic | ar |
| Italian | en-es-it-pt |

The SDK checks installed model and VAD pairs against the manifest.
`ModelCatalog.ResolvePath` prefers `en-ru-uk` for English and uses
`en-es-it-pt` if it is the only valid choice. The installer continues
to select `en-ru-uk` for a new English download.

## External directories and downloads

The SDK and CLI default to `./models` under the working directory.
Use CLI `--root DIR` or set SDK `ModelRoot` or `ModelRoots` to search directories in order. A root can
contain pack subdirectories or the model and VAD directly. TinyLID accepts
a detector directory or a root containing `lid`. Speaker tools accept
individual model directories or a root containing `speakers`.

For the SDK, opt in with `DownloadMissingModels = true`. For TinyLID and
speaker factories pass `downloadMissingModels: true`. A missing asset goes
into the first directory. The installer uses pinned upstream files and can
retry unavailable sources from the [GitHub mirror](https://github.com/ali-hm/TinyAsr.net/tree/main/models).
A digest mismatch stops installation. The default SDK behavior is offline.

## Install

From the repository root, build the CLI and request a language explicitly.
The example installs Persian into a separate directory. To acquire the other
packs use the same command with `en`, `de`, `ar` or `it` in place of `fa`.

```powershell
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- models install --root obj/cli-setup --language fa --json
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- models --root obj/cli-setup
dotnet run --project src/TinyAsr.Cli -c Release --no-build -- transcribe --root obj/cli-setup --language fa --input tests/native/fixtures/persian-digits.wav
```

Installation verifies compressed hashes before decompression, then verifies
both expanded files and the native language list before publishing. A valid
pair is reused offline. The output path identifies the active model.
For custom paths use `TinyAsrOptions.ModelPath` and optionally `VadModelPath`.
The VAD path override is optional. The VAD itself is required.

## Updates and repair

Run the [model tool](../specs/004-model-pack-management/quickstart.md) with
`check` to compare pinned and upstream assets. Review any new revision and
update the manifest after compatibility testing. The installer writes a complete
pair under `.versions/<id>`, then atomically replaces the `current` pointer.
A failed or cancelled install leaves the previous pair active. Retry the
explicit install to recover. If a pointer was damaged, use a fresh root to
install a verified pair and point the application there. Avoid deleting a
pack used by a running engine.

For a missing or invalid model, verify both files and select the correct
language code. Use `ModelCatalog.ResolvePath` with a versioned root instead
of assuming a flat file. `ModelCatalog.List` inspects installed packs offline.


For automatic detection install the optional TinyLID pair separately with
`models install-lid`. Its archive participates in the read-only update check.
See [language detection](LANGUAGE_DETECTION.md) for routing and confidence limits.
