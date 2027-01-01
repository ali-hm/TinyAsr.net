using System.Runtime.InteropServices;

namespace TinyAsr.NET.Native;

internal static class DetectorMethods
{
    [DllImport(NativeMethods.Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern DetectorHandle tinylid_load(byte[] model, nuint length);

    [DllImport(NativeMethods.Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern void tinylid_free(nint model);

    [DllImport(NativeMethods.Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern int tinylid_set_vad(DetectorHandle model, byte[] vad, nuint length);

    [DllImport(NativeMethods.Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern uint tinylid_num_languages(DetectorHandle model);

    [DllImport(NativeMethods.Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern nint tinylid_language(DetectorHandle model, uint index);

    [DllImport(NativeMethods.Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern unsafe long tinylid_speech(DetectorHandle model, float* input, nuint count, float* output);

    [DllImport(NativeMethods.Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern unsafe int tinylid_predict(DetectorHandle model, float* input, nuint count,
        uint sampleRate, int exact, float* probabilities);
}

internal sealed class DetectorHandle() : SafeHandle(nint.Zero, true)
{
    private static int live;
    internal static int Live => Volatile.Read(ref live);
    public override bool IsInvalid => handle == 0;
    internal string[] Languages { get; private set; } = [];

    internal static DetectorHandle Load(string folder)
    {
        var path = Path.Combine(folder, "tinylid.bin");
        var vadPath = Path.Combine(folder, "silero_vad.onnx");
        if (!File.Exists(path) || !File.Exists(vadPath))
            throw new TinyAsrException(TinyAsrError.ModelNotFound,
                $"TinyLID and Silero VAD are required in {folder}. Run models install-lid.");
        if (!ModelInstaller.ValidDetector(folder))
            throw new TinyAsrException(TinyAsrError.InvalidModel, "TinyLID or VAD failed integrity checks.");
        NativeLibraryResolver.EnsureDetector();
        var bytes = File.ReadAllBytes(path);
        var detector = DetectorMethods.tinylid_load(bytes, (nuint)bytes.Length);
        if (detector.IsInvalid)
        {
            detector.Dispose();
            throw new TinyAsrException(TinyAsrError.InvalidModel, "Cannot load TinyLID.");
        }
        Interlocked.Increment(ref live);
        try
        {
            var vad = File.ReadAllBytes(vadPath);
            if (DetectorMethods.tinylid_set_vad(detector, vad, (nuint)vad.Length) != 0)
                throw new TinyAsrException(TinyAsrError.InvalidModel, "Cannot configure TinyLID VAD.");
            uint count = DetectorMethods.tinylid_num_languages(detector);
            if (count != 79) throw new TinyAsrException(TinyAsrError.InvalidModel, "Unexpected TinyLID class count.");
            detector.Languages = new string[count];
            for (uint i = 0; i < count; i++)
                detector.Languages[i] = Marshal.PtrToStringUTF8(DetectorMethods.tinylid_language(detector, i))
                    ?? throw new TinyAsrException(TinyAsrError.InvalidModel, "Missing language code.");
            return detector;
        }
        catch
        {
            detector.Dispose();
            throw;
        }
    }

    internal unsafe int Speech(ReadOnlySpan<float> input, Span<float> output)
    {
        if (output.Length < input.Length) throw new ArgumentException("Insufficient speech buffer.");
        fixed (float* pcm = input, speech = output)
        {
            long count = DetectorMethods.tinylid_speech(this, pcm, (nuint)input.Length, speech);
            if (count < 0 || count > input.Length)
                throw new TinyAsrException(TinyAsrError.TranscriptionFailed, "TinyLID speech extraction failed.");
            return (int)count;
        }
    }

    internal (string Language, float Confidence) Predict(ReadOnlySpan<float> speech, CancellationToken token)
    {
        // TinyLID consumes at most 30 seconds per prediction. Balance the blocks so a
        // short remainder cannot dominate the vote, and weight by actual speech length.
        const int maxSamples = 30 * 16000;
        int blocks = (speech.Length + maxSamples - 1) / maxSamples;
        var scores = new float[Languages.Length];
        var probabilities = new float[Languages.Length];
        for (int i = 0; i < blocks; i++)
        {
            token.ThrowIfCancellationRequested();
            int start = i * speech.Length / blocks;
            int end = (i + 1) * speech.Length / blocks;
            PredictBlock(speech[start..end], probabilities);
            if (blocks == 1)
            {
                scores = probabilities;
                break;
            }
            float weight = (float)(end - start) / speech.Length;
            for (int j = 0; j < scores.Length; j++) scores[j] += probabilities[j] * weight;
        }
        var best = scores.Max();
        return (Languages[Array.IndexOf(scores, best)], best);
    }

    private unsafe void PredictBlock(ReadOnlySpan<float> speech, float[] probabilities)
    {
        fixed (float* pcm = speech, scores = probabilities)
        {
            if (DetectorMethods.tinylid_predict(this, pcm, (nuint)speech.Length, 16000, 0, scores) != 0 ||
                probabilities.Any(p => !float.IsFinite(p) || p is < 0 or > 1))
                throw new TinyAsrException(TinyAsrError.TranscriptionFailed, "TinyLID prediction failed.");
        }
    }

    protected override bool ReleaseHandle()
    {
        DetectorMethods.tinylid_free(handle);
        Interlocked.Decrement(ref live);
        return true;
    }
}
