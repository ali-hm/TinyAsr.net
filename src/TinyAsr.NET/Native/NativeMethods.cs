using System.Runtime.InteropServices;

namespace TinyAsr.NET.Native;

internal static class NativeMethods
{
    internal const string Library = "tinyasr";
    internal const uint ApiVersion = 10;

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern ModelHandle tinyasr_load_file(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string model,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string vad, [Out] byte[] error, nuint length);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern void tinyasr_free(nint model);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern uint tinyasr_lang_count(ModelHandle model);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern nint tinyasr_lang(ModelHandle model, uint index);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern void tinyasr_set_threads(ModelHandle model, uint threads);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern FileHandle tinyasr_file_new(ModelHandle model,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string language, uint beam, [Out] byte[] error, nuint length);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern unsafe void tinyasr_file_push(FileHandle file, float* samples, nuint count);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern nint tinyasr_file_next(FileHandle file);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern void tinyasr_file_finish(FileHandle file);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern void tinyasr_file_free(nint file);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern SessionHandle tinyasr_session_new(ModelHandle model,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string language, nint clock, uint beam, int lowCpu,
        [Out] byte[] error, nuint length);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern unsafe nint tinyasr_session_push(SessionHandle session, float* samples, nuint count);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern nint tinyasr_session_finish(SessionHandle session);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern void tinyasr_session_free(nint session);
}
