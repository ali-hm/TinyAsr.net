using TinyAsr.NET;
using TinyAsr.NET.Native;

internal static class StreamingTests
{
    internal static async Task RunAsync()
    {
        var options = new TinyAsrOptions { ModelPath = "models/fa/model.tzf", Threads = 4 };
        int before = ModelHandle.Loads - ModelHandle.Releases;
        await using var engine = await TinyAsrEngine.CreateAsync(options);
        const string speech = "tests/fixtures/speech/fa/neyshekar_054756.wav";
        var samples = Samples(speech);
        var reference = File.ReadAllText(Path.ChangeExtension(speech, ".txt")).Trim();
        string? previous = null;
        foreach (int block in new[] { 777, 4096 })
        {
            await using var stream = await engine.StartStreamingAsync();
            var replay = new TinyAsrTranscript();
            int partial = 0;
            for (int i = 0; i < samples.Length; i += block)
            {
                var chunk = samples.AsMemory(i, Math.Min(block, samples.Length - i));
                foreach (var update in await stream.ProcessAudioAsync(chunk))
                {
                    if (update.Kind == TinyAsrUpdateKind.Partial) partial++;
                    replay.Apply(update);
                }
            }
            var result = await stream.StopStreamingAsync();
            foreach (var update in result.FinalUpdates) replay.Apply(update);
            Console.WriteLine($"Streaming {block} samples, {partial} partials. {result.Text}");
            Check(result.Text == replay.Text, "Replay mismatch");
            Check(result.AudioDuration == TimeSpan.FromSeconds(samples.Length / 16000.0), "Duration");
            Check(partial > 0 && result.Segments.Count > 0, "Missing live events");
            Check(previous == null || previous == result.Text, "Chunk layout changed the transcript");
            previous = result.Text;
            Check(result.Text.TrimEnd('.', '،') == reference.TrimEnd('.'), "Reference mismatch");
            await Reject<ObjectDisposedException>(() => stream.ProcessAudioAsync(samples));
            await Reject<ObjectDisposedException>(() => stream.StopStreamingAsync());
        }

        await using (var silence = await engine.StartStreamingAsync())
        {
            await Reject<InvalidOperationException>(() => silence.StopStreamingAsync());
            await Reject<InvalidOperationException>(() => engine.StartStreamingAsync());
            await Reject<TinyAsrException>(() => silence.ProcessAudioAsync(ReadOnlyMemory<float>.Empty, 16000));
            await Reject<TinyAsrException>(() => silence.ProcessAudioAsync(samples, 8000));
            await Reject<TinyAsrException>(() => silence.ProcessAudioAsync(new float[] { float.NaN }));
            await silence.ProcessAudioAsync(new float[32000]);
            var empty = await silence.StopStreamingAsync();
            Check(empty.Text == "" && empty.Segments.Count == 0, "Silence generated text");
        }
        await Reject<TinyAsrException>(() => TinyAsrEngine.CreateAsync(options with { VadModelPath = "missing.onnx" }));
        Console.WriteLine("PASS VAD, silence, invalid inputs and terminal state");

        await using (var stream = await engine.StartStreamingAsync())
        {
            using var cancel = new CancellationTokenSource();
            var pushing = stream.ProcessAudioAsync(samples, cancellationToken: cancel.Token);
            await Reject<InvalidOperationException>(() => stream.ProcessAudioAsync(samples));
            cancel.Cancel();
            await Reject<OperationCanceledException>(() => pushing);
            Check(engine.ActiveRequests == 0, "Cancelled stream retained capacity");
        }
        await using var idle = await engine.StartStreamingAsync();
        await engine.DisposeAsync();
        await Reject<ObjectDisposedException>(() => idle.ProcessAudioAsync(samples));
        Check(ModelHandle.Loads - ModelHandle.Releases == before, "Model still in use");
        Console.WriteLine("PASS overlapping push, cancellation and engine shutdown with idle session");
    }

    private static float[] Samples(string path)
    {
        using var wav = new AudioFileReader(path);
        var samples = new List<float>();
        wav.Read(chunk => samples.AddRange(chunk.ToArray()), default);
        return samples.ToArray();
    }

    private static async Task Reject<T>(Func<Task> operation) where T : Exception
    {
        try { await operation(); }
        catch (T) { return; }
        throw new Exception($"Expected {typeof(T).Name}");
    }

    private static void Check(bool success, string message)
    {
        if (!success) throw new Exception(message);
    }
}
