namespace KifuwarabeGoPolypropylene.ThinkEngine;

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>Options owned by this engine installation, beside its executable.</summary>
internal sealed record ResearchSettings(int Version, double MaxThinkingTimePerMoveSeconds, string ScoringRule = ScoringRules.Japanese,
    bool AvoidFutileEndgameExtensions = ResearchSettings.DefaultAvoidFutileEndgameExtensions)
{
    public const string MoveTimeId = "MaxThinkingTimePerMoveSeconds";
    public const string AvoidFutileEndgameExtensionsId = "AvoidFutileEndgameExtensions";
    public const bool DefaultAvoidFutileEndgameExtensions = true;
    public const double DefaultMoveTime = 7.5;
    public static string InstalledPath => Path.Combine(AppContext.BaseDirectory, "research-options.json");
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public static bool IsValidMoveTime(double seconds) => double.IsFinite(seconds) && seconds is >= 0.001 and <= DefaultMoveTime;
    public static bool ParseSwitch(string value) => value.ToLowerInvariant() switch
    {
        "on" or "true" => true,
        "off" or "false" => false,
        _ => throw new ArgumentException("Use on or off."),
    };

    public static ResearchSettings Load(string path)
    {
        try
        {
            using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            var settings = JsonSerializer.Deserialize<ResearchSettings>(stream, Json);
            return settings is { Version: 1 } && IsValidMoveTime(settings.MaxThinkingTimePerMoveSeconds) && ScoringRules.IsValid(settings.ScoringRule)
                ? settings : throw new InvalidDataException("Research options require version 1 and a move time between 0.001 and 7.5 seconds.");
        }
        catch (FileNotFoundException)
        {
            return new(1, DefaultMoveTime);
        }
    }

    public static ResearchSettings Set(string path, string id, string value)
    {
        var settings = Load(path);
        if (id == ScoringRules.OptionId)
        {
            if (!ScoringRules.IsValid(value)) throw new ArgumentException("invalid scoring rule");
            settings = settings with { ScoringRule = value };
        }
        else if (id == AvoidFutileEndgameExtensionsId)
            settings = settings with { AvoidFutileEndgameExtensions = ParseSwitch(value) };
        else if (id == MoveTimeId)
        {
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) || !IsValidMoveTime(seconds))
                throw new ArgumentException("Thinking time must be between 0.001 and 7.5 seconds. Use a decimal point.");
            settings = settings with { MaxThinkingTimePerMoveSeconds = seconds };
        }
        else throw new ArgumentException($"Unknown research option: {id}");
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, settings.ToJson() + Environment.NewLine);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
        return settings;
    }

    public string ToJson() => JsonSerializer.Serialize(this, Json);
}
