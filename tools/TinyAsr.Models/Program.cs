using TinyAsr.NET;

try
{
    var command = args.FirstOrDefault();
    var root = args.Length > 1 ? args[1] : "models";
    if (command == "list")
    {
        var models = ModelCatalog.List(root);
        foreach (var model in models)
            Console.WriteLine($"{model.ModelPath} | {model.Error ?? string.Join(", ", model.Languages)}");
        if (models.Count == 0)
            Console.WriteLine("No local packs. Run install to acquire Persian or specify language codes.");
        return models.All(m => m.IsValid) ? 0 : 1;
    }

    using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
    var installer = new ModelInstaller(client);
    if (command == "check")
    {
        var update = await installer.CheckForUpdatesAsync();
        Console.WriteLine($"Pinned {update.InstalledRevision} | upstream {update.LatestRevision}");
        Console.WriteLine(update.ChangedAssets.Count == 0
            ? "No model changes."
            : $"Changed assets require review: {string.Join(", ", update.ChangedAssets)}");
        return 0;
    }
    if (command == "install")
    {
        var languages = args.Skip(2).ToArray();
        Console.WriteLine($"Destination {Path.GetFullPath(root)}");
        foreach (var description in ModelInstaller.Describe(languages))
            Console.WriteLine(description);
        foreach (var path in await installer.InstallAsync(root, languages))
            Console.WriteLine($"Ready {path}");
        return 0;
    }
    Console.Error.WriteLine("Usage: TinyAsr.Models list [root] | check | install [root] [language ...]");
    return 2;
}
catch (Exception ex) when (ex is TinyAsrException or IOException or HttpRequestException or
    UnauthorizedAccessException or OperationCanceledException or InvalidDataException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}
