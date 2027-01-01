# AliHm.TinyAsr

Offline speech recognition with the native TinyASR CPU engine on .NET 10.
The SDK provides the C# API, TinyLID support, the Windows x64 DLL and Linux
x64 shared library. Windows needs the x64 Visual C++ runtime. Linux requires
glibc 2.34 or newer and libgcc_s.so.1.

## Transcribe a WAV

```powershell
dotnet add package AliHm.TinyAsr
dotnet add package AliHm.TinyAsr.Models.Fa
```

```csharp
using TinyAsr.NET;

var root = Path.Combine(AppContext.BaseDirectory, "models");
await using var engine = await TinyAsrEngine.CreateAsync(new TinyAsrOptions
{
    ModelRoot = root, Language = "fa", Threads = 4
});
var result = await engine.TranscribeFileAsync("speech.wav");
Console.WriteLine(result.Text);
foreach (var word in result.Segments)
    Console.WriteLine($"{word.Start}–{word.End} {word.Text}");
```

Reuse the engine across files. The model packages copy the model and Silero
VAD to the output directory. Choose `Models.Fa` for Persian, `Models.Ar` for
Arabic, `Models.EnRuUk` for English, Russian and Ukrainian, `Models.FrDe`
for French and German, or `Models.EnEsItPt` for English, Spanish, Italian
and Portuguese. Prefix each with `AliHm.TinyAsr.`.

## External models

Install the SDK alone and use `ModelRoot` for one model folder or
`ModelRoots` to search several. Use a standard pack directory or place
a verified `.tzf` beside `silero_vad.onnx`. For an explicit file, set
`ModelPath` and optionally `VadModelPath` instead.

```csharp
using TinyAsr.NET;

await using var engine = await TinyAsrEngine.CreateAsync(new()
{
    ModelRoots = [@"D:\Speech\cache", @"D:\Speech\shared"],
    Language = "en",
    DownloadMissingModels = true
});
Console.WriteLine((await engine.TranscribeFileAsync("speech.wav")).Text);
```

Downloads are off by default. An explicit opt-in downloads a missing
pack to the first directory. The pinned TinyASR source is tried first.
The project GitHub mirror is the fallback for unavailable sources. Every
file is verified before use.

## Audio buffers and streaming

For normalized PCM samples call `await engine.TranscribeAsync(samples, 16000)`.
For live mono 16 kHz chunks, use one stream per recording.

```csharp
await using var stream = await engine.StartStreamingAsync();
foreach (var chunk in chunks)
{
    foreach (var update in await stream.ProcessAudioAsync(chunk))
        Console.WriteLine(update.Kind);
}
Console.WriteLine((await stream.StopStreamingAsync()).Text);
```

See the [streaming sample](https://github.com/ali-hm/TinyAsr.net/tree/main/samples/StreamingDemo).
Add `AliHm.TinyAsr.Lid` for language detection with external models and
`AliHm.TinyAsr.Models.Lid` for the detector assets. For timed meeting
transcripts, see [AliHm.TinyAsr.Speakers](https://www.nuget.org/packages/AliHm.TinyAsr.Speakers).
