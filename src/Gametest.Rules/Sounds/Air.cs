using Gametest.Logic;

namespace Gametest.Rules.Sounds;

/// <summary>What the way through the air does to a sound besides making it weaker: it comes later, and duller.</summary>
public static class Air
{
    /// <summary>Sound goes this far in a second.</summary>
    public const double MetresPerSecond = 330;

    /// <summary>Nothing is taken away.</summary>
    public const double OpenHz = 20_500;

    /// <summary>The dullest a sound gets.</summary>
    public const double DullestHz = 350;

    /// <summary>How much later it is heard.</summary>
    /// <param name="metres">How far away it is.</param>
    /// <returns>The delay in milliseconds.</returns>
    public static double DelayMs(double metres) => Math.Max(0, metres) / MetresPerSecond * 1000;

    /// <summary>What the air leaves: everything close by, 6 kHz at 100 m, and under 1 kHz at a kilometre; less in fog and behind a ridge.</summary>
    /// <param name="metres">How far away it is.</param>
    /// <param name="weather">The weather.</param>
    /// <param name="clearLine">Whether the line to it is clear.</param>
    /// <returns>The highest frequency that is left.</returns>
    public static double CutoffHz(double metres, Weather weather = Weather.Clear, bool clearLine = true)
    {
        var hz = OpenHz / (1 + (Math.Max(0, metres - 4) / 40));
        hz *= weather == Weather.Fog && metres > 10 ? 0.75 : 1;
        hz *= clearLine ? 1 : 0.5;
        return Math.Clamp(hz, DullestHz, OpenHz);
    }
}
