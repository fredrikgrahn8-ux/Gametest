namespace Gametest.Rules.Sounds;

/// <summary>How far the two volumes go that the player sets.</summary>
public static class VolumeSlider
{
    /// <summary>The quietest a slider goes, in dB; there it is silent.</summary>
    public const double SilentDb = -40;

    /// <summary>The loudest: as the sounds are made. The master's volume comes after its limiter, so more there would go over the ceiling. The wind and the rain go into the master before it, and end at the same place.</summary>
    public const double FullDb = 0;

    /// <summary>A volume that was kept from an earlier start, held within the slider.</summary>
    /// <param name="db">What was kept, in dB.</param>
    /// <returns>The volume, in dB.</returns>
    public static double Kept(double db) => Math.Clamp(db, SilentDb, FullDb);
}
