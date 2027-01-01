using TinyAsr.NET;

try
{
    var options = new TinyAsrOptions
    {
        ModelRoot = args[0],
        Language = "fa",
        NativeLibraryPath = args.Length > 2 ? args[2] : null,
        Threads = 4
    };
    await using var engine = await TinyAsrEngine.CreateAsync(options);
    var result = await engine.TranscribeFileAsync(args[1]);
    Console.WriteLine(result.Text);
    return result.Text.Replace("،", "").Trim() == "یک دو سه چهار پنج شش هفت هشت نه صفر" ? 0 : 1;
}
catch (TinyAsrException error)
{
    Console.Error.WriteLine($"{error.Error} {error.Message}");
    return 2;
}
