# Spec 003 verification

**Environment** Windows 11 x64, Intel Core i7-4790, .NET SDK 10.0.402 and runtime
10.0.13. The [native DLL](../002-windows-native-inference/verification.md) and
[local models](../../models/manifest.json) were used offline. See [quickstart](quickstart.md).

## Results

A Release build of all four projects passed with zero warnings and errors.
The unit executable passed configuration, path, PCM depth, chunk padding,
truncation, rate conversion, anti-aliasing, nonfinite sample and Persian spacing
checks. Tests compared whole input and uneven 137-frame chunks at 8, 16, 44.1,
48 and 192 kHz.

| Criterion | Observed result |
| --- | --- |
| SC-001 | One engine transcribed the 20-second digit fixture and a 6-second WAV containing its first three digits. The sample also processed the full fixture and a separate two-second recording of یک. One model load and one final release were recorded by the integration suite. |
| SC-002 | Memory input matched the WAV text and timed words. A 32 kHz stereo conversion preserved the original 20-second duration and all ten words. |
| SC-003 | Missing recognizer, VAD and DLL, invalid model, invalid DLL, unsupported language, unreadable and malformed audio, and NaN produced the expected errors. The next valid file succeeded. |
| SC-004 | Two requests ran concurrently on one model. Queued and in-progress cancellation stopped work and allowed reuse. Repeated disposal completed and later requests failed. A test synchronization context processed a callback before inference completed. Separate Persian and English engines processed the same input concurrently. |
| SC-005 | One hour of PCM WAV returned all 1,800 reference words in order. The same engine also processed the short WAV. Cancellation stopped submission before the end of the input. |

**Persian output** یک، دو، سه، چهار، پنج، شش، هفت، هشت، نه، صفر،

The one-hour input repeated the [licensed fixture](../../tests/native/fixtures/README.md)
180 times without inserting silence. The run took 4 minutes 11.36 seconds. This is
a continuity test. A representative accuracy and performance study belongs to 006.

The managed PCM16 mono reader allocated 8,192 bytes for input and 16,384 bytes
for mono samples per request for both durations. The 32 kHz stereo path used
131,328 bytes including filter coefficients, history and output. The largest
supported format requires at most 246,016 bytes of these managed buffers.
These counts exclude file-system buffers, native allocation and the retained transcript.

The build uses `EnableSourceLink=false` because the SDK's GitHub task rejected
the repository's SHA-256 Git object IDs. The project includes no external managed
package dependencies. The test tools run as console executables.
