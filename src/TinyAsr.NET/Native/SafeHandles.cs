using System.Runtime.InteropServices;

namespace TinyAsr.NET.Native;

internal sealed class ModelHandle() : SafeHandle(nint.Zero, true)
{
    private static int loads;
    private static int releases;
    internal static int Loads => Volatile.Read(ref loads);
    internal static int Releases => Volatile.Read(ref releases);
    public override bool IsInvalid => handle == nint.Zero;

    internal static ModelHandle Load(string modelPath, string vadPath, string? nativePath = null)
    {
        foreach (var path in new[] { modelPath, vadPath })
            if (!File.Exists(path))
                throw new TinyAsrException(TinyAsrError.ModelNotFound, $"Required model file not found: {path}");

        NativeLibraryResolver.EnsureLoaded(nativePath);
        var error = new byte[1024];
        var model = NativeMethods.tinyasr_load_file(modelPath, vadPath, error, (nuint)error.Length);
        if (model.IsInvalid)
        {
            model.Dispose();
            throw new TinyAsrException(TinyAsrError.InvalidModel, ReadError(error));
        }
        Interlocked.Increment(ref loads);
        return model;
    }

    internal static string ReadError(byte[] error) =>
        System.Text.Encoding.UTF8.GetString(error).TrimEnd('\0');

    internal string[] Languages()
    {
        var languages = new string[NativeMethods.tinyasr_lang_count(this)];
        for (uint i = 0; i < languages.Length; i++)
            languages[i] = Marshal.PtrToStringUTF8(NativeMethods.tinyasr_lang(this, i))
                ?? throw new TinyAsrException(TinyAsrError.InvalidModel, "Missing language code.");
        return languages;
    }

    protected override bool ReleaseHandle()
    {
        NativeMethods.tinyasr_free(handle);
        Interlocked.Increment(ref releases);
        return true;
    }
}

internal abstract class RecognitionHandle() : SafeHandle(nint.Zero, true)
{
    private ModelHandle? parent;
    public override bool IsInvalid => handle == nint.Zero;

    protected void Retain(ModelHandle model, byte[] error)
    {
        if (IsInvalid)
        {
            Dispose();
            throw new TinyAsrException(TinyAsrError.TranscriptionFailed, ModelHandle.ReadError(error));
        }
        // The engine holds the model during creation. Retain its lease through finalization too.
        var added = false;
        model.DangerousAddRef(ref added);
        parent = model;
    }

    protected override bool ReleaseHandle()
    {
        Free(handle);
        parent?.DangerousRelease();
        return true;
    }

    protected abstract void Free(nint value);
}

internal sealed class FileHandle : RecognitionHandle
{
    internal static FileHandle Create(ModelHandle model, string language)
    {
        var error = new byte[1024];
        var file = NativeMethods.tinyasr_file_new(model, language, 0, error, (nuint)error.Length);
        file.Retain(model, error);
        return file;
    }

    protected override void Free(nint value) => NativeMethods.tinyasr_file_free(value);
}

internal sealed class SessionHandle : RecognitionHandle
{
    internal static SessionHandle Create(ModelHandle model, string language)
    {
        var error = new byte[1024];
        var session = NativeMethods.tinyasr_session_new(model, language, 0, 0, 0, error, (nuint)error.Length);
        session.Retain(model, error);
        return session;
    }

    protected override void Free(nint value) => NativeMethods.tinyasr_session_free(value);
}
