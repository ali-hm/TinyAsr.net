# Research

## Voice evidence

**Decision** Match the two estimates against the diarization centroids within
each overlap. Preserve uncertain cases as mixed. The [full interview](../011-speaker-separation/verification.md)
demonstrated track changes. A fixed track-to-person map would misattribute speech.

## Language and identity

**Decision** Keep per-turn TinyLID evidence and use explicit language only
when supplied. The [upstream language contract](https://github.com/dkaraush/tinyasr/blob/main/include/tinylid.h)
selects one language per prediction. An entire recording can include switches.
Use caller-supplied names because voice clustering establishes local labels.
The [AMI introductions](../../tests/fixtures/speech/en/ami-es2002a-full.tsv)
and [interview credits](../../tests/fixtures/speech/fa/README.md) support the test mappings.
