# Quickstart

Use .NET 10 and the project models from [model setup](../../models/README.md).
From the repository root run the following commands.

```powershell
dotnet build TinyAsr.NET.sln -c Release
dotnet run --project tests/TinyAsr.Tests -c Release --no-build
dotnet run --project tests/TinyAsr.IntegrationTests -c Release --no-build
dotnet run --project samples/ConsoleDemo -c Release --no-build -- models/fa/model.tzf tests/native/fixtures/persian-digits.wav
```

Check the output against the [reference](../../tests/native/fixtures/README.md).
Use the integration suite's `--long` option for the one-hour scenario.

```powershell
dotnet run --project tests/TinyAsr.IntegrationTests -c Release --no-build -- --long
```

## Reuse a model

```csharp
using TinyAsr.NET;

await using var engine = await TinyAsrEngine.CreateAsync(new TinyAsrOptions
{
    ModelPath = "models/fa/model.tzf",
    Language = "fa",
    Threads = 4,
    MaximumConcurrentRequests = 2
});

var result = await engine.TranscribeFileAsync("recording.wav");
Console.WriteLine(result.Text);
```

The engine loads the recognizer and the neighboring `silero_vad.onnx` once.
Pass `VadModelPath` for another location. A supplied `NativeLibraryPath` must
identify the same DLL for all engines in this process. The default comes from
the application directory.

The file reader accepts integer PCM WAV at 8, 16, 24 or 32 bits, 1–8 channels
and 8–192 kHz. The sample method accepts mono floating-point values in
[-1, 1] at the same rates. Keep the memory unchanged until completion.
The loader requires VAD. The results preserve punctuation and timed words.

## ASP.NET hosting

Create one long-lived engine per active language at startup and share it across
requests. Dispose each engine during shutdown. For simultaneous Persian and
English recognition use separate engines with the `fa` and `en-ru-uk` packs.
Each engine loads its own model. Pass the request cancellation token to the
transcription call. The default concurrency is one per engine. Additional work
waits asynchronously for a slot. Native worker threads and request concurrency
are separate settings. Cancellation stops new chunks after the active native call
returns. Size the combined workload for the available CPU and memory.
