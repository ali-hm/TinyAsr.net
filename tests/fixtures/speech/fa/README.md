# Persian speech

The 25 scored WAV files contain real speech. The adjacent UTF-8 text files are the
corpus references. All audio is mono PCM16 at 16 kHz.

- **ManaTTS** — Eight excerpts from the [sample archive](https://github.com/MahtaFetrat/ManaTTS-Persian-Speech-Dataset/tree/5ee92110143b01cdf46ee27e0df1cb7ebb39a7f0/sample_data).
  The dataset creators and Nasl-e-Mana magazine released the recordings under
  [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). The
  [paper](https://aclanthology.org/2025.naacl-long.464/) identifies one female
  reader. Each `mana-<id>` file was converted from the original 44.1 kHz recording
  using FFmpeg with `-ac 1 -ar 16000 -c:a pcm_s16le`. References use the
  high-match transcript column of `metadata.csv`.
- **Neyshekar v6.1** — Seventeen volunteer recordings from [Zenodo](https://zenodo.org/records/22697896)
  by Ahmad Amirivojdan, Farzad Nadiri, Abolfazl Alizadeh and Shaghayegh Yaraghi.
  The dataset is [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).
  The original WAV files retain their names and bytes. Reference text comes from
  `dataset.json`. These clips include informal and formal Persian from multiple
  speakers. The released metadata for these clips provides speaker IDs without
  individual gender labels.

The separate [digit fixture](../../../native/fixtures/README.md) comes from PASR.


## Bilingual interview

[Wikimedia Strategy 2030 – Advocacy – Interview Mohsen Salek (FA)](https://commons.wikimedia.org/wiki/File:Wikimedia_Strategy_2030_-_Advocacy_-_Interview_Mohsen_Salek_(FA).webm)
by Anass (WMF), featuring Mohsen Salek and Anass Sedrati, is licensed under
[Creative Commons Attribution 3.0 Unported](https://creativecommons.org/licenses/by/3.0/).
[Original publication](https://www.youtube.com/watch?v=ZMjP1F4_4n0).

The file `wikimedia-advocacy-interview.wav` contains the interview audio
converted from the [Commons WebM](https://upload.wikimedia.org/wikipedia/commons/d/dc/Wikimedia_Strategy_2030_-_Advocacy_-_Interview_Mohsen_Salek_%28FA%29.webm)
with `ffmpeg -i input.webm -vn -ac 1 -ar 16000 -c:a pcm_s16le output.wav`.
The opening switches from Persian to English and back. Use this 4-minute,
52-second recording for listening and language-switch tests. It has no
reference transcript and is excluded from accuracy scoring.

SHA-256 `e25f951158c0446c6888a721319e29b6b5dfc621e8e62982053ac487d1675be7`
