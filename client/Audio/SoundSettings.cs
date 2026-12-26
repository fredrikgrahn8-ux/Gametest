using Godot;

namespace Gametest.Client.Audio;

/// <summary>How loud the player wants it: the whole, the wind and rain by themselves, and whether all is muted. The
/// sliders are kept from one start to the next. A mute is not: a game that starts silent looks broken.</summary>
internal static class SoundSettings
{
    /// <summary>The quietest a slider goes, in dB; there it is silent.</summary>
    public const double SilentDb = -40;

    /// <summary>A window that another program is before is heard half as loud, which is this to the ear.</summary>
    public const double UnfocusedDb = -10;

    private const string File = "user://sound.cfg";
    private const string Section = "sound";

    /// <summary>The whole, in dB.</summary>
    public static double AllDb { get; private set; }

    /// <summary>Wind and rain, in dB on top of the whole.</summary>
    public static double WindDb { get; private set; }

    /// <summary>Whether all is muted.</summary>
    public static bool Muted { get; private set; }

    /// <summary>Reads what was kept; what is missing is as it is from the start.</summary>
    public static void Load()
    {
        using var kept = new ConfigFile();
        if (kept.Load(File) != Error.Ok)
        {
            return;
        }

        AllDb = Math.Clamp(kept.GetValue(Section, "all_db", 0.0).AsDouble(), SilentDb, 6);
        WindDb = Math.Clamp(kept.GetValue(Section, "wind_db", 0.0).AsDouble(), SilentDb, 6);
    }

    /// <summary>Sets the sliders.</summary>
    public static void Set(double allDb, double windDb)
    {
        (AllDb, WindDb) = (allDb, windDb);
        Save();
    }

    /// <summary>Mutes, or lets it be heard again.</summary>
    public static void Mute(bool muted) => Muted = muted;

    private static void Save()
    {
        using var kept = new ConfigFile();
        kept.SetValue(Section, "all_db", AllDb);
        kept.SetValue(Section, "wind_db", WindDb);
        if (kept.Save(File) is var error and not Error.Ok)
        {
            GD.PrintErr($"sound: the settings could not be kept: {error}");
        }
    }
}
