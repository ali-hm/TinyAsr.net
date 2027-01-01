if (args.FirstOrDefault() == "diarize") return await SpeakerCommands.RunAsync(args);
if (args.FirstOrDefault() == "--help")
    Console.WriteLine("diarize --input WAV [--speakers N] [--language auto|CODE] [--root DIR] [--json]");
return await Commands.RunAsync(args, allowInstall: true);
