using System.Net;
using System.Security.Cryptography;
using TinyAsr.NET;
using TinyAsr.NET.Native;

internal static class ModelTests
{
    internal static async Task RunAsync(string root, string fixture)
    {
        var listed = ModelCatalog.List("models");
        Check(listed.Count == 5 && listed.All(x => x.IsValid), "Five valid packs");
        foreach (var pack in ModelCatalog.Manifest.Packs)
        {
            var entry = listed.Single(x => Path.GetFileName(Path.GetDirectoryName(x.ModelPath)) == pack.Pack);
            Check(entry.Languages.SequenceEqual(pack.Languages), pack.Pack);
        }
        Check(ModelCatalog.SelectPacks(["en", "ru", "uk"]).Length == 1, "Shared pack deduplication");
        Check(ModelCatalog.SelectPacks([]).Single().Pack == "fa", "Persian default");
        Check(ModelCatalog.SelectPacks(["fa", "en", "de", "ar", "it"]).Length == 5, "Requested languages");
        Check(ModelCatalog.List(root).Count == 0, "Empty root");

        var local = Directory.CreateDirectory(Path.Combine(root, "fa"));
        var model = Path.Combine(local.FullName, "custom.tzf");
        var vad = Path.Combine(local.FullName, "silero_vad.onnx");
        File.Copy("models/fa/model.tzf", model);
        File.Copy("models/fa/silero_vad.onnx", vad);
        File.WriteAllText(Path.Combine(local.FullName, "invalid.tzf"), "invalid");
        var found = ModelCatalog.List(root);
        Check(found.Count == 2 && found.Count(x => x.IsValid) == 1, "Named recognizer and invalid file");
        var fa = found.Single(x => x.IsValid).Select("fa");
        var en = listed.Single(x => x.Languages.Contains("uk")).Select("en");

        int initial = ModelHandle.Loads - ModelHandle.Releases;
        await using (var manager = new ModelManager())
        {
            await manager.SwitchAsync(fa);
            var active = manager.TranscribeFileAsync(fixture);
            await manager.SwitchAsync(en);
            Check((await active).Language == "fa" && manager.Current?.Language == "en", "Active request changed model");
            try
            {
                await manager.SwitchAsync(fa with { Language = "de" });
                throw new Exception("Invalid replacement succeeded.");
            }
            catch (TinyAsrException ex) when (ex.Error == TinyAsrError.UnsupportedLanguage) { }
            Check(manager.Current?.Language == "en", "Failed switch changed model");
            var pending = manager.TranscribeFileAsync(fixture);
            var unload = manager.UnloadAsync();
            Check((await pending).Language == "en", "Unload cancelled active request");
            await unload;
            try
            {
                await manager.TranscribeFileAsync(fixture);
                throw new Exception("Unloaded manager accepted work.");
            }
            catch (TinyAsrException ex) when (ex.Error == TinyAsrError.ModelNotFound) { }
        }
        Check(ModelHandle.Loads - ModelHandle.Releases == initial, "Leaked model");
        Console.WriteLine("PASS five packs, custom name, invalid pack, switch, rollback and unload");

        using var client = new HttpClient(new FailureHandler());
        var installer = new ModelInstaller(client);
        var existing = await installer.InstallAsync("models", ["fa", "en", "de", "ar", "it"]);
        Check(existing.Count == 5, "Existing packs must be reused without network access");
        var hashes = new[] { Hash(model), Hash(vad) };
        foreach (var failure in new[] { "corrupt", "interrupted", "missing" })
        {
            using var broken = new HttpClient(new FailureHandler(failure));
            try
            {
                await new ModelInstaller(broken).InstallAsync(root, []);
                throw new Exception($"Accepted {failure} download.");
            }
            catch (InvalidDataException) when (failure == "corrupt") { }
            catch (HttpRequestException) when (failure != "corrupt") { }
            Check(Hash(model) == hashes[0] && Hash(vad) == hashes[1] && !File.Exists(Path.Combine(local.FullName, "current")),
                "Failed setup overwrote the usable pair");
        }
        Check(ModelCatalog.Inspect(model).IsValid, "Previous installation failed validation");
        Console.WriteLine("PASS zero downloads for installed packs and failed update preserved the previous pair");
    }

    private static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static void Check(bool success, string message)
    {
        if (!success) throw new Exception(message);
    }

    private sealed class FailureHandler(string failure = "corrupt") : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (failure == "interrupted")
                throw new HttpRequestException("Interrupted transfer.");
            if (failure == "missing")
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) });
        }
    }
}
