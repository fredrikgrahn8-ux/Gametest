using Gametest.Logic;
using Gametest.Logic.Places;
using Gametest.Rules.Gui;
using Gametest.Rules.Solids;

namespace Gametest.Rules.Fights;

/// <summary>
/// What the screen says of cover before a press: what the marked one is behind, and what the own player is behind, against the marked one, or
/// when nobody is marked against whoever is said to aim (<see cref="GuiMatch.WhoAims"/>). It is this window's own reckoning, by the one rule and the places
/// that are shown; after a shot it is the server that says what took it. Only in a world with a fight. Not thread-safe.
/// </summary>
public sealed class CoverWords
{
    private readonly CoverWord his = new();
    private readonly CoverWord own = new();

    /// <summary>What the client knows, with what is said of cover now.</summary>
    /// <param name="sees">What the client knows. The own place is taken from it.</param>
    /// <param name="marked">The marked player's id, in the picture or not; 0 for none.</param>
    /// <param name="solids">All that is solid in the world.</param>
    /// <param name="ground">The ground, or null for level ground. It is known within the small world.</param>
    /// <param name="drawnAt">Where another is drawn, by the id, in centimetres; null for one who is not.</param>
    public ClientSees Look(ClientSees sees, int marked, SolidWorld solids, Ground? ground, Func<int, (int XCm, int ZCm)?> drawnAt)
    {
        ArgumentNullException.ThrowIfNull(sees);
        ArgumentNullException.ThrowIfNull(solids);
        ArgumentNullException.ThrowIfNull(drawnAt);
        var me = (sees.XCm, sees.ZCm);
        var isUp = sees is { Fight: not null, Word: not { Kind: WordKind.Silent }, Suit.Body: not BodyState.Downed };
        return sees with
        {
            TargetCover = Of(his, marked, him => (me, him)),
            OwnCover = Of(own, marked != 0 ? marked : GuiMatch.WhoAims(sees)?.Id ?? 0, him => (him, me)),
        };

        // Against one who lies there, or who is not drawn, nothing covers anybody.
        Covered Of(CoverWord word, int about, Func<(int XCm, int ZCm), ((int XCm, int ZCm) From, (int XCm, int ZCm) To)> line) =>
            isUp && about != 0 && sees.Others.Any(o => o.Id == about && !o.LiesDown) && drawnAt(about) is { } him
                ? word.Look(Between(line(him)), about, sees.NowMs)
                : word.Look(Covered.Open, 0, sees.NowMs);

        Covered Between(((int XCm, int ZCm) From, (int XCm, int ZCm) To) line) => solids.Between(
            IsKnown(line.From) && IsKnown(line.To) ? ground : null, line.From.XCm, line.From.ZCm, line.To.XCm, line.To.ZCm, sees.Fight!.Figures.Reach).By;
    }

    private static bool IsKnown((int XCm, int ZCm) at) => Math.Max(Math.Abs(at.XCm), Math.Abs(at.ZCm)) <= CoarseMap.HalfSizeCm;
}
