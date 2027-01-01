# Research

## Model selection

**Decision** Use the [pinned Conv-TasNet export](https://huggingface.co/welcomyou/convtasnet-libri2mix-16k-onnx/tree/da50e0fa7789356790994bc898290134fef5d42d).
**Rationale** The two-source 16 kHz model is compact and works with the CPU
runtime. Verify both the shape and the checksum before running. Attribute the
original model and export separately.

## Windowing and validation

Use four-second blocks, a two-second overlap, correlation-based track alignment
and a complementary crossfade. Preserve the final frame count. Retain the
source start as metadata. Stage the pair in a new directory and publish it
only when both files are complete. Report weak alignment evidence.

## Reference data

Compare permutation-matched output with the original sources of a controlled
mixture using [SI-SDR](https://arxiv.org/abs/1811.02508). Use 552–560 seconds
of the meeting, including B and D at 553.78–558.06. Use 10–18 seconds of
the interview, including an estimated overlap near 13.7 seconds. These
recordings have no isolated reference tracks in the project.
