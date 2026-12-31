# TinyASR upstream API audit

**Reviewed** 2026-12-31 · [Spec 001](../specs/001-upstream-api-audit/spec.md)

## Decision and evidence

Use TinyASR's existing C ABI directly. The public header covers model loading, reuse,
language selection, streamed audio, recorded files, timed words and cleanup. The SDK
needs a shared build of those exports. The upstream desktop manifest builds a static
library by default. No Rust adapter is justified by the required operations at this revision.

The audit is based on pinned source and repository metadata. The Windows build and
Persian model load were verified below. Real speech and other platforms require
the smoke tests in
[002](../specs/002-windows-native-inference/spec.md) and
[007](../specs/007-cross-platform-packaging/spec.md).

- Engine [dkaraush/tinyasr at `c2e03f26442ab2e4b9e14c3919a85eede2f86d84`](https://github.com/dkaraush/tinyasr/tree/c2e03f26442ab2e4b9e14c3919a85eede2f86d84).
- Models [TelegramMessenger/TinyASR at `0b8ad96c026b90e3d47e20fa2b3d7b0c87a68239`](https://huggingface.co/TelegramMessenger/TinyASR/tree/0b8ad96c026b90e3d47e20fa2b3d7b0c87a68239).
- Both revisions came from `git ls-remote <repository> HEAD`. Use these exact commits
  for reproduction. Recheck the ABI, model formats and download digests after any update.

## Build and platform requirements

[Cargo.toml](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/Cargo.toml) declares package `tinyasr` 0.1.0, Rust edition 2024,
no external Cargo dependencies, default `std` and opt-in `c-api`. The library API
reports **10** through `tinyasr_version()` in [src/lib.rs](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/src/lib.rs).
Check this value before loading models. Package and ABI versions differ.

The [upstream build instructions](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/README.md) use
`cargo build --release --features c-api`. Keep default features for file paths,
threading and runtime CPU detection. Release uses optimization level 3, thin LTO,
one codegen unit and abort-on-panic. The manifest declares `rlib` and `staticlib`.
Expect `tinyasr.lib` on MSVC or `libtinyasr.a` on Unix, plus a Rust library.
P/Invoke requires a loadable shared library.

For the desktop build, test `cargo rustc --release --lib --features c-api --crate-type cdylib`
from the pinned source. Verify the resulting file, dependencies and symbols before
packaging. If the toolchain rejects the override, use a reproducible manifest-only
change to select `cdylib` in the build copy. Preserve the upstream implementation.
[web/build.sh](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/web/build.sh) builds the WebAssembly demo and has separate
nightly and SIMD options. The desktop path uses stable Rust.

| Target | Expected shared output | Verification required |
| --- | --- | --- |
| Windows x64 | `tinyasr.dll` | MSVC x64 linker and Windows SDK, exports, dependent DLLs and offline load |
| Linux x64 | `libtinyasr.so` | Native linker, dynamic dependencies, libc compatibility and offline load |
| macOS ARM64 | `libtinyasr.dylib` | Apple toolchain, architecture, dynamic dependencies and offline load |
| macOS x64 | `libtinyasr.dylib` | Intel toolchain and actual Intel runtime test before advertising support |

All 22 source files used for the check matched the pinned Git object IDs.
`cargo check --offline --release --features c-api` passed on Rust 1.101.0.
The shared-library command reached linking before the Windows tools were installed.

The Linux and macOS names are build expectations pending artifact inspection. Inspect imports with `dumpbin /DEPENDENTS`,
`readelf -d` or `otool -L` on the respective target. Confirm the 26 ASR exports below.
The native code has no required GPU, Python or external ONNX runtime.
[src/onnx.rs](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/src/onnx.rs) and [src/vad.rs](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/src/vad.rs) read and evaluate
the VAD weights directly.

[src/kernels.rs](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/src/kernels.rs) checks x86 features at runtime. AVX2 requires FMA
and the AVX-512 path requires additional feature flags. AVX and SSE2 fallbacks exist.
ARM64 uses NEON and checks dot-product and i8mm support. Keep the baseline portable.
For the i7-4790, check whether the host exposes AVX2 and FMA. Verify the
selected path on that machine before making performance claims.

## Model inventory and compatibility

The [model card](https://huggingface.co/TelegramMessenger/TinyASR/blob/0b8ad96c026b90e3d47e20fa2b3d7b0c87a68239/README.md) and
[upstream language table](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/web/index.html) identify these initial downloads.
The hashes are SHA-256 values from the [pinned model metadata](https://huggingface.co/api/models/TelegramMessenger/TinyASR/tree/0b8ad96c026b90e3d47e20fa2b3d7b0c87a68239/models)
for the **compressed** bytes. Select a single catalog revision. The source repository
and model repository have different compressed sizes for Persian and Arabic.

| Asset | Selectable languages or role | Compressed bytes | SHA-256 |
| --- | --- | ---: | --- |
| [ar.tzf.gz](https://huggingface.co/TelegramMessenger/TinyASR/resolve/0b8ad96c026b90e3d47e20fa2b3d7b0c87a68239/models/ar.tzf.gz) | ar and dialects | 31288180 | `ab77dcb6a17fd2b4b0d0ecf1534f6b1147ab28dbabcd6e5a4c4340bdd5eeb4e3` |
| [en-es-it-pt.tzf.gz](https://huggingface.co/TelegramMessenger/TinyASR/resolve/0b8ad96c026b90e3d47e20fa2b3d7b0c87a68239/models/en-es-it-pt.tzf.gz) | es, it, pt | 32201841 | `7f2dcfcf16abd076769291aff538afa48ae08697c1ec69b90c7b9896f28b2e20` |
| [en-ru-uk.tzf.gz](https://huggingface.co/TelegramMessenger/TinyASR/resolve/0b8ad96c026b90e3d47e20fa2b3d7b0c87a68239/models/en-ru-uk.tzf.gz) | en, ru, uk | 33400935 | `5215d4e6c90b9c119f1267862d83833ba5b6ea9c28c5df4ebefe4265e26f2f53` |
| [fa.tzf.gz](https://huggingface.co/TelegramMessenger/TinyASR/resolve/0b8ad96c026b90e3d47e20fa2b3d7b0c87a68239/models/fa.tzf.gz) | fa | 35815690 | `88dce8f9af55e337f325834222808017fe5764a35e5a8ac52375b4779808e71f` |
| [fr-de.tzf.gz](https://huggingface.co/TelegramMessenger/TinyASR/resolve/0b8ad96c026b90e3d47e20fa2b3d7b0c87a68239/models/fr-de.tzf.gz) | fr, de | 32274593 | `bad824503ae2250abab9004e36e863746e540209e01200a2294314e185a6b226` |
| [silero_vad.onnx.gz](https://huggingface.co/TelegramMessenger/TinyASR/resolve/0b8ad96c026b90e3d47e20fa2b3d7b0c87a68239/models/silero_vad.onnx.gz) | Required VAD | 1936861 | `4f4fd094f7d05a852d037c5c190c91fd2c0b87047f4f788da63ad7322e7fbc13` |

**Persian setup requires both** `fa.tzf.gz` and `silero_vad.onnx.gz`. The
[local installation](../models/README.md) uses the engine repository revision for
both archives. The table above describes the separate model catalog. Verify
each digest, decompress to a staging directory and validate the pair before switching
the active installation. Preserve the previous working set on failure. The caller
supplies uncompressed files. The recognizer accepts TZF1 through TZF7 according to
[src/model.rs](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/src/model.rs). The VAD loader expects Silero v5 or v6 ONNX
weights for the 16 kHz branch. Both memory and path loaders reject a missing VAD.
There is no disable switch. The 512-sample VAD frame is internal.

For English use `en-ru-uk`. The web demo omits English from `en-es-it-pt`, but
the loaded model reports `en, es, it, pt`. The [installed pack inventory](../models/README.md)
records the actual language lists for all five GitHub packs. The model repository also lists `en-fa.tzf.gz`, but the
pinned demo does not select it. Exclude it from defaults pending a load and language
enumeration test. At runtime use the loaded model's language list as authoritative.
Language matching is case-insensitive. Use the exact variant code where relevant.

Optional paragraph formatting uses uncompressed TPAR4 through the paragraph setters.
Automatic language detection is a separate [tinylid API](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/include/tinylid.h)
with its own model. Neither is required for explicit Persian transcription.
No automatic download or language guessing belongs in engine creation.

The [engine license](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/LICENSE) and model card identify Apache 2.0 for TinyASR
and the quantized models. The model card separately identifies Silero VAD as MIT.
Retain applicable licenses and notices with distributed binaries and document changes.
Keep model downloads separate. Review third-party terms before redistributing assets.
The SDK's [root Apache 2.0 license](../LICENSE) applies to project-owned work.

## Native contract

The [public C header](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/include/tinyasr.h) and [Rust exports](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/src/ffi.rs)
have the same 26 ASR function names. The signatures below are from that header.
Rust uses `extern "C"`. Use the platform C convention, opaque owning handles,
pointer-sized unsigned lengths for `size_t`, 32-bit unsigned values for `uint32_t`,
32-bit signed integers for C `int`, and 32-bit floats for `float`. A clock callback
returns a 64-bit double. These APIs use UTF-8, NUL-terminated strings.

```c
typedef struct tinyasr_models tinyasr_models;
typedef struct tinyasr_session tinyasr_session;
typedef struct tinyasr_file tinyasr_file;

uint32_t tinyasr_version(void);

tinyasr_models *tinyasr_load(const uint8_t *asr, size_t asr_len, const uint8_t *vad, size_t vad_len, char *err,
                             size_t err_len);
tinyasr_models *tinyasr_load_file(const char *asr_path, const char *vad_path, char *err, size_t err_len);
int tinyasr_set_para(tinyasr_models *m, const uint8_t *para, size_t para_len, char *err, size_t err_len);
int tinyasr_set_para_file(tinyasr_models *m, const char *para_path, char *err, size_t err_len);
void tinyasr_free(tinyasr_models *m);
uint32_t tinyasr_chunk_ms(const tinyasr_models *m);
uint32_t tinyasr_lang_count(const tinyasr_models *m);
const char *tinyasr_lang(const tinyasr_models *m, uint32_t i);

typedef void (*tinyasr_task)(void *ctx, size_t i);
typedef void (*tinyasr_parallel_for)(void *user, size_t n, tinyasr_task task, void *ctx);
void tinyasr_set_threads(tinyasr_models *m, uint32_t threads);
void tinyasr_set_parallel_for(tinyasr_models *m, tinyasr_parallel_for parallel_for, void *user, uint32_t threads);

tinyasr_session *tinyasr_session_new(const tinyasr_models *m, const char *lang, double (*clock)(void), uint32_t beam,
                                     int low_cpu, char *err, size_t err_len);
const char *tinyasr_session_push(tinyasr_session *s, const float *pcm, size_t n);
const char *tinyasr_session_finish(tinyasr_session *s);
const char *tinyasr_session_lang(const tinyasr_session *s);
void tinyasr_session_set_context(tinyasr_session *s, const char *title, const char *description,
                                 const char *caption, float score);
void tinyasr_session_free(tinyasr_session *s);

tinyasr_file *tinyasr_file_new(const tinyasr_models *m, const char *lang, uint32_t beam, char *err, size_t err_len);
void tinyasr_file_set_context(tinyasr_file *f, const char *title, const char *description,
                              const char *caption, float score);
void tinyasr_file_push(tinyasr_file *f, const float *pcm, size_t n);
void tinyasr_file_finish(tinyasr_file *f);
const char *tinyasr_file_lang(const tinyasr_file *f);
const char *tinyasr_file_next(tinyasr_file *f);
float tinyasr_file_progress(const tinyasr_file *f);
float tinyasr_file_position(const tinyasr_file *f);
void tinyasr_file_free(tinyasr_file *f);
```

## Ownership, errors and execution

- `tinyasr_load_file` reads UTF-8 paths, streaming recognizer tensors from disk.
  The memory loader copies both inputs. Release caller buffers after return.
  Both return a new model handle or NULL. The caller owns the optional writable
  error buffer. Its capacity includes the terminator. The implementation truncates
  at UTF-8 boundaries. Initialize it before each call and copy diagnostics on failure.
- `tinyasr_set_para` and `tinyasr_set_para_file` return 1 for success or 0 for
  failure. Null data or an empty path disables paragraphing. Configure before
  creating a session or file. Set threads while the model is idle. Zero or one uses
  no additional native workers. A custom parallel callback must complete every
  task before returning and must not re-enter TinyASR. Prefer the built-in pool.
- `tinyasr_lang_count` and `tinyasr_lang` enumerate codes by zero-based index.
  Out-of-range lookup returns NULL. Language pointers belong to the model.
  `tinyasr_chunk_ms` reports model timing in milliseconds. The file API accepts arbitrary chunk sizes. A recognition accepts one nonempty language code, never a list.
- Each file or session owns independent recognition state and borrows the model.
  Keep a strong lifetime reference to the parent for the whole operation.
  Serialize calls on each individual object. A read-only model can serve separate
  recognition objects. Bound concurrent requests separately from native threads.
  Free each child once, then free the model. Never free borrowed strings.
- JSON pointers are valid only until the next call on that object. Copy immediately.
  Language strings remain valid while the model is loaded. Audio pointers must
  remain valid for the duration of each synchronous push. Use sample counts, not
  byte counts. Validate inputs before crossing the boundary. The release profile
  aborts on panic, so managed exception handling cannot recover a native abort.
- Constructors report NULL with diagnostics for invalid configuration or language.
  Several operations return void. No universal status code, last-error getter or
  native cancellation function exists. Map only verified failures. On cancellation,
  stop submitting chunks, wait for the in-flight call and release the child safely.
  Keep native execution off the UI thread.

## Recorded audio and streaming

Both paths accept mono 16 kHz float32 PCM in the range −1 to +1. WAV parsing,
conversion, resampling, validation, asynchronous orchestration and result assembly
belong to the SDK. There is no native WAV path argument. The
[Rust example](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/src/lib.rs) demonstrates loading both models, creating a
session, pushing samples and finishing. The [web client](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/web/index.html)
demonstrates language selection.

**Recorded files** use [src/file.rs](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/src/file.rs). Create a file object per
request with the loaded model and language. Beam zero uses the default of four.
Push bounded chunks and drain `tinyasr_file_next` until NULL after each push.
NULL means no piece is currently available. Call `tinyasr_file_finish` once,
then drain again until NULL. Release with `tinyasr_file_free` even on failure.
The implementation drains old audio from a sliding window. Its memory estimate
is upstream guidance. Measure the SDK and native paths on the one-hour fixture.

Each available piece is a JSON array of timed words. The serializer emits
`text`, `start`, `end` in seconds with two decimal places for times, and optional
`join: true` to suppress the preceding space. Preserve Unicode and half-spaces.
The file position is decoded seconds. Progress is relative to audio already
submitted and can change as new audio arrives. Both return −1 for a null handle.
A whole-file percentage requires the SDK to know total input duration.
No separate sentence-segment or per-word confidence contract is established.

**Streaming** uses [src/session.rs](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/src/session.rs). Create a session with
one language, optional monotonic clock in seconds, beam and low-CPU flag.
Use a null clock initially. A supplied callback must survive the session.
Push samples in order, consume the array returned by every push, and process
the final array from finish before freeing the session. A null result on a
valid session is unexpected. An empty array contains no updates.

| Event | Consumer behavior |
| --- | --- |
| `partial` | Replace prior tentative text with the new open words and tail. |
| `commit` | Append committed words once and retire the corresponding provisional text. |
| `replace` | Replace all committed session words at finish when paragraph formatting is active. |
| `eou` | Record end-of-turn time and probability. This is not a word confidence score. |

The file and session context setters accept optional title, description and caption
with a bias score. They are outside the initial SDK surface. Neither mode needs
an adapter for the requested recognition flow. Expose optional behavior only
after the corresponding real tests pass.

## Windows x64 verification

On 2026-12-31 the minimal Rust probe compiled, linked and ran with Rust 1.101.0,
MSVC 14.51.36231 and Windows SDK 10.0.28000.0. The shared-library command above
then built `tinyasr.dll` in a temporary directory from the verified source.
The DLL SHA-256 was
`9fe55d75a29e6116cd3e4117d2f22ee2885a32cc0430acbbcc2aed955bcdfc0e`.

The export list matched all 26 ASR header functions and also included 13 tinylid
exports. The imports included KERNEL32, ntdll, Windows synchronization and CRT
API sets, and VCRUNTIME140.dll. Verify the Visual C++ runtime on deployment hosts.

A temporary Python ctypes process loaded the DLL and the [local Persian assets](../models/README.md).
The library reported API version 10 and exactly one language, `fa`. The process
created a Persian file context and freed it before releasing the model. This
verified loading and ownership order. A real speech fixture remains necessary
to validate recognition. Python was used only for the local probe.

## Acceptance evidence and remaining checks

- **001** covers the source and model pins, contract inventory, languages, asset
  requirements, build choices and platform evidence. A reviewer can reproduce the
  Persian path by following the two pinned asset links, the load contract, the
  file drain loop and the child-before-parent release order.
- **002** must reproduce the Windows build and run the real Persian transcription
  smoke test with a licensed fixture and recorded expected words.
- **003–006** must verify managed ownership, streaming replay, long-file behavior,
  accuracy and comparative benchmarks. **007** must verify each advertised
  platform and embedding mode. Platform and performance claims require execution evidence.

## TinyLID addendum

The [pinned header](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/include/tinylid.h)
and [Rust ABI](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/src/lid/ffi.rs)
were checked against both deployed shared libraries. The header Git blob is
`67c2980ec9ce21c59df2096e2b38519986e9a090`. Desktop Cdecl imports used by
the SDK are listed below.

```c
TinylidModel *tinylid_load(const uint8_t *model, size_t len);
void tinylid_free(TinylidModel *m);
int32_t tinylid_set_vad(TinylidModel *m, const uint8_t *vad, size_t len);
uint32_t tinylid_num_languages(const TinylidModel *m);
const char *tinylid_language(const TinylidModel *m, uint32_t i);
int64_t tinylid_speech(const TinylidModel *m, const float *audio, size_t n, float *out);
int32_t tinylid_predict(const TinylidModel *m, const float *audio, size_t n,
                        uint32_t sample_rate, int32_t exact, float *probs_out);
```

Loading copies the bytes and returns null for an invalid model. Set VAD before
sharing the immutable handle. VAD copies the bytes, returning zero on success.
Language names are borrowed until model release. The native speech filter writes
at most n samples into a separate caller buffer and returns their count or -1.
Prediction requires an output float per class and returns zero on success.
Use fast mode with exact=0. The [Rust implementation](https://github.com/dkaraush/tinyasr/blob/c2e03f26442ab2e4b9e14c3919a85eede2f86d84/src/lid/mod.rs)
caps prediction at 30 seconds. VAD removes short sounds below 250 ms, adds
200 ms padding around speech and concatenates ranges. That output has no
source offsets. The SDK therefore retains original windows for recognition.

The native `tinylid_detect` convenience call returns one candidate and may
redistribute probability to related languages when candidates are restricted.
The SDK uses unrestricted prediction to preserve `other` and unavailable codes.
The loaded model reports 79 classes, including `other`. The [detector guide](LANGUAGE_DETECTION.md)
covers the resulting status and timing semantics.
