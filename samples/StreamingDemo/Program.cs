using System.Text;
using TinyAsr.NET;

Console.OutputEncoding = Encoding.UTF8;
if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: StreamingDemo <model.tzf> <mono 16 kHz PCM16 WAV>");
    return 2;
}

try
{
    await using var engine = await TinyAsrEngine.CreateAsync(new() { ModelPath = args[0], Threads = 4 });
    await using var session = await engine.StartStreamingAsync();
    var display = new TinyAsrTranscript();
    using var reader = new BinaryReader(File.OpenRead(args[1]));
    int remaining = LocateAudio(reader);
    var samples = new float[777];
    while (remaining > 0)
    {
        int count = Math.Min(remaining, samples.Length);
        for (int i = 0; i < count; i++) samples[i] = reader.ReadInt16() / 32768f;
        remaining -= count;
        foreach (var update in await session.ProcessAudioAsync(samples.AsMemory(0, count)))
        {
            display.Apply(update);
            Console.WriteLine($"{update.Kind} {display.Text}");
        }
    }

    var result = await session.StopStreamingAsync();
    foreach (var update in result.FinalUpdates) display.Apply(update);
    if (display.Text != result.Text) throw new InvalidDataException("Transcript replay failed.");
    Console.WriteLine($"Final {result.Text}");
    return 0;
}
catch (Exception error) when (error is IOException or InvalidDataException or TinyAsrException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

// This sample accepts prepared mono PCM16. A microphone can supply the same chunks directly.
static int LocateAudio(BinaryReader reader)
{
    var stream = reader.BaseStream;
    if (!reader.ReadBytes(4).AsSpan().SequenceEqual("RIFF"u8)) throw new InvalidDataException("Expected RIFF.");
    long end = reader.ReadUInt32() + 8L;
    if (end > stream.Length || !reader.ReadBytes(4).AsSpan().SequenceEqual("WAVE"u8))
        throw new InvalidDataException("Expected a complete WAV.");
    bool prepared = false;
    while (stream.Position + 8 <= end)
    {
        var tag = reader.ReadBytes(4);
        var length = reader.ReadUInt32();
        long next = stream.Position + length + (length & 1);
        if (next > end) break;
        if (tag.AsSpan().SequenceEqual("fmt "u8) && length >= 16)
        {
            prepared = reader.ReadUInt16() == 1 && reader.ReadUInt16() == 1 &&
                reader.ReadUInt32() == 16000 && reader.ReadUInt32() == 32000 &&
                reader.ReadUInt16() == 2 && reader.ReadUInt16() == 16;
        }
        if (tag.AsSpan().SequenceEqual("data"u8) && prepared && length > 0 && length % 2 == 0)
            return (int)(length / 2);
        stream.Position = next;
    }
    throw new InvalidDataException("Use a nonempty mono 16 kHz PCM16 WAV.");
}
