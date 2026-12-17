using KifuwarabeGoPolypropylene.ThinkEngine;
using System.Text.Json;

// GUIと切替ラッパーのUTF-8入出力契約に合わせ、日本語オプションも往復できるようにする。
Console.InputEncoding = new System.Text.UTF8Encoding(false);
Console.OutputEncoding = new System.Text.UTF8Encoding(false);

if (args is ["--adjudicate-sgf", ..])
{
    Environment.ExitCode = SgfAdjudication.Run(args, Console.Out, Console.Error);
    return;
}
if (args.Contains("--self-test")) { SelfTest.Run(); return; }
if (args.Contains("--lesson-cycle")) { Environment.ExitCode = LessonCycle.Run(args); return; }

try
{
    if (args is ["--show-research-options"])
        Console.WriteLine(ResearchSettings.Load(ResearchSettings.InstalledPath).ToJson());
    else if (args is ["--set-research-option", var id, var value])
        Console.WriteLine(ResearchSettings.Set(ResearchSettings.InstalledPath, id, value).ToJson());
    else if (args.Contains("--show-research-options") || args.Contains("--set-research-option"))
        throw new ArgumentException("Use --show-research-options or --set-research-option <id> <value>.");
    else
    {
        var settings = ResearchSettings.Load(ResearchSettings.InstalledPath);
        new GtpEngine(settings.MaxThinkingTimePerMoveSeconds, settings.ScoringRule, enableResearchContinuation: true,
            avoidFutileEndgameExtensions: settings.AvoidFutileEndgameExtensions).Run(Console.In, Console.Out);
    }
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or JsonException or ArgumentException)
{
    Console.Error.WriteLine("Research options: " + error.Message);
    Environment.ExitCode = 1;
}
