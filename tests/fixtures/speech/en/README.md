# English speech and meetings

- **JFK** — John F. Kennedy's [inaugural address](https://www.jfklibrary.org/archives/other-resources/john-f-kennedy-speeches/inaugural-address-19610120),
  January 20, 1961. The [source WAV](https://github.com/ggml-org/whisper.cpp/blob/c331e9ca30b539cb5104150cabd654b6d6cd011c/samples/jfk.wav)
  is unchanged. The source repository's MIT notice is in [SOURCE-LICENSE.txt](SOURCE-LICENSE.txt).
  The adjacent transcript covers the recorded excerpt.
- **AMI Meeting Corpus** — The [AMI consortium](https://groups.inf.ed.ac.uk/ami/)
  publishes the [recordings and annotations](https://groups.inf.ed.ac.uk/ami/download/)
  under [CC BY 4.0](https://groups.inf.ed.ac.uk/ami/corpus/license.shtml).
  The excerpts use the mixed headset recordings. Audio was trimmed without resampling.
  The manual v1.6.2 word annotations were filtered to the selected interval, sorted
  by start time and converted to TSV with clip-relative seconds and speaker labels.

| Recording | Source interval | Speakers in reference |
| --- | --- | --- |
| [ES2002a](https://groups.inf.ed.ac.uk/ami/AMICorpusMirror/amicorpus/ES2002a/audio/ES2002a.Mix-Headset.wav) | 77.00–103.00 s | A, B, C, D |
| [ES2002b](https://groups.inf.ed.ac.uk/ami/AMICorpusMirror/amicorpus/ES2002b/audio/ES2002b.Mix-Headset.wav) | 14.00–44.39 s | B, D |

Speaker labels come from the corpus. The recognizer produces speech text and timings.
