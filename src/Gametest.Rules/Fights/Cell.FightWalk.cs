using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// Whoever a shot has slowed (Fighter.OnlyWalksUntil) is held to a walk: no step of his is taken that is faster than the calm walk with
// what he carries, and the margin of every step.
//
// A client that is late to know of it is put back, and then once. What it sent before that came to it is on its way still. Such a state
// says nothing new; and if one of them is taken all the same, as when he had turned round, he is still heard once from where he was put.
//
// All of it goes along to another server, and the bridge of one who is on his way is held to it too: he is put back once for one fault,
// whichever of the two it is that has him just then.
public sealed partial class Cell
{
    /// <summary>
    /// For so many turns after the shot that slowed one, half a second, his steps are still taken at any pace: he took them before he
    /// could know of it.
    /// </summary>
    public const uint WalksFromTurns = 5;

    // For so many turns, three seconds, one who was put back for a step that was no walk is not put back for another. A put-back is sent
    // reliably, so a second one would only take him back once more.
    private const uint WalkPutBackEveryTurns = 30;

    // What comes now is of the turn that is run next.
    private bool IsHeldToAWalk(int playerId, Member member) =>
        fighters.TryGetValue(playerId, out var he)
        && member.Slowed.Until == he.OnlyWalksUntil
        && IsHeldToAWalk(member.Slowed);

    private bool IsHeldToAWalk((uint Until, uint In) slowed) => Turn + 1 < slowed.Until && Turn + 1 > slowed.In + WalksFromTurns;

    // Where he was put back to if it was lately, also when he may go as he likes again meanwhile. Another server may have been a turn ahead.
    private WalkPutBack? Lately(WalkPutBack? putBack) => putBack is { } put && Turn < put.In + WalkPutBackEveryTurns ? put : null;

    // Whether he can have walked from where he was put back to in a turn to where he is now.
    private bool IsAWalkAwayFrom(State to, uint putIn, State at, int carriedG) =>
        DistanceCm(to, at) <= Math.Max(Turn + 1L - putIn, 0) * StepCheck.LimitFor(CarriedLoad.SpeedCmPerSecond(FootSpeeds.StrollCmPerSecond, carriedG)) / ServerTurnsPerSecond;

    // After a run of the fight: whether he was slowed in it, or it was taken from him, as when he fell. One who was slowed on another
    // server came here with the turn of it.
    private static void SeeIfSlowed(Member member, uint until, uint turn)
    {
        if (member.Slowed.Until != until)
        {
            (member.Slowed, member.PutBackToWalk) = ((until, turn), null);
        }
    }

    // The verdict on a state as a step at the pace he is held to: from where he is, or, when it is none from there, from where he was put
    // back to, if that is heard of for the first time. One who is waited for at his start (Wait) has no turn to count from.
    //
    // A window counts no turns while it glides back, so the first it sends from there is one turn later than the last it had sent before.
    // A step is therefore judged over the turns since the last that came, taken or not: over those since the last that was taken, what was
    // on its way would come to be a walk by and by.
    private StepVerdict? JudgeAtItsPace(State at, uint? lastTurn, bool waits, bool isRefused, PlayerState message, TurnCredit credit, int carriedG, bool onlyWalks, ref WalkPutBack? putBack, out uint credited)
    {
        var pace = onlyWalks ? Pace.Stroll : Pace.Run;
        credited = 0;
        var verdict = isRefused ? StepVerdict.TooFast : Judge(at, waits ? null : putBack?.HeardTurn ?? lastTurn, message, credit, carriedG, out credited, pace: pace);
        if (verdict == StepVerdict.TooFast && putBack is { To: { } to } put && IsAWalkAwayFrom(to, put.In, at, carriedG))
        {
            verdict = Judge(to, put.HeardTurn, message, credit, carriedG, out credited, pace: pace);
            putBack = verdict is null ? put with { To = null } : put;
        }

        return verdict;
    }

    // Whether he is put back for it now, and where he was put back to lately from then on.
    private (StepRefusal Refusal, WalkPutBack? PutBack) RefuseAsNoWalk(RefusalLog refusals, int playerId, State at, uint? lastTurn, WalkPutBack? lately, uint clientTurn)
    {
        var refusal = refusals.Refuse(StepVerdict.TooFast, Turn, playerId, lately is null ? new(lastTurn ?? 0, at) : null);
        return (refusal, lately is { } put ? put with { HeardTurn = clientTurn } : refusal.PutBack is null ? null : new(at, Turn, clientTurn));
    }

    private ushort OnlyWalksTurnsOf(int playerId) =>
        fighters.TryGetValue(playerId, out var he) && he.OnlyWalks(Turn) ? (ushort)Math.Min(he.OnlyWalksUntil - Turn, ushort.MaxValue) : (ushort)0;

    private sealed partial class Member
    {
        /// <summary>Until when it only walks, as its fighter had it after the last run of the fight, and the turn of the run in which that was new.</summary>
        public (uint Until, uint In) Slowed { get; set; }

        /// <summary>The last time it was put back for a step that was no walk; null before the first.</summary>
        public WalkPutBack? PutBackToWalk { get; set; }
    }
}
