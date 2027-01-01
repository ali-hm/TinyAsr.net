#if TINYASR_CLI_AUTO_DOWNLOAD
const bool autoDownload = true;
#else
const bool autoDownload = false;
#endif

if (args is ["--version"])
{
    Console.WriteLine(typeof(Commands).Assembly.GetName().Version!.ToString(3));
    return 0;
}
if (args.FirstOrDefault() is "diarize" or "separate" or "meeting" or "auto") return await SpeakerCommands.RunAsync(args, autoDownload);
if (args.FirstOrDefault() == "--help")
{
    Console.WriteLine("auto WAV [--json]  Timed meeting transcript with automatic speaker and language detection.");
    Console.WriteLine("meeting WAV [--speakers N] [--names NAME1,NAME2] [--language auto|CODE] [--root DIR] [--json]");
    Console.WriteLine("diarize WAV [--no-transcript] [--speakers N] [--language auto|CODE] [--root DIR] [--json]");
    Console.WriteLine("separate WAV [--output NEW_DIRECTORY] [--no-transcript] [--start SECONDS] [--end SECONDS] [--language auto|CODE] [--root DIR] [--json]");
}
return await Commands.RunAsync(args, allowInstall: true, autoDownload);
