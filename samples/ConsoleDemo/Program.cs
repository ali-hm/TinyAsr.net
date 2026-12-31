using System.Text;
using TinyAsr.NET;

if (args.Length == 0 || args[0] is "models" or "benchmark" or "transcribe" or "--help")
    return await Commands.RunAsync(args, allowInstall: false);

Console.OutputEncoding = Encoding.UTF8;
if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: ConsoleDemo <model.tzf> <recording.wav> [more.wav ...]");
    return 2;
}

try
{
    var options = new TinyAsrOptions { ModelPath = args[0], Language = "fa", Threads = 4 };
    await using var engine = await TinyAsrEngine.CreateAsync(options);
    foreach (var path in args.Skip(1))
    {
        var result = await engine.TranscribeFileAsync(path);
        Console.WriteLine($"{Path.GetFileName(path)} ({result.AudioDuration.TotalSeconds:F2}s) {result.Text}");
    }
    return 0;
}
catch (TinyAsrException ex)
{
    Console.Error.WriteLine($"{ex.Error} - {ex.Message}");
    return 1;
}
