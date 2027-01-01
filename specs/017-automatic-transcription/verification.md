# Verification — automatic transcription

2027-01-01. The .NET 10 solution built with zero warnings and errors.
Unit, core integration, TinyLID, speaker, separation and meeting suites passed.
The [package record](release.json) and [archive checksums](SHA256SUMS)
identify the 0.3.0 artifacts.

- One automatic engine recognized Persian and English in parallel. A repeated
  English PCM request reused the loaded recognizer. The two languages loaded
  two models in total. Silence, uncertainty, cancellation and disposal passed.
- The language suite covered 33 clips, four controlled mixed-language
  intervals and 37 real interview intervals. The existing detector baseline
  had one missed Persian clip. No unsupported model was substituted.
- The automatic meeting command ran without speaker counts or language
  options. On the three-minute English AMI sample it estimated three
  speakers and returned 20 turns, 13 with text. Ten uncertain speech turns
  used the recording language and four no-speech turns stayed unresolved.
  On the Persian–English interview it estimated two speakers and returned
  44 turns, 29 with text. The recording-level decision was uncertain.
  The original turn decisions included 26 fa, four en, one es and one
  unavailable az. These are model predictions, not verified language labels.
- Full AMI speaker analysis produced 275 intervals. The full meeting
  integration test returned 276 turns with explicit speaker names and English.
  Separation checked the two real recordings, controlled mixtures and
  output collision handling.
- Both release archives ran on Windows x64 and Linux x64 under WSL.
  The Windows CLI acquired missing Persian assets and repeated offline.
  Linux used external models. Both returned speaker labels, timestamps
  and text. The CLI protected a preexisting output directory.
- Local NuGet consumers used only the SDK, Lid and Speakers. Tests covered
  five languages, the alternative English pack, TinyLID, speaker workflows
  and three deployment modes. All three 0.3.0 uploads were accepted and
  the NuGet.org package pages are live. Unlisting older model versions
  requires a separate NuGet.org permission.
