using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// A fighter on his way: what goes along when a player is handed over or saved, and what he is made from where he is taken up. All
// of a hand-over is taken as it is, but for the lock of one that goes again since the server it went to fell, or that was held too
// long. A save is some turns old: its heat and its waits are cooled for the time since, and its lock is let go, for nobody saw those
// turns. What a neighbour showed of him is newer than the save, so where the two say different things of his suit and body, the
// neighbour is believed.
public sealed partial class Cell
{
    // Those taken up from a save, or from a hand-over that went again, since the last run, whether they have marked somebody or not.
    // The lock of one who has begins in the next run.
    private readonly HashSet<int> locksBeginAnew = [];

    // All of a member's fighter that goes along; null without a fight.
    private SavedFight? FightOf(int playerId) => fighters.TryGetValue(playerId, out var he) ? SavedFight.Of(he.Save()) : null;

    // One who is cold, waits for nothing and has marked nobody, by what is known of how hurt he is; null without a fight.
    private FighterSaved? Cold(Condition known, int? bodyTenths = null)
    {
        if (Fight is null)
        {
            return null;
        }

        var (suit, body) = PointsOf(known, Fight.Figures);
        return new(suit, bodyTenths ?? body, 0, Turn, 0, 0, 0, 0, [], 0, 0);
    }

    // The points of a percent of the suit and a word for the body, which is never whole for one who is hurt.
    private static (int SuitTenths, int BodyTenths) PointsOf(Condition known, FightFigures figures) => (
        (int)((long)figures.SuitTenths * known.Suit / 100),
        known.Body switch
        {
            BodyState.Downed => 0,
            BodyState.Damaged => figures.BodyTenths - 1,
            _ => figures.BodyTenths,
        });

    // The fighter of one that is taken up, from its save; null without one, and for one from before the fight: then his condition is
    // all that is known. That is the save's own, or, when he is shown, what a neighbour showed last.
    private FighterSaved? FighterIn(SavedPlayer? save, Member member, bool isShown)
    {
        if (Fight is null || save?.Player.Fight is not { } saved)
        {
            return null;
        }

        // Before its first tick a cell knows no turn: then no time has passed yet, and the first run counts it.
        var turn = Turn == 0 ? saved.Reckoned : Turn;
        var he = saved.ToFighterSaved() with { Reckoned = Math.Min(saved.Reckoned, turn), Lock = 0 };
        if (save.Turn < lastWholeAt && member.Condition.Body != BodyState.Downed)
        {
            var whole = Fighter.From(save.Player.PlayerId, he, Fight.Figures, turn);
            whole.MakeWhole(Fight.Figures, turn);
            he = whole.Save();
        }

        if (isShown && member.Condition != ConditionOf(save))
        {
            var (suit, body) = PointsOf(member.Condition, Fight.Figures);
            he = he with { SuitTenths = suit, BodyTenths = body };
        }

        return member.Away || he.BodyTenths == 0 ? he with { Marked = 0 } : he;
    }

    // Whom one had marked when he was saved or handed over he has marked still, and from the turn that is run the lock grows
    // from nothing. Whether that one is here, and can be marked, the run asks next.
    private void BeginLocksAnew(uint turn)
    {
        foreach (var playerId in locksBeginAnew)
        {
            if (fighters.TryGetValue(playerId, out var he) && he.Marked is { } marked)
            {
                he.Mark(null);
                he.Mark(marked, turn);
            }
        }

        locksBeginAnew.Clear();
    }
}
