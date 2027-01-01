# AliHm.TinyAsr

Offline speech recognition with the native TinyASR CPU engine on .NET 10.
The SDK provides the C# API, TinyLID support, the Windows x64 DLL and Linux
x64 shared library. Windows x64 requires the [Microsoft Visual C++ v14 Redistributable (x64)](https://aka.ms/vc14/vc_redist.x64.exe), version **14.51.36231 or newer**. Linux requires
glibc 2.34 or newer and libgcc_s.so.1.

## Transcribe a WAV

```powershell
dotnet add package AliHm.TinyAsr
```

```csharp
using TinyAsr.NET;

await using var engine = await TinyAsrEngine.CreateAsync(new TinyAsrOptions
{
    DownloadMissingModels = true
});
var result = await engine.TranscribeFileAsync("speech.wav");
Console.WriteLine($"{result.Language} {result.Text}");
foreach (var word in result.Segments)
    Console.WriteLine($"{word.Start}–{word.End} {word.Text}");
```

The engine detects the language of each recording and reuses the selected
recognizer. TinyLID, Silero VAD and the corresponding pack are fetched into
`./models` as needed. Set `Language = "fa"` to force Persian. For offline use, omit `DownloadMissingModels`
and use the populated cache or set `ModelRoot` to an external directory.
See the [model inventory](https://github.com/ali-hm/TinyAsr.net/blob/main/models/README.md)
for supported languages.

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
For live mono 16 kHz chunks, create an engine with an explicit language and use one stream per recording.

```csharp
await using var live = await TinyAsrEngine.CreateAsync(new() { Language = "fa" });
await using var stream = await live.StartStreamingAsync();
foreach (var chunk in chunks)
{
    foreach (var update in await stream.ProcessAudioAsync(chunk))
        Console.WriteLine(update.Kind);
}
Console.WriteLine((await stream.StopStreamingAsync()).Text);
```

See the [streaming sample](https://github.com/ali-hm/TinyAsr.net/tree/main/samples/StreamingDemo).
Use [AliHm.TinyAsr.Lid](https://www.nuget.org/packages/AliHm.TinyAsr.Lid) for language detection with external models. For timed meeting
transcripts, see [AliHm.TinyAsr.Speakers](https://www.nuget.org/packages/AliHm.TinyAsr.Speakers).
