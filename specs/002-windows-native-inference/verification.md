# Windows native verification

**Date** 2026-12-31 · **Spec** [002](spec.md) · [Reproduction commands](quickstart.md)

## Build

Windows 11 Enterprise x64, Intel Core i7-4790, AVX2 and FMA detected.
Rust and Cargo 1.101.0, rustup 1.29.4, MSVC 14.51.36231 and Windows SDK
10.0.28000.0. The installed stable toolchain and rustup were current.
The preflight verified the compiler, linker, SDK headers and x64 libraries.
The Rust program compiled, linked and printed `TinyAsr Windows x64 probe OK`.

The [build script](../../scripts/build-native.ps1) fetched the pinned
[upstream source](https://github.com/dkaraush/tinyasr/tree/c2e03f26442ab2e4b9e14c3919a85eede2f86d84),
verified 22 source files and the license against Git object IDs, and ran
`cargo rustc --offline --release --lib --features c-api --crate-type cdylib`.
A fresh temporary build completed successfully. No adapter was required.
The export check matched all 26 ASR declarations after excluding header comments.

The [project DLL](../../runtimes/win-x64/native/tinyasr.dll) reports API 10.
Its imports are `KERNEL32.dll`, `ntdll.dll`, `VCRUNTIME140.dll`,
`api-ms-win-core-synch-l1-2-0.dll` and the `api-ms-win-crt-*` API sets for
string, math, runtime and heap. The Windows host supplied these dependencies.
The [audit](../../Docs/UPSTREAM_API_AUDIT.md) records an earlier temporary build.
Use the digest below for this project artifact.

## Inputs and result

| Artifact | SHA-256 |
| --- | --- |
| `runtimes/win-x64/native/tinyasr.dll` | `2220c809b65bc77c6a46d25714061d85a2ab72a528b4c20593723c5fd91f0b50` |
| `models/fa/model.tzf` | `a80a02ad9ebf8d07b44ab748f7117a76406dab060b4db24d919095e4aab18d8e` |
| `models/fa/silero_vad.onnx` | `f6f4407b41e05e277e7f5cfd9b9ae957b1dfe763c6076a934734c0b448e09b31` |
| `tests/native/fixtures/persian-digits.wav` | `24721f6c5e8ceda9ce7ca4f6ed5d33482333a423b7ae9f72a8f538b953538680` |

The [fixture](../../tests/native/fixtures/README.md) is a 20-second, 320,000-sample
WAV assembled from ten real Persian digit recordings. Both runs loaded the project
DLL and the local asset pair, selected `fa` and used 4,096-sample chunks.

**Reference** یک دو سه چهار پنج شش هفت هشت نه صفر

**Native text** یک، دو، سه، چهار، پنج، شش، هفت، هشت، نه، صفر،

The comparison ignores comma and full-stop punctuation and checks ordered words.
Both processes returned identical text and timed words, with all ten labels matched.

| Run | Exit | Reference match | Models opened / released | Contexts opened / released |
| --- | ---: | --- | --- | --- |
| 1 | 0 | 10/10 | 1/1 | 1/1 |
| 2 | 0 | 10/10 | 1/1 | 1/1 |

## Failure checks

Each failure returned exit code 1 with a diagnostic. The counters record calls
made by the probe. They do not measure internal allocations.

| Case | Diagnostic | Models opened / released | Contexts opened / released |
| --- | --- | --- | --- |
| Missing recognizer | Model file cannot open | 0/0 | 0/0 |
| Missing VAD | VAD file cannot read | 0/0 | 0/0 |
| Invalid recognizer | Unrecognized TZF format | 0/0 | 0/0 |
| Truncated PCM after context creation | Truncated PCM data | 1/1 | 1/1 |
| Float WAV submitted directly | Unknown format 3 | 1/1 | 0/0 |
| Incorrect reference | Transcript differs from reference | 1/1 | 1/1 |

## Acceptance

- SC-001 and SC-006 — Clean DLL build and prerequisite probe passed.
- SC-002 and SC-003 — Both offline runs matched the reference. All acquired
  handles were released on every tested path.
- SC-004 — The quickstart provides the prerequisites, commands and fixture for
  reproduction. Both executions were on the same host. No second operator participated.
- SC-005 — The build checks toolchain compatibility, missing native prerequisites
  and available updates. The previous missing linker and SDK issues were resolved.

This verifies native digit recognition. General Persian speech accuracy, managed
integration and cross-platform deployment remain separate milestones.
