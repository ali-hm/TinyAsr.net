using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using TinyAsr.NET;
using TinyAsr.NET.Native;

internal static class Benchmark
{
    private sealed record Request(double LatencyMs, double ProcessingMs, double QueueAndDispatchMs, double Rtf);
    private sealed record Batch(double WallMs, double CpuPercent, long ManagedBytes, ulong? NativeAllocations,
        ulong? NativeBytes, int PeakConcurrent, Request[] Requests);

    internal static async Task RunAsync(string[] args)
    {
        bool direct = args[0] == "native";
        int threads = int.Parse(args[1]);
        int parallel = int.Parse(args[2]);
        const string input = "tests/fixtures/speech/fa/neyshekar_054756.wav";
        const string model = "models/fa/model.tzf";
        const string vad = "models/fa/silero_vad.onnx";
        string dll = Path.GetFullPath(args.Length == 4 ? args[3] : Path.Combine(AppContext.BaseDirectory, "tinyasr.dll"));
        var samples = new List<float>();
        using (var file = new AudioFileReader(input))
            file.Read(block => samples.AddRange(block.ToArray()), default);
        var pcm = samples.ToArray();
        double seconds = pcm.Length / 16000d;
        if (seconds <= 0) throw new InvalidDataException("Empty benchmark recording.");

        using var process = Process.GetCurrentProcess();
        var profile = args.Length == 4 ? NativeLibrary.Load(dll) : 0;
        var stopwatch = Stopwatch.StartNew();
        using var handle = direct ? ModelHandle.Load(model, vad, dll) : null;
        if (handle != null) NativeMethods.tinyasr_set_threads(handle, (uint)threads);
        await using var engine = direct ? null : await TinyAsrEngine.CreateAsync(new()
        {
            ModelPath = model, VadModelPath = vad, Language = "fa", NativeLibraryPath = dll,
            Threads = threads, MaximumConcurrentRequests = parallel
        });
        double initializationMs = stopwatch.Elapsed.TotalMilliseconds;
        int active = 0, peak = 0;
        string? transcript = null;
        var first = await MeasureAsync();
        await MeasureAsync();
        var batches = new List<Batch>();
        for (int i = 0; i < 5; i++)
            batches.Add(await MeasureAsync());
        process.Refresh();
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            path = args[0], diagnostic = profile != 0, threads, parallel, input, seconds,
            inputHash = Hash(input), modelHash = Hash(model), vadHash = Hash(vad), dllHash = Hash(dll),
            runtime = RuntimeInformation.FrameworkDescription, processorCount = Environment.ProcessorCount,
            initializationMs, first, batches, peakWorkingSetBytes = process.PeakWorkingSet64, transcript
        }));
        if (profile != 0) NativeLibrary.Free(profile);

        async Task<Batch> MeasureAsync()
        {
            peak = 0;
            var cpu = process.TotalProcessorTime;
            var managed = GC.GetTotalAllocatedBytes(true);
            var (count, bytes) = Counters(profile);
            var timer = Stopwatch.StartNew();
            var requests = await Task.WhenAll(Enumerable.Range(0, parallel).Select(_ => TranscribeAsync()));
            timer.Stop();
            var (endCount, endBytes) = Counters(profile);
            var allocated = GC.GetTotalAllocatedBytes(true) - managed;
            var utilization = (process.TotalProcessorTime - cpu).TotalMilliseconds * 100 /
                (timer.Elapsed.TotalMilliseconds * Environment.ProcessorCount);
            return new(timer.Elapsed.TotalMilliseconds, utilization, allocated, endCount - count, endBytes - bytes,
                peak, requests);
        }

        async Task<Request> TranscribeAsync()
        {
            long start = Stopwatch.GetTimestamp();
            Task<TinyAsrResult> request;
            if (engine != null)
            {
                request = engine.TranscribeAsync(pcm, 16000);
                Observe(engine.ActiveRequests);
            }
            else
            {
                request = Task.Run(() =>
                {
                    int current = Interlocked.Increment(ref active);
                    Observe(current);
                    try { return Recognize(handle!, pcm); }
                    finally { Interlocked.Decrement(ref active); }
                });
            }
            var result = await request;
            double latency = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            double processing = result.ProcessingDuration.TotalMilliseconds;
            transcript ??= result.Text;
            if (string.IsNullOrWhiteSpace(result.Text) || transcript != result.Text)
                throw new InvalidDataException("Inconsistent benchmark output.");
            return new(latency, processing, latency - processing, processing / 1000 / seconds);
        }

        void Observe(int value)
        {
            lock (samples) peak = Math.Max(peak, value);
        }
    }

    private static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static unsafe (ulong? Count, ulong? Bytes) Counters(nint library)
    {
        if (library == 0) return (null, null);
        var count = (delegate* unmanaged[Cdecl]<ulong>)NativeLibrary.GetExport(library, "profile_allocations");
        var bytes = (delegate* unmanaged[Cdecl]<ulong>)NativeLibrary.GetExport(library, "profile_bytes");
        return (count(), bytes());
    }

    private static unsafe TinyAsrResult Recognize(ModelHandle model, float[] samples)
    {
        var clock = Stopwatch.StartNew();
        using var context = FileHandle.Create(model, "fa");
        var words = new List<TinyAsrSegment>();
        fixed (float* pcm = samples)
        {
            for (int offset = 0; offset < samples.Length; offset += AudioConverter.BlockSize)
            {
                int count = Math.Min(AudioConverter.BlockSize, samples.Length - offset);
                NativeMethods.tinyasr_file_push(context, pcm + offset, (nuint)count);
                Drain();
            }
        }
        NativeMethods.tinyasr_file_finish(context);
        Drain();
        return new(TinyAsrResult.ComposeText(words), words, "fa", clock.Elapsed,
            TimeSpan.FromSeconds(samples.Length / 16000d));

        void Drain()
        {
            while (true)
            {
                nint ptr = NativeMethods.tinyasr_file_next(context);
                if (ptr == 0) return;
                using var json = JsonDocument.Parse(Marshal.PtrToStringUTF8(ptr)!);
                foreach (var word in json.RootElement.EnumerateArray())
                    words.Add(TinyAsrResult.ReadWord(word));
            }
        }
    }
}
