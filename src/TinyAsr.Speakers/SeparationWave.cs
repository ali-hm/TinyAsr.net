using System.Buffers.Binary;

namespace TinyAsr.NET.Speakers;

// Stream PCM16 without retaining a recording. Complete the RIFF size fields before publication.
internal sealed class SeparationWave : IDisposable
{
    private readonly BinaryWriter writer;
    private readonly byte[] pcm = new byte[SpeakerAudio.Rate * 4];
    private long frames;

    internal SeparationWave(string path)
    {
        writer = new BinaryWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write));
        writer.Write("RIFF"u8);
        writer.Write(0u);
        writer.Write("WAVEfmt "u8);
        writer.Write(16u);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(SpeakerAudio.Rate);
        writer.Write(SpeakerAudio.Rate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(0u);
    }

    internal void Write(ReadOnlySpan<float> samples)
    {
        if (frames + samples.Length > (uint.MaxValue - 36L) / 2)
            throw new TinyAsrException(TinyAsrError.InvalidAudio, "Output exceeds RIFF size limits.");
        for (int i = 0; i < samples.Length; i++)
        {
            if (!float.IsFinite(samples[i]))
                throw new TinyAsrException(TinyAsrError.TranscriptionFailed, "Invalid separation output.");
            var value = (short)Math.Clamp(MathF.Round(samples[i] * 32768), short.MinValue, short.MaxValue);
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i * 2), value);
        }
        writer.Write(pcm.AsSpan(0, samples.Length * 2));
        frames += samples.Length;
    }

    internal void Finish()
    {
        writer.BaseStream.Position = 4;
        writer.Write((uint)(36 + frames * 2));
        writer.BaseStream.Position = 40;
        writer.Write((uint)(frames * 2));
    }

    public void Dispose() => writer.Dispose();
}
