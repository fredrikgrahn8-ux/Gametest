namespace Gametest.Logic.Fights;

/// <summary>
/// The chance in a hit. It is no row of numbers drawn one after another: each throw is reckoned by itself from a seed and from
/// what it is thrown for, so it is the same on every server and in whatever order people come. The seed is the servers'
/// secret: whoever has it can reckon every throw in advance. To stay one it takes all 64 bits from a cryptographic source,
/// one seed for all servers of a match, and no exact throw is ever sent to anybody.
/// </summary>
public static class FightChance
{
    /// <summary>
    /// What a hit is worth by chance, in thousandths of an ordinary one: as much as <see cref="FightFigures.HarmVariesPerMille"/>
    /// below 1000 to as much above, both ends too, each as likely as the next.
    /// </summary>
    /// <param name="seed">The server's secret seed.</param>
    /// <param name="turn">The turn of the hit.</param>
    /// <param name="shooter">The number of the one who shoots.</param>
    /// <param name="ability">What he fires.</param>
    /// <param name="figures">The figures of the fight.</param>
    public static int Of(ulong seed, uint turn, int shooter, FightAbility ability, FightFigures figures)
    {
        var mixed = Mixed(seed);
        mixed = Mixed(mixed ^ turn);
        mixed = Mixed(mixed ^ unchecked((uint)shooter));
        mixed = Mixed(mixed ^ unchecked((uint)ability));

        // The high half of the product spreads all 64 bits evenly over the span.
        var span = (2UL * (uint)figures.HarmVariesPerMille) + 1;
        return 1000 - figures.HarmVariesPerMille + (int)Math.BigMul(mixed, span, out _);
    }

    /// <summary>Which third a throw of <see cref="Of"/> is in: a graze under a third of the span below 1000, a bite over a third above it, else a hit.</summary>
    /// <param name="thousandths">The throw, in thousandths of an ordinary hit.</param>
    /// <param name="figures">The figures of the fight.</param>
    public static FightHeft HeftOf(int thousandths, FightFigures figures)
    {
        var three = 3 * (thousandths - 1000);
        return three < -figures.HarmVariesPerMille ? FightHeft.Graze
            : three > figures.HarmVariesPerMille ? FightHeft.Bite
            : FightHeft.Hit;
    }

    // The finisher of SplitMix64, written out: what Random and HashCode answer may change from one version of .NET or one run to the next.
    private static ulong Mixed(ulong bits)
    {
        unchecked
        {
            bits = (bits ^ (bits >> 30)) * 0xBF58476D1CE4E5B9UL;
            bits = (bits ^ (bits >> 27)) * 0x94D049BB133111EBUL;
            return bits ^ (bits >> 31);
        }
    }
}
