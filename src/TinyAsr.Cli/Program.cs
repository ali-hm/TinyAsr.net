if (args.FirstOrDefault() is "diarize" or "separate") return await SpeakerCommands.RunAsync(args);
if (args.FirstOrDefault() == "--help")
{
    Console.WriteLine("diarize --input WAV [--speakers N] [--language auto|CODE] [--root DIR] [--json]");
    Console.WriteLine("separate --input WAV --output NEW_DIRECTORY [--start SECONDS] [--end SECONDS] [--language auto|CODE] [--root DIR] [--json]");
}
return await Commands.RunAsync(args, allowInstall: true);
