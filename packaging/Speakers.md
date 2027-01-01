# TinyAsr.NET speaker analysis

The optional companion adds diarization, two-source separation and meeting
transcription to AliHm.TinyAsr. This package references CPU ONNX Runtime
and the native TinyASR SDK. Install the required language packages and
`AliHm.TinyAsr.Models.Lid` for automatic language detection.

The [speaker model guide](https://github.com/ali-hm/TinyAsr.net/blob/main/models/speakers/README.md)
lists the separately distributed models. Place the verified ONNX files in
`models/speakers` under the application root. The [meeting guide](https://github.com/ali-hm/TinyAsr.net/blob/main/Docs/MEETINGS.md)
explains local speaker labels, optional names and overlapping turns.

```csharp
using TinyAsr.NET.Speakers;

var root = Path.Combine(AppContext.BaseDirectory, "models");
await using var diarizer = await SpeakerDiarizer.CreateAsync(root);
var turns = await diarizer.TranscribeMeetingAsync("meeting.wav");
foreach (var turn in turns)
    Console.WriteLine($"{turn.Start} {turn.Name} {turn.Language} {turn.Text}");
```
