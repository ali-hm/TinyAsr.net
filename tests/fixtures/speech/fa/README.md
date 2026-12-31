# Persian speech

The 18 WAV files contain real speech. The adjacent UTF-8 text files are the
corpus references. All audio is mono PCM16 at 16 kHz.

- **ManaTTS** — Eight excerpts from the [sample archive](https://github.com/MahtaFetrat/ManaTTS-Persian-Speech-Dataset/tree/5ee92110143b01cdf46ee27e0df1cb7ebb39a7f0/sample_data).
  The dataset creators and Nasl-e-Mana magazine released the recordings under
  [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). The
  [paper](https://aclanthology.org/2025.naacl-long.464/) identifies one female
  reader. Each `mana-<id>` file was converted from the original 44.1 kHz recording
  using FFmpeg with `-ac 1 -ar 16000 -c:a pcm_s16le`. References use the
  high-match transcript column of `metadata.csv`.
- **Neyshekar v6.1** — Ten volunteer recordings from [Zenodo](https://zenodo.org/records/22697896)
  by Ahmad Amirivojdan, Farzad Nadiri, Abolfazl Alizadeh and Shaghayegh Yaraghi.
  The dataset is [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).
  The original WAV files retain their names and bytes. Reference text comes from
  `dataset.json`. These clips include informal and formal Persian from multiple
  speakers. The released metadata for these clips provides speaker IDs without
  individual gender labels.

The separate [digit fixture](../../../native/fixtures/README.md) comes from PASR.
