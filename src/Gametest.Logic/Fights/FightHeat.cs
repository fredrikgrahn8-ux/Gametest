using static Gametest.Logic.Fights.FightFigures;

namespace Gametest.Logic.Fights;

/// <summary>The heat of a suit, in hundredths of a point, 0 to 10 000. A heat outside that is refused.</summary>
public static class FightHeat
{
    /// <summary>All the heat a suit can have.</summary>
    public const int Full = FullHundredths;

    /// <summary>The heat after so many turns have passed: never below 0.</summary>
    /// <param name="heat">The heat before them.</param>
    /// <param name="turns">How many turns have passed.</param>
    /// <param name="figures">The figures of the fight.</param>
    public static int Cooled(int heat, uint turns, FightFigures figures) =>
        (int)Math.Max(0, Within(heat, 0, Full, nameof(heat)) - ((long)turns * figures.HeatCools));

    /// <summary>The heat after a change, held within 0 and <see cref="Full"/>.</summary>
    /// <param name="heat">The heat before it.</param>
    /// <param name="change">How much hotter, in hundredths of a point; below 0 cooler.</param>
    public static int With(int heat, int change) => (int)Math.Clamp((long)Within(heat, 0, Full, nameof(heat)) + change, 0, Full);

    /// <summary>What the hits of one so hot are worth: all, and from the heat that costs evenly less, up to full heat.</summary>
    /// <param name="heat">The heat of the one who shoots.</param>
    /// <param name="figures">The figures of the fight.</param>
    public static FightShare Worth(int heat, FightFigures figures)
    {
        var above = Within(heat, 0, Full, nameof(heat)) - figures.HeatCostsFrom;
        if (above <= 0)
        {
            return FightShare.Whole;
        }

        var all = 1000L * (Full - figures.HeatCostsFrom);
        return FightShare.Whole.Times(all - ((long)figures.HeatCostsPerMille * above), all);
    }

    /// <summary>Whether one so hot is overheated: from the figure itself.</summary>
    /// <param name="heat">The heat.</param>
    /// <param name="figures">The figures of the fight.</param>
    public static bool IsOver(int heat, FightFigures figures) => Within(heat, 0, Full, nameof(heat)) >= figures.HeatOverFrom;
}
