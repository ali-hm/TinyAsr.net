using System.Runtime.InteropServices;

namespace TinyAsr.NET.Native;

internal static class NativeLibraryResolver
{
    private static readonly Lock Gate = new();
    private static nint library;
    private static string? loadedPath;

    static NativeLibraryResolver()
    {
        NativeLibrary.SetDllImportResolver(typeof(NativeMethods).Assembly,
            (name, _, _) => name == NativeMethods.Library ? library : nint.Zero);
    }

    internal static void EnsureLoaded(string? overridePath)
    {
        lock (Gate)
        {
            if (library != 0)
            {
                if (overridePath != null && !string.Equals(overridePath, loadedPath,
                    OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                    throw new TinyAsrException(TinyAsrError.NativeInitializationFailed,
                        $"TinyASR is already loaded from {loadedPath}. Use the same library for all engines.");
                return;
            }

            var path = overridePath ?? Path.Combine(AppContext.BaseDirectory, "tinyasr.dll");
            if (!File.Exists(path))
                throw new TinyAsrException(TinyAsrError.NativeLibraryNotFound, $"TinyASR library not found at {path}.");
            try
            {
                var candidate = NativeLibrary.Load(path);
                try
                {
                    foreach (var method in typeof(NativeMethods).GetMethods(
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static))
                    {
                        if (method.IsDefined(typeof(DllImportAttribute), false))
                            NativeLibrary.GetExport(candidate, method.Name);
                    }
                    // A failed version check must never leave a cached import pointing into an unloaded DLL.
                    var version = ReadVersion(candidate);
                    if (version != NativeMethods.ApiVersion)
                        throw new TinyAsrException(TinyAsrError.NativeInitializationFailed,
                            $"Expected TinyASR API {NativeMethods.ApiVersion}, found {version}.");
                    library = candidate;
                    loadedPath = path;
                }
                catch
                {
                    NativeLibrary.Free(candidate);
                    throw;
                }
            }
            catch (Exception ex) when (ex is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
            {
                throw new TinyAsrException(TinyAsrError.NativeInitializationFailed,
                    $"Cannot load TinyASR from {path}. Check architecture, exports and runtime dependencies. {ex.Message}", ex);
            }
        }
    }

    private static unsafe uint ReadVersion(nint candidate)
    {
        var version = (delegate* unmanaged[Cdecl]<uint>)NativeLibrary.GetExport(candidate, "tinyasr_version");
        return version();
    }
}
