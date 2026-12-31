# Native interop

The SDK calls the upstream C ABI through Cdecl P/Invoke. The [audit](UPSTREAM_API_AUDIT.md)
contains signatures, ownership and revision evidence. The verified version is 10.
The [resolver](../src/TinyAsr.NET/Native/NativeLibraryResolver.cs) checks the
required exports and version before publishing the process-wide library handle.
An explicit path takes precedence. A conflicting override after load fails.
See [deployment](DEPLOYMENT.md) for runtime prerequisites.

## Lifetime and errors

- `tinyasr_load_file` opens the recognizer and VAD. The model handle owns the
  native model and frees it with `tinyasr_free`.
- `tinyasr_file_new` creates a request context. Pin float samples only for
  synchronous pushes. Drain available words after each push and after finish.
  A null next pointer means no result is currently available. Free the context
  before releasing its model.
- A session uses the corresponding session creation, push, finish and free calls.
  Returned UTF-8 JSON is borrowed. Copy it before the next operation or disposal.
- Error buffers belong to the caller. The SDK converts native failures into
  `TinyAsrException` and uses `OperationCanceledException` for cancellation.
  Cancellation is checked between blocks and native calls.

## Troubleshooting

For a missing library, verify the RID and native file location. For an invalid
image or a missing export, inspect the architecture and dependencies. Windows
requires the x64 Visual C++ runtime. Linux requires the documented glibc version.
For a bad embedded cache, stop the application and remove the affected digest
entry, then retry. Invalid audio requires a supported PCM WAV. Missing files
and incompatible language selection are covered by [model management](MODEL_MANAGEMENT.md).
