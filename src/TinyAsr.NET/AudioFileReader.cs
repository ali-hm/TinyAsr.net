using System.Buffers.Binary;

namespace TinyAsr.NET;

internal sealed class AudioFileReader : IDisposable
{
    private readonly FileStream stream;
    private readonly int channels;
    private readonly int bytesPerSample;
    private readonly int frameSize;
    private readonly long frameCount;
    internal int SampleRate { get; }
    internal int BufferBytes => AudioConverter.BlockSize * (frameSize + sizeof(float));
    internal TimeSpan Duration => TimeSpan.FromSeconds((double)frameCount / SampleRate);

    internal AudioFileReader(string path)
    {
        stream = File.OpenRead(path);
        try
        {
            Span<byte> header = stackalloc byte[12];
            stream.ReadExactly(header);
            if (!header[..4].SequenceEqual("RIFF"u8) || !header[8..].SequenceEqual("WAVE"u8))
                throw Invalid("Expected a RIFF/WAVE recording.");
            long end = BinaryPrimitives.ReadUInt32LittleEndian(header[4..]) + 8L;
            if (end > stream.Length || end < 12)
                throw Invalid("Invalid or truncated RIFF length.");

            long dataOffset = -1;
            uint dataBytes = 0;
            Span<byte> format = stackalloc byte[16];
            while (stream.Position < end)
            {
                if (end - stream.Position < 8)
                    throw Invalid("Truncated WAV chunk header.");
                stream.ReadExactly(header[..8]);
                var length = BinaryPrimitives.ReadUInt32LittleEndian(header[4..]);
                long next = stream.Position + length + (length & 1);
                if (next > end)
                    throw Invalid("WAV chunk exceeds the recording boundary.");
                if (header[..4].SequenceEqual("fmt "u8))
                {
                    if (SampleRate != 0 || length < 16)
                        throw Invalid("Missing or repeated PCM format.");
                    stream.ReadExactly(format);
                    if (BinaryPrimitives.ReadUInt16LittleEndian(format) != 1)
                        throw Invalid("Only integer PCM WAV is supported.");
                    channels = BinaryPrimitives.ReadUInt16LittleEndian(format[2..]);
                    var rate = BinaryPrimitives.ReadUInt32LittleEndian(format[4..]);
                    var bits = BinaryPrimitives.ReadUInt16LittleEndian(format[14..]);
                    if (channels is < 1 or > 8 || rate is < 8000 or > 192000 || bits is not (8 or 16 or 24 or 32))
                        throw Invalid("Expected 1–8 channels, 8–192 kHz and 8, 16, 24 or 32-bit PCM.");
                    SampleRate = (int)rate;
                    bytesPerSample = bits / 8;
                    frameSize = channels * bytesPerSample;
                    if (BinaryPrimitives.ReadUInt16LittleEndian(format[12..]) != frameSize ||
                        BinaryPrimitives.ReadUInt32LittleEndian(format[8..]) != rate * frameSize)
                        throw Invalid("Inconsistent WAV frame size or byte rate.");
                }
                else if (header[..4].SequenceEqual("data"u8))
                {
                    if (dataOffset != -1)
                        throw Invalid("Repeated WAV data chunk.");
                    dataOffset = stream.Position;
                    dataBytes = length;
                }
                stream.Position = next;
            }

            if (SampleRate == 0 || dataOffset < 0 || dataBytes == 0 || dataBytes % frameSize != 0)
                throw Invalid("Missing PCM format or empty or incomplete audio frames.");
            frameCount = dataBytes / frameSize;
            stream.Position = dataOffset;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    internal void Read(Action<ReadOnlyMemory<float>> consume, CancellationToken token)
    {
        foreach (var block in ReadBlocks(token)) consume(block);
    }

    // Consume each block before moving to the next. The backing buffer is reused.
    internal IEnumerable<ReadOnlyMemory<float>> ReadBlocks(CancellationToken token)
    {
        var buffer = new byte[AudioConverter.BlockSize * frameSize];
        var mono = new float[AudioConverter.BlockSize];
        for (long remaining = frameCount; remaining > 0;)
        {
            token.ThrowIfCancellationRequested();
            var frames = (int)Math.Min(remaining, mono.Length);
            stream.ReadExactly(buffer.AsSpan(0, frames * frameSize));
            int offset = 0;
            for (int i = 0; i < frames; i++)
            {
                float sum = 0;
                for (int channel = 0; channel < channels; channel++)
                {
                    var bytes = buffer.AsSpan(offset, bytesPerSample);
                    sum += bytesPerSample switch
                    {
                        1 => (bytes[0] - 128) / 128f,
                        2 => BinaryPrimitives.ReadInt16LittleEndian(bytes) / 32768f,
                        3 => (bytes[0] | bytes[1] << 8 | (sbyte)bytes[2] << 16) / 8388608f,
                        _ => BinaryPrimitives.ReadInt32LittleEndian(bytes) / 2147483648f
                    };
                    offset += bytesPerSample;
                }
                mono[i] = sum / channels;
            }
            yield return mono.AsMemory(0, frames);
            remaining -= frames;
        }
    }

    private static TinyAsrException Invalid(string message) => new(TinyAsrError.InvalidAudio, message);
    public void Dispose() => stream.Dispose();
}
