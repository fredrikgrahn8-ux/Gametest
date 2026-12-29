using Gametest.Logic.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Fights;

/// <summary>What the fight of one world is reckoned with, the same on every cell server of it.</summary>
/// <param name="Figures">The figures, as <see cref="FightFile"/> reads them from <paramref name="Json"/>.</param>
/// <param name="Seed">What every throw is made from. It is for the servers only: whoever had it could reckon the next throw. It goes to no client and into no log.</param>
/// <param name="Json">The text of the file, which every client is given in its <see cref="Welcome"/>.</param>
public sealed record FightWorld(FightFigures Figures, ulong Seed, string Json)
{
    /// <summary>The fight that the world module gave with its assignment.</summary>
    /// <param name="preset">The preset the world runs.</param>
    /// <param name="given">The assignment.</param>
    /// <returns>The fight; null when the preset has none.</returns>
    /// <exception cref="InvalidDataException">The preset has a fight and no file came with it, or the file is not in the form.</exception>
    public static FightWorld? Of(Preset preset, AssignmentReply given)
    {
        ArgumentNullException.ThrowIfNull(preset);
        ArgumentNullException.ThrowIfNull(given);
        if (!preset.Fight)
        {
            return null;
        }

        var json = given.FightJson ?? throw new InvalidDataException("the preset has a fight, and no file came with it");
        return new FightWorld(FightFile.Parse(json), given.FightSeed, json);
    }

    /// <summary>What it says of itself, without the seed: whoever writes this down gives nothing away.</summary>
    public override string ToString() => $"{nameof(FightWorld)} {{ Json = {Json} }}";
}
