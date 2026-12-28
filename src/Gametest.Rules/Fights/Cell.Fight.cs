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
    private readonly Dictionary<int, (State At, int Left)> stands = [];

    // One press of each that has pressed since the last run, by who it is, so that they are judged in the same order everywhere.
    private readonly SortedDictionary<int, FightPress> pressed = [];
    private readonly List<FightPress> presses = [];
    private readonly List<FightEvent> fightEvents = [];
    private FightTurn? fightTurn;
    private FightGround? fightGround;

    /// <summary>A member presses an ability. It is judged in the next <see cref="RunFight"/>; of several before that the first counts. Ignored without <see cref="Fight"/> and for one who is not a member.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="ability">A <see cref="FightAbility"/> as a byte; it may be a number nobody knows.</param>
    /// <param name="number">The player's own number of the press, for the answer.</param>
    /// <param name="turn">The turn it came in.</param>
    public void Press(int playerId, byte ability, byte number, uint turn)
    {
        if (fighters.ContainsKey(playerId))
        {
            pressed.TryAdd(playerId, new FightPress(playerId, (FightAbility)ability));
        }
    }

    /// <summary>
    /// One turn of the fight: all that was pressed since the last, judged at once. It is run after the turn's messages and before
    /// anybody is handed over, copied to a neighbour or shown the turn (<see cref="Tick"/>). First whoever is farther than
    /// <see cref="AimedShot.RangeCm"/> away, gone, down or in town is no longer marked by anybody.
    /// </summary>
    /// <param name="turn">The turn.</param>
    /// <returns>What happened, until the next run; nothing without <see cref="Fight"/>.</returns>
    public IReadOnlyList<FightEvent> RunFight(uint turn)
    {
        if (Fight is null)
        {
            return [];
        }

        stands.Clear();
        foreach (var (playerId, member) in members)
        {
            var he = fighters[playerId];
            he.Movement = HowMoves(member);
            stands[playerId] = (member.State, he.SuitTenths + he.BodyTenths);
        }

        foreach (var (playerId, he) in fighters)
        {
            if (he.Marked is { } marked && !StaysMarked(playerId, marked))
            {
                Unmark(playerId);
            }
        }

        presses.Clear();
        presses.AddRange(pressed.Values);
        pressed.Clear();
        fightEvents.Clear();
        (fightTurn ??= new(Fight.Figures, Fight.Seed)).Run(turn, fighters, CollectionsMarshal.AsSpan(presses), fightGround ??= new(this), fightEvents);
        foreach (var told in fightEvents)
        {
            // Fired at somebody, whether it got there or not.
            if (told is { Kind: FightEventKind.Went, At: not null })
            {
                members[told.Who].ShotTurn = turn;
                ShotIsLoud(told.Who, members[told.Who].State, turn);
            }
        }

        foreach (var (playerId, member) in members)
        {
            ShowHarm(playerId, member, turn);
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

    // One who comes here, by what is known of how hurt he is: a percent of the suit, and a word for the body, which is never whole for
    // one who is hurt.
    private void BeginsToFight(int playerId, Member member)
    {
        if (Fight is null)
        {
            return;
        }

        var figures = Fight.Figures;
        var body = member.Condition.Body switch
        {
            BodyState.Downed => 0,
            BodyState.Damaged => figures.BodyTenths - 1,
            _ => figures.BodyTenths,
        };
        fighters[playerId] = Fighter.From(playerId, new((int)((long)figures.SuitTenths * member.Condition.Suit / 100), body, 0, Turn, 0, 0, 0, 0, [], 0, 0), figures, Turn);
        Mirror(playerId, member);
    }

    // One who is no longer a member. Those who have marked him let go in the next run.
    private void EndsFighting(int playerId)
    {
        fighters.Remove(playerId);
        pressed.Remove(playerId);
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

    // The shots of a turn hit in the order they are told in.
    private FightEvent ShotThatFelled(int playerId, int left)
    {
        foreach (var told in fightEvents)
        {
            left -= told.At == playerId ? told.HarmTenths : 0;
            if (left <= 0)
            {
                return told;
            }
        }

        return default;
    }

    // He is down since this turn. His mark went with the fall. Whose shot it was he is told only if he was aware of them.
    private void Falls(int playerId, Member member, uint turn, FightEvent shot)
    {
        if (Trial is not null)
        {
            var by = member.SawUp.Contains(shot.Who) && members.TryGetValue(shot.Who, out var shooter) ? shooter.Place : (byte)0;
            FallsInTrial(playerId, member, turn, shot.Ability == FightAbility.ControlledBurst ? TrialHit.ControlledBurst : TrialHit.Unknown, by);
        }
    }

    // What stands between two members in the turn that is run. All or nothing, until cover has degrees.
    private sealed class FightGround(Cell cell) : IFightGround
    {
        public FightSight Sight(int from, int at) => IsBehind(from, at) ? FightSight.Still : FightSight.Clear;

        public int GetsThere(int from, int at) => IsBehind(from, at) ? 0 : 1000;

        private bool IsBehind(int from, int at)
        {
            var target = cell.stands[at].At;
            return cell.Behind(cell.stands[from].At, target.XCm, target.ZCm);
        }
    }
}
