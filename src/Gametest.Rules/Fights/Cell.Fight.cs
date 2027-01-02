using System.Runtime.InteropServices;
using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// The fight in the cell, where the preset has the key "fight". Every member has a Fighter, and the rules (Gametest.Logic.Fights) are
// run once a turn, between the messages and the tick.
//
// There is one truth, the fighter. What the rest of the cell, the neighbours and the screens read, the lock (locks) and the suit and
// body (Member.Condition), is a copy of it that Mirror alone writes, at once and for the one whose fighter was changed. Everything
// else that would change them goes to the fighter: Unmark, Mend and MakeWhole. They do as before in a world without a fight.
//
// Nothing is looked up once a shot: where everybody stands is put down once a turn, and Seen is never asked from here.
public sealed partial class Cell
{
    private readonly Dictionary<int, Fighter> fighters = [];

    // Where each member stands in the turn that is run, and what suit and body had left before it, in tenths of a point.
    // And where those on other servers stand whom somebody here has marked (SeeAcross).
    private readonly Dictionary<int, (State At, int Left)> stands = [];

    private readonly List<FightEvent> fightEvents = [];
    private FightTurn? fightTurn;
    private FightGround? fightGround;

    /// <summary>
    /// One turn of the fight: all that was pressed (<see cref="Press"/>) and can go now, judged at once. It is run after the turn's
    /// messages and before anybody is handed over, copied to a neighbour or shown the turn (<see cref="Tick"/>). First whoever is
    /// farther than <see cref="AimedShot.RangeCm"/> away, gone, down or in town is no longer marked by anybody. Last come the hits of
    /// those who fired on another server (<see cref="TakeShots"/>), so that two who fire at each other in the same turn both hit. What
    /// each is to be answered is in <see cref="AnswersToTell"/>, and what each is told of the shots, after the tick, in <see cref="ShotsToTell"/>.
    /// </summary>
    /// <param name="turn">The turn.</param>
    /// <returns>What happened, until the next run; nothing without <see cref="Fight"/>. A press that the cell refused itself is not in it.</returns>
    public IReadOnlyList<FightEvent> RunFight(uint turn)
    {
        if (Fight is null)
        {
            return [];
        }

        ranIn = turn;
        stands.Clear();
        shotsToTell.Clear();
        inShots.Clear();
        foreach (var (playerId, member) in members)
        {
            var he = fighters[playerId];
            he.Movement = MustStand(playerId, he) && member.MostMoved is { } most ? most : HowMoves(member);
            member.ForgetMostMoved();
            stands[playerId] = (member.State, he.SuitTenths + he.BodyTenths);
        }

        SeeAcross();
        BeginLocksAnew(turn);
        AskTheTown(turn);
        foreach (var (playerId, he) in fighters)
        {
            if (he.Marked is { } marked && !StaysMarked(playerId, marked))
            {
                Unmark(playerId);
            }
        }

        JudgePresses(turn);
        fightEvents.Clear();
        LetIn();
        (fightTurn ??= new(Fight.Figures, Fight.Seed)).Run(turn, fighters, CollectionsMarshal.AsSpan(presses), fightGround ??= new(this), fightEvents);
        LetOut();
        TakeWhatCame(turn);
        AnswerPresses(turn);
        foreach (var told in fightEvents)
        {
            // Fired at somebody, whether it got there or not.
            if (told is { Kind: FightEventKind.Went, At: not null })
            {
                members[told.Who].ShotTurn = turn;
                ShotIsLoud(told.Who, members[told.Who].State, turn);
                Tells(told);
            }
            else if (told.Kind == FightEventKind.Began)
            {
                members[told.Who].AimBeganAt = members[told.Who].State;
            }
        }

        RememberShots(turn);
        TellWhatWasBrought(turn);

        foreach (var (playerId, member) in members)
        {
            ShowHarm(playerId, member, turn);
            var he = fighters[playerId];
            SeeIfSlowed(member, he.OnlyWalksUntil, turn);
            if (he.Aims is null)
            {
                member.AimBeganAt = null;
            }
        }

        return fightEvents;
    }

    /// <summary>What the fight knows of a member, for the tests and the log. Only the cell changes it.</summary>
    /// <param name="playerId">The player.</param>
    /// <returns>The fighter; null without <see cref="Fight"/> and for one who is not a member.</returns>
    public Fighter? FighterOf(int playerId) => fighters.GetValueOrDefault(playerId);

    // What the rest of the cell reads of a fighter. The suit is said in whole percent, rounded up, so that it is nought only when it is
    // spent. From then on the body is hurt, and it is said to be so also when it is hurt under a suit, as one who came in may be.
    private static Condition ShownOf(Fighter he, FightFigures figures)
    {
        var suit = he.SuitTenths == 0 ? 0 : (int)(((100L * he.SuitTenths) + figures.SuitTenths - 1) / figures.SuitTenths);
        return new(suit, he.IsDown ? BodyState.Downed : suit == 0 || he.BodyTenths < figures.BodyTenths ? BodyState.Damaged : BodyState.Healthy);
    }

    // The only place that writes these two in a world with a fight.
    private void Mirror(int playerId, Member member)
    {
        var he = fighters[playerId];
        member.Condition = ShownOf(he, Fight!.Figures);
        if (he.Marked is { } marked)
        {
            locks[playerId] = (marked, he.Lock / 10); // hundredths of a percent, and tenths
        }
        else
        {
            locks.Remove(playerId);
        }
    }

    // One who comes here. He may have been reckoned to a later turn than this cell has run: those turns he has had already.
    private void BeginsToFight(int playerId, Member member, FighterSaved? saved)
    {
        if (Fight is null || saved is null)
        {
            return;
        }

        fighters[playerId] = Fighter.From(playerId, saved, Fight.Figures, Math.Max(Turn, saved.Reckoned));
        Mirror(playerId, member);
    }

    // One who is no longer a member. Those who have marked him let go in the next run.
    private void EndsFighting(int playerId)
    {
        fighters.Remove(playerId);
        locksBeginAnew.Remove(playerId);
        ForgetPresses(playerId);
        Unmark(playerId);
    }

    // Whom he has marked, and his lock, are let go at once. Whether there was anybody.
    private bool Unmark(int playerId)
    {
        if (!fighters.TryGetValue(playerId, out var he))
        {
            return locks.Remove(playerId);
        }

        var had = he.Marked is not null;
        he.Mark(null);
        Mirror(playerId, members[playerId]);
        return had;
    }

    // Suit and body are whole; one who lies there stands. The heat and what he waits for are as before.
    private void Mend(int playerId, Member member)
    {
        if (!fighters.TryGetValue(playerId, out var he))
        {
            member.Condition = Condition.Fresh;
            return;
        }

        he.Mend(Fight!.Figures);
        Mirror(playerId, member);
    }

    // Everything that a fight takes of him is as it was before: the suit, the body, the heat, what he waits for, and the harm he is shown.
    private void MakeWhole(int playerId, Member member)
    {
        if (fighters.TryGetValue(playerId, out var he))
        {
            he.MakeWhole(Fight!.Figures, Turn);
        }

        Mend(playerId, member);
        member.HitDamage = 0;
    }

    // One who is down or gone the rules let go of themselves, in the same run.
    private bool StaysMarked(int playerId, int marked) =>
        stands.TryGetValue(marked, out var target)
        && !InTown(target.At)
        && DistanceCm(stands[playerId].At, target.At) <= AimedShot.RangeCm;

    // Whether one may be marked in a world with a fight: whoever is down or in town would be let go in the next run.
    private bool IsOutOfTheFight(Other other) => Fight is not null && ((BodyState)other.Body == BodyState.Downed || InTown(other.State));

    // What the run did to one: shown at once, and felt, however little of a percent it was.
    private void ShowHarm(int playerId, Member member, uint turn)
    {
        var (he, had, before) = (fighters[playerId], stands[playerId].Left, member.Condition);
        Mirror(playerId, member);
        if (he.SuitTenths + he.BodyTenths >= had)
        {
            return;
        }

        // The last turn that was shown, as for today's shots: one hit in the very turn all are made whole is made whole too.
        member.HitAt = Turn;
        member.HitDamage += Math.Max(1, before.Suit - member.Condition.Suit);
        if (he.IsDown)
        {
            Falls(playerId, member, turn, ShotThatFelled(playerId, had));
        }
    }

    // The shots of a turn hit in the order they are told in, and after them those from other servers.
    private (int Who, FightAbility? Ability) ShotThatFelled(int playerId, int left)
    {
        foreach (var told in fightEvents)
        {
            left -= told.At == playerId ? told.HarmTenths : 0;
            if (left <= 0)
            {
                return (told.Who, told.Ability);
            }
        }

        foreach (var shot in shotsFelt)
        {
            left -= shot.At == playerId ? shot.HarmTenths : 0;
            if (left <= 0)
            {
                return (shot.Who, (FightAbility)shot.Ability);
            }
        }

        return default;
    }

    // He is down since this turn. His mark went with the fall. Whose shot it was he is told only if he was aware of them.
    private void Falls(int playerId, Member member, uint turn, (int Who, FightAbility? Ability) shot)
    {
        if (Trial is not null)
        {
            var by = member.SawUp.Contains(shot.Who) ? PlaceOf(shot.Who) : (byte)0;
            FallsInTrial(playerId, member, turn, NameOf(shot.Ability), by);
        }
    }

    private static TrialHit NameOf(FightAbility? ability) => ability switch
    {
        FightAbility.ControlledBurst => TrialHit.ControlledBurst,
        FightAbility.CoveringFire => TrialHit.CoveringFire,
        _ => TrialHit.Unknown,
    };

    // What stands between two in the turn that is run. All or nothing, until cover has degrees. At one who is between two servers nothing
    // gets, for nobody is there to be hit: an aim that is done just then has come to nothing.
    private sealed class FightGround(Cell cell) : IFightGround
    {
        public FightSight Sight(int from, int at) => IsBehind(from, at) ? FightSight.Still : FightSight.Clear;

        public int GetsThere(int from, int at) => cell.IsOnHisWay(at) || IsBehind(from, at) ? 0 : 1000;

        private bool IsBehind(int from, int at)
        {
            var target = cell.stands[at].At;
            return cell.Behind(cell.stands[from].At, target.XCm, target.ZCm);
        }
    }
}
