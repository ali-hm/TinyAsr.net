# Verification

Windows 11 Enterprise 10.0.26300, Intel Core i7-4790 (4 cores, 8 logical processors),
27.9 GiB visible RAM, Intel HD 4600 and Quadro P600 present. CPU-only runs, AVX2
and FMA available. .NET SDK 10.0.402, runtime 10.0.13, Rust 1.101.0.
The reference CPU matched. The machine had additional memory and a discrete GPU.

## Recognition and lifetime

Release build and unit checks passed. The normal integration suite passed the
missing and invalid asset cases, two Persian files, memory and stereo conversion,
a UI synchronization context, cancellation and reuse, disposal, simultaneous
contexts, independent engines, model switching, offline reuse and failed update
rollback. One model load and one release covered the repeated requests. The live
session suite passed at both block sizes, including VAD, cancellation and shutdown.
An isolated working directory without the Persian assets reported SKIP with missing
paths and exit code 2. All required assets were present for the actual runs.

| WAV | PCM16 mono buffers | Peak process working set | Transcript UTF-8 bytes |
| --- | ---: | ---: | ---: |
| 20 seconds | 24,576 | 171,302,912 | 81 |
| One hour | 24,576 | 204,500,992 | 14,759 |

The hour repeated the PASR recording 180 times. All 1,800 words appeared in order
across chunk boundaries in 238 seconds. Peak audio buffers across formats were
131,328 bytes. Process peaks are cumulative and include model and result storage.
The separate cancellation test interrupted an active file between blocks, cancelled
a queued request and recognized another file on the same engine.

## Accuracy

[Speech sources](../../tests/fixtures/speech/README.md) and [raw results](quality.json)
identify the corpus and references. All five packs passed offline recognition.
Arabic has two labeled keywords. The separate AMI meeting run returned 2,154 words
for 21:12.64 and 338 for 3:00. Speaker labels are source annotations.

Word and character error rates use summed edit distances divided by summed reference
counts. Raw scoring uses whitespace-delimited tokens and Unicode scalars including
spaces. Normalization uses NFC, lower case, Persian yeh and kaf, ASCII digits,
removal of half-spaces, punctuation and marks, and collapsed whitespace.
The noise variant uses seed 621 and uniform additive noise within ±0.02.

| Category | Clips | Raw WER | Raw CER | Normalized WER | Normalized CER |
| --- | ---: | ---: | ---: | ---: | ---: |
| Formal | 13 | 16.00% | 3.29% | 8.05% | 1.56% |
| Numbers | 2 | 5.56% | 6.33% | 5.56% | 6.49% |
| Names | 3 | 11.11% | 2.26% | 7.41% | 0.79% |
| Code switching | 4 | 28.95% | 12.69% | 21.05% | 10.53% |
| Conversational | 3 | 0% | 0% | 0% | 0% |
| Noise | 1 | 18.18% | 3.92% | 9.09% | 2.00% |
| Overall | 26 | 15.25% | 4.31% | 8.84% | 2.80% |

For this fixed corpus use the observed counts as regression limits. Review increases
above 45 raw word or 66 raw character errors, or 26 normalized word or 41 normalized
character errors. Rebaseline explicitly when the reference corpus changes.

## CPU measurements

[Full records](benchmarks.json) include hashes, configuration, first batch, five
measured batches after one warm-up, and per-request timing. Each configuration runs
in a fresh process with one shared Persian model and the same 6.78-second input.
The direct path uses C ABI file contexts and the same JSON parser. The SDK uses
TranscribeAsync. Both returned the same text. Peak concurrency reached the submitted
count. Mean latency covers each request. RTF is processing time divided by audio
duration. Queue and dispatch time is the residual between latency and processing,
including scheduling and continuation overhead. CPU is process time divided by wall
time and eight logical processors. No speedup is inferred from this short run.

| Path | Threads | Requests | Init ms | First batch ms | Mean ms | Queue + dispatch ms | RTF | CPU |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Native | 1 | 1 | 268 | 808 | 742 | 0.07 | 0.110 | 12.5% |
| SDK | 1 | 1 | 273 | 779 | 746 | 0.07 | 0.110 | 12.7% |
| Native | 1 | 2 | 273 | 793 | 1193 | 0.95 | 0.176 | 23.4% |
| SDK | 1 | 2 | 280 | 877 | 895 | 0.15 | 0.132 | 24.2% |
| Native | 4 | 1 | 508 | 483 | 423 | 0.06 | 0.062 | 34.5% |
| SDK | 4 | 1 | 267 | 372 | 360 | 0.08 | 0.053 | 37.9% |
| Native | 4 | 2 | 377 | 954 | 755 | 0.52 | 0.111 | 43.5% |
| SDK | 4 | 2 | 278 | 706 | 627 | 0.26 | 0.093 | 46.7% |

Peak working sets ranged from 99.2 to 116.7 MB for the original DLL. The diagnostic
build counted successful Rust allocations, including reallocations at their new size.
For one thread and one request both paths averaged 30,683 allocations and 127,810,068
requested bytes per batch. These totals count allocation traffic. Managed bytes use
process-wide GC deltas including runner work. Exact managed object counts and native
allocations outside Rust remain unmeasured. Privileged heap tracing was unavailable.
