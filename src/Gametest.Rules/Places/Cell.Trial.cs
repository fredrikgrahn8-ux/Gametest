using Gametest.Logic;
using Gametest.Logic.Places;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>What a cell goes by where one practises: when, and where, those who fall stand up.</summary>
/// <param name="Rules">When one who fell stands up, and when all are whole.</param>
/// <param name="Start">Where a place starts, by its number counted from 0, and which way one looks there.</param>
public sealed record TrialWorld(TrialRules Rules, Func<int, State> Start);

// What follows a fall where one practises (the preset's "trial"). Who falls lies where it fell, stands up whole at its own start
// with all it has, and some time after the last fall all are whole. Nothing is booked, and nobody is told apart: the one who shot
// is made whole as the one who fell is.
//
// The clock is one turn, DownedAt, which the distress signal has too: it goes with the player to another cell server and into its
// save. Here it stays after its player has stood up, until all are whole, for a server that takes over reckons from it. Of those who
// lie on other servers the cell knows only the first turn that it sees them lie there.
public sealed partial class Cell
{
    // How far from its start the first state may be of one who has stood up there: what two client turns take at a run, so that one
    // that is lost on the way does no harm.
    private const int FirstStepCm = StepCheck.LimitCmPerSecond * 2 / Protocol.Protocol.ClientTurnsPerSecond;

    // So near each other two places are one.
    private const int SamePlaceCm = 10;

    // The falls since all were last whole, by player: the turn, and whether the player still lies there. One who has left counts on.
    // One that is not here and lies there still when all are whole is kept, so that the same fall is not taken for a new one.
    private readonly Dictionary<int, (uint At, bool Lies)> trialFalls = [];

    // The turn from which all are whole again, by the latest of those falls; null when that is over or nobody fell.
    private uint? wholeAt;

    /// <summary>
    /// The trial, when the world is one: whoever falls stands up at its own start and then all are whole. The cell server sets it
    /// from the preset's <c>"trial"</c>; null by default, and then the downed stay down or wait for the distress signal.
    /// </summary>
    public TrialWorld? Trial { get; init; }

    // Whether one who is down gets up again in this world: by the distress signal in the outpost, or in a trial at its start. Until
    // then it lies there, left alone.
    private bool GetsUpHere => HasDistress || Trial is not null;

    // The falls of a turn, in a trial: who has lain its time stands up, and when the last fall is long enough ago all are whole. Before
    // anybody is shown to anybody in this turn, and before the sights of those who stood up are forgotten (ForgetTheWoken).
    private void KeepTrial()
    {
        if (Trial is null)
        {
            return;
        }

        foreach (var (playerId, member) in members)
        {
            if (member.DownedAt > Turn || (member.DownedAt is null && member.Condition.Body == BodyState.Downed))
            {
                member.DownedAt = Turn;
            }

            if (member.DownedAt is { } at)
            {
                TakeFall(playerId, at);
            }
        }

        LookWhoLies();
        foreach (var (playerId, member) in members)
        {
            if (member.Condition.Body == BodyState.Downed && Trial.Rules.IsUp(member.DownedAt!.Value, Turn))
            {
                StandUp(playerId, member, Trial);
            }
        }

        if (Turn >= wholeAt)
        {
            AllAreWhole();
        }
    }

    // Who lies there as seen from here, a member or not. One who was up when last looked for, or not to be seen, has fallen now.
    private void LookWhoLies()
    {
        var lie = Seen().Where(IsOutOfAim).Select(o => o.PlayerId).ToHashSet();
        foreach (var (playerId, fall) in trialFalls.ToList())
        {
            trialFalls[playerId] = fall with { Lies = fall.Lies && lie.Contains(playerId) };
        }

        foreach (var playerId in lie.Where(id => !members.ContainsKey(id) && !(trialFalls.TryGetValue(id, out var fall) && fall.Lies)))
        {
            TakeFall(playerId, Turn);
        }
    }

    // A fall in a turn. The same again changes nothing, for a member brings its own along in every turn.
    private void TakeFall(int playerId, uint at)
    {
        if (Trial is null || (trialFalls.TryGetValue(playerId, out var known) && known.At == at))
        {
            return;
        }

        trialFalls[playerId] = (at, true);
        wholeAt = Trial.Rules.WholeAt(trialFalls.Values.Max(f => f.At));
    }

    // Up again at its own start, and judged from there. Nobody's lock and nobody's sight goes along, also when no turn came while it
    // lay there. The turn it fell in stays, until all are whole.
    private void StandUp(int playerId, Member member, TrialWorld trial)
    {
        member.StandUp(trial.Start(Math.Max(0, member.Place - 1)));
        foreach (var marker in locks.Where(l => l.Value.Target == playerId).Select(l => l.Key).ToList())
        {
            locks.Remove(marker);
        }

        lying[playerId] = Turn;
        Decide(playerId, member);
    }

    // Whether a state is of a client that knows where its body stands since it stood up. Until it is told it goes on sending where it
    // lay. No credit of turns tells that from a walk, for where it lay may be a few steps from its start: the credit grows again
    // faster than the word comes there. And where it lay within a first step from the start, that place itself is not taken for one:
    // it would be there and told to be at the start, and the two would change places without end.
    private static bool IsAtItsStart(Member member, PlayerState message)
    {
        return IsWithin(member.State, FirstStepCm)
            && (IsWithin(member.State, SamePlaceCm) || !IsWithin(member.LayAt, SamePlaceCm) || DistanceCm(member.State, member.LayAt) <= SamePlaceCm);

        bool IsWithin(State place, int cm) => DistanceCm(place, message.State) <= cm;
    }

    private void AllAreWhole()
    {
        wholeAt = null;
        foreach (var member in members.Values)
        {
            member.MakeWhole();
            member.DownedAt = null;
        }

        foreach (var over in trialFalls.Where(f => !f.Value.Lies || members.ContainsKey(f.Key)).Select(f => f.Key).ToList())
        {
            trialFalls.Remove(over);
        }
    }

    private sealed partial class Member
    {
        /// <summary>Whether it has stood up at its start, and its client has not yet sent a state from there.</summary>
        public bool IsAwaited { get; set; }

        /// <summary>
        /// Where its client last said that it is while it lay there, which moves nothing; null before it said so. One who ran as it
        /// fell ran on until it was told, and lies up to some metres from where the server has it.
        /// </summary>
        public State? SaysItLiesAt { get; set; }

        /// <summary>Where it lay before it stood up, as its client had it; where the server had it, when nothing was heard meanwhile.</summary>
        public State LayAt { get; private set; } = state;

        /// <summary>It stands whole in another place, with all it has, having gone nowhere: the client's turns go on.</summary>
        /// <param name="at">The place, and which way it looks.</param>
        public void StandUp(State at)
        {
            LayAt = SaysItLiesAt ?? State;
            SaysItLiesAt = null;
            State = at;
            Previous = null;
            IsAwaited = true;
            MakeWhole();
            ForgetAll();
        }

        /// <summary>Everything that a fight takes of it is as it was before: the suit, the body, and the harm it is shown.</summary>
        public void MakeWhole()
        {
            Condition = Condition.Fresh;
            HitDamage = 0;
        }
    }
}
