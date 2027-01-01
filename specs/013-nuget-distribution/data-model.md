# Data model

A release contains versioned NuGet packages with unique IDs. Each recognizer
package has a required model and VAD pair. TinyLID has a binary detector
and the same VAD. Each asset has a pinned digest and license. The SDK
includes two native runtime assets. The optional speaker assembly depends
on the SDK and CPU ONNX Runtime.
