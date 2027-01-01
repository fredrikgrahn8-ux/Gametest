using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// A fighter on his way: what goes along when a player is handed over or saved, and what he is made from where he is taken up. All
// of a hand-over is taken as it is, but for the lock and the aim of one that goes again since the server it went to fell, or that was held
// too long. A save is some turns old: its heat and its waits are cooled for the time since, and its lock and its aim are let go, for
// nobody saw those turns. What a neighbour showed of him is newer than the save, so where the two say different things of his suit and body, the
// neighbour is believed.
//
// And two who fight across a border. Whoever stands on another server and is marked here is in the rules here too, as he is seen, for
// the turn that is run and no longer. A hit on him is reckoned here and taken there: it goes to his server alone, some turns over,
// and is taken once. One who is between two servers can be marked and not fired at, and an aim at him that is done just then is stopped.
public sealed partial class Cell
{
    // Those taken up from a save, or from a hand-over that went again, since the last run, whether they have marked somebody or not.
    // The lock of one who has begins in the next run.
    private readonly HashSet<int> locksBeginAnew = [];

    // Those who are marked here and are no members, and of them those who are seen from here in the turn that is run, each with the
    // server that shows him: 0 for one who is only on his way (a bridge).
    private readonly HashSet<int> markedElsewhere = [];
    private readonly Dictionary<int, (Fighter He, int Server)> across = [];

    // The shots of the last turns that go to another server, each with that server: with its harm, or only to be seen there.
    private readonly List<(int Server, FightShot Shot)> shotsAcross = [];

    // Those that have come from the neighbours since the last run, those that are known again if they come once more, and those that
    // hit somebody in the last run, or would have if the one they were fired at had been here.
    private readonly List<FightShot> shotsThatCame = [];
    private readonly HashSet<(int Who, uint Number, uint Turn)> shotsKnown = [];
    private readonly List<FightShot> shotsFelt = [];
    private readonly List<FightShot> shotsNotTaken = [];

    /// <summary>
    /// The shots of the last turns that go to a neighbour with the copies. The harm goes to the one that showed the player hit when the
    /// shot was fired, and to no other, so that it cannot be taken twice; without harm it goes to all that are near enough
    /// (<see cref="NeighboursNear"/>), to be seen there. It is asked for once a turn, after <see cref="RunFight"/>.
    /// </summary>
    /// <param name="server">The neighbour.</param>
    /// <returns>The shots.</returns>
    public IReadOnlyList<FightShot> ShotsFor(int server) => [.. shotsAcross.Where(s => s.Server == server).Select(s => s.Shot)];

    /// <summary>
    /// Takes the shots that came with a neighbour's copies. One without harm is only told of (<see cref="ShotsToTell"/>). Any other hits
    /// once, in the next <see cref="RunFight"/>, however often it comes, and not at all when the one it was fired at is not here in that
    /// turn or stands in town (<see cref="ShotsNotTaken"/>). One that is too old to be known again is not taken, nor one from a turn as
    /// far ahead. Ignored without <see cref="Fight"/>.
    /// </summary>
    /// <param name="shots">The shots; null for none.</param>
    /// <param name="turn">The turn they came in.</param>
    public void TakeShots(FightShot[]? shots, uint turn)
    {
        if (Fight is null)
        {
            return;
        }

        foreach (var shot in shots ?? [])
        {
            if (Math.Abs((long)shot.Turn - turn) >= ShotIsNewsForTurns)
            {
                continue;
            }

            if (shotsKnown.Add((shot.Who, shot.Number, shot.Turn)))
            {
                shotsThatCame.Add(shot);
            }
            else if (shot is { HarmTenths: 0, Heft: not 0 })
            {
                wordsThatCame.Add(shot);
            }
        }
    }

    /// <summary>
    /// The shots fired on other servers that hit somebody here in the last <see cref="RunFight"/>, each with the harm it did here, where
    /// it is known how hot the one is who was hit.
    /// </summary>
    /// <returns>The shots, until the next run.</returns>
    public IReadOnlyList<FightShot> ShotsFelt() => shotsFelt;

    /// <summary>
    /// The shots fired on other servers at somebody who was no longer here, or stood in town, in the last <see cref="RunFight"/>: they
    /// are lost. Those who see them are told of them as of shots that did nothing (<see cref="ShotsToTell"/>); that they were lost is known here alone.
    /// </summary>
    /// <returns>The shots, each once, until the next run.</returns>
    public IReadOnlyList<FightShot> ShotsNotTaken() => shotsNotTaken;

    // All of a member's fighter that goes along, and what the cell itself knows of it; null without a fight. Where an aim began and where
    // one was put back to say nothing any more when a save is taken up.
    private SavedFight? FightOf(int playerId, Member member, bool isHandedOver)
    {
        if (!fighters.TryGetValue(playerId, out var he))
        {
            return null;
        }

        var isSlowed = he.OnlyWalksUntil != 0 && member.Slowed.Until == he.OnlyWalksUntil;
        var fight = SavedFight.Of(he.Save()) with { SlowedIn = isSlowed ? member.Slowed.In : 0 };
        return !isHandedOver ? fight : fight with
        {
            AimBeganXCm = member.AimBeganAt?.XCm ?? 0,
            AimBeganZCm = member.AimBeganAt?.ZCm ?? 0,
            PutBack = Lately(member.PutBackToWalk),
        };
    }

    // The rest of what came with a fighter, once he is one here: from which turn he is held to a walk, and where his aim began.
    private void GoesOnFrom(int playerId, Member member, SavedFight? fight, bool letsAimGo)
    {
        if (fight is null || !fighters.TryGetValue(playerId, out var he))
        {
            return;
        }

        if (fight.SlowedIn != 0)
        {
            member.Slowed = (he.OnlyWalksUntil, Math.Min(fight.SlowedIn, Math.Max(Turn, he.Reckoned)));
        }

        (member.PutBackToWalk, member.HasWorked) = (fight.PutBack, fight.HasWorked);
        if (letsAimGo)
        {
            he.LetAimGo();
        }
        else if (he.Aims is not null)
        {
            member.BringsAim(new(fight.AimBeganXCm, fight.AimBeganZCm, 0));
        }
    }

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

        return member.Away || he.BodyTenths == 0 ? he with { Marked = 0 } : WithoutAnOldMark(he, saved.Reckoned, again: false);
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

    // Everybody who is marked here and is no member is looked for once: where he stands, whether he lies, how he moves and when he last
    // fired. One who has walked on since he was handed over is shown twice: he stands where he went, and is what his new server says.
    private void SeeAcross()
    {
        markedElsewhere.Clear();
        across.Clear();
        foreach (var (_, he) in fighters)
        {
            if (he.Marked is { } marked && !members.ContainsKey(marked))
            {
                markedElsewhere.Add(marked);
            }
        }

        if (markedElsewhere.Count == 0)
        {
            return;
        }

        foreach (var (playerId, bridge) in bridges)
        {
            if (markedElsewhere.Contains(playerId))
            {
                stands[playerId] = (bridge.State, 0);
                Sees(playerId, 0, bridge.Condition.Body, bridge.ShotTurn);
            }
        }

        foreach (var (server, (players, _)) in shadows)
        {
            foreach (var player in players)
            {
                // The first server that shows him, as everywhere else.
                if (markedElsewhere.Contains(player.PlayerId) && !(across.TryGetValue(player.PlayerId, out var known) && known.Server != 0))
                {
                    stands.TryAdd(player.PlayerId, (player.State, 0));
                    Sees(player.PlayerId, server, (BodyState)player.Body, player.ShotTurn);
                }
            }
        }
    }

    private void Sees(int playerId, int server, BodyState body, uint shotTurn)
    {
        var he = Fighter.Elsewhere(playerId, Fight!.Figures);
        he.Movement = MovementOfOther(playerId);
        he.SeenAs(body == BodyState.Downed, shotTurn == 0 ? 0 : shotTurn + (uint)Fight.Figures.ShowsTurns);
        across[playerId] = (he, server);
    }

    // The rules are given them among the members, for the one run. Outside it a fighter is always a member.
    private void LetIn()
    {
        foreach (var (playerId, (he, _)) in across)
        {
            fighters.Add(playerId, he);
        }
    }

    private void LetOut()
    {
        foreach (var playerId in across.Keys)
        {
            fighters.Remove(playerId);
        }
    }

    private bool IsOnHisWay(int? playerId) => playerId is { } id && across.TryGetValue(id, out var he) && he.Server == 0;

    // The rules pass over a hit on one who is not here without a word, so it is asked first. What is not taken now is not taken later.
    // Whoever may see it, or the one who fired it, is told by the servers near them that it was taken, the one that sent it among them.
    // Where it was fired from is in the sound of it, which comes in the same list. From one who lay there before the turn nothing is taken.
    private void TakeWhatCame(uint turn)
    {
        shotsFelt.Clear();
        shotsNotTaken.Clear();
        foreach (var shot in shotsThatCame)
        {
            if (shot.HarmTenths == 0)
            {
                SeesGoPast(shot);
            }
            else if (members.TryGetValue(shot.At, out var member) && !InTown(member.State))
            {
                var worth = fightTurn!.Take(turn, fighters[shot.At], shot.Who, shot.HarmTenths, (FightAbility)shot.Ability, fightEvents);
                shotsFelt.Add(shot with { HarmTenths = worth });
                var seen = shot with { HarmTenths = 0, Heft = stands[shot.At].Left > 0 ? shot.Heft : (byte)0 };
                shotsToTell.Add(seen);
                GoesPast(seen, SoundOf(KeyOf(seen)) is { } sound ? new(sound.XCm, sound.ZCm, 0) : member.State, member.State);
            }
            else
            {
                shotsNotTaken.Add(shot);
                shotsToTell.Add(shot with { HarmTenths = 0, Heft = 0 });
            }
        }

        shotsThatCame.Clear();
        TellWhatWaited(turn);
        shotsKnown.RemoveWhere(s => s.Turn + ShotIsNewsForTurns <= turn);
        shotsAcross.RemoveAll(s => s.Shot.Turn + ShotGoesAlongTurns <= turn);
    }

    // The place number of one who may stand on another server; 0 when he is not seen any more. It is asked once a fall.
    private byte PlaceOf(int playerId)
    {
        if (members.TryGetValue(playerId, out var member))
        {
            return member.Place;
        }

        foreach (var (players, _) in shadows.Values)
        {
            foreach (var player in players)
            {
                if (player.PlayerId == playerId)
                {
                    return player.Place;
                }
            }
        }

        return bridges.TryGetValue(playerId, out var bridge) ? bridge.Place : (byte)0;
    }

    // What the bridge of one who is on his way keeps of his fight: until when he aims and whom he has marked then, which is not always the
    // one he began it at, for those who see him; how he is held to a walk, which goes on from his last run here; and whether his hands have
    // worked since that run. Once his hand-over is sent the other server holds him to it.
    private readonly record struct BridgeFight(uint AimGoesAt, int Marked, (uint Until, uint In) Slowed, WalkPutBack? PutBack, bool HasWorked, bool IsSent)
    {
        public static BridgeFight Of(SavedFight? fight) => fight is null ? default
            : new(fight.GoesAt, fight.Aims == 0 ? 0 : fight.Marked, (fight.OnlyWalksUntil, fight.SlowedIn), fight.PutBack, false, false);

        // Also for a while after it is over, for he may have been put back over there.
        public bool IsSentSlowed(uint turn) => IsSent && Slowed.Until != 0 && turn < Slowed.Until + WalkPutBackEveryTurns;
    }
}
