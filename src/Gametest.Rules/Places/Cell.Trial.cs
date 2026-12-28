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

    // The last such turn that all here were made whole for; null before the first.
    private uint? lastWholeAt;

    // Whose window has been heard from its start since that was last asked, so that nothing is waited for any more.
    private readonly List<int> heardFromStart = [];

    /// <summary>
    /// The trial, when the world is one: whoever falls stands up at its own start and then all are whole. The cell server sets it
    /// from the preset's <c>"trial"</c>; null by default, and then the downed stay down or wait for the distress signal.
    /// </summary>
    public TrialWorld? Trial { get; init; }

    /// <summary>Whether somebody has fallen in a trial and not all are whole yet.</summary>
    public bool IsTrialOn => wholeAt is not null;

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

        // The clock was set back: what is over by it is not known any more.
        lastWholeAt = lastWholeAt > Turn ? null : lastWholeAt;
        foreach (var (playerId, member) in members)
        {
            member.HitAt = member.HitAt > Turn ? null : member.HitAt;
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

        // With nothing left to wait for nobody has a fall to bring to another server, and nobody lies here any more.
        if (wholeAt is null)
        {
            foreach (var member in members.Values)
            {
                member.DownedAt = null;
            }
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

    // A fall in a turn. The same again changes nothing, for a member brings its own along in every turn; nor does one that all have
    // been made whole after, which somebody brings along who comes here only then.
    private void TakeFall(int playerId, uint at)
    {
        if (Trial is null || IsOver(at) || (trialFalls.TryGetValue(playerId, out var known) && known.At == at))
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
        member.StandUp(StartOf(trial, member.Place));
        foreach (var marker in locks.Where(l => l.Value.Target == playerId).Select(l => l.Key).ToList())
        {
            locks.Remove(marker);
        }

        lying[playerId] = Turn;
        Decide(playerId, member);
    }

    private bool IsOver(uint fall) => Trial is not null && Trial.Rules.WholeAt(fall) <= lastWholeAt;

    // The turn that one who is taken up fell in, 0 for none: as its save has it, unless it was seen from here to fall anew since.
    private uint FallOf(int playerId, uint saved) =>
        Trial is not null && trialFalls.TryGetValue(playerId, out var seen) && !IsOver(seen.At) && (saved == 0 || Trial.Rules.IsUp(saved, seen.At))
            ? seen.At
            : saved;

    // How one is that is taken up from its save: as it was saved, but whole when all were made whole since.
    private Condition ConditionOf(SavedPlayer save)
    {
        var saved = new Condition(save.Player.Suit, (BodyState)save.Player.Body);
        return save.Turn < lastWholeAt && saved.Body != BodyState.Downed ? Condition.Fresh : saved;
    }

    // Who comes here from another server exactly where it stands up may just have done so, and its window not have been heard from there.
    // No hand-over says so. So it is waited for, whether anything is left of its fall or not: who has been heard is there, and let in.
    private bool StandsAtItsStart(State at, byte place, BodyState body) => Trial is not null && ground is not null && body != BodyState.Downed && at == StartOf(Trial, place);

    // The same for one that is taken up. But a save can be old, and its player have been heard and gone since. A window counts its turns
    // on while it lies there, so one that was last heard before its fall is that many turns behind now. The limit is half way through the
    // time it lies there. A save from before it was heard, whose player went after it, is taken for the first: it is called back once.
    private Wait? WaitFor(State at, byte place, BodyState body, uint downedAt, uint? lastTurn, uint turnNow)
    {
        if (Trial is null || downedAt == 0 || !StandsAtItsStart(at, place, body))
        {
            return null;
        }

        var sinceHalfway = ((long)Turn - downedAt - (Trial.Rules.UpAfterTurns / 2)) * Protocol.Protocol.ClientTurnsPerSecond / ServerTurnsPerSecond;
        return lastTurn is { } last && (long)turnNow - last < sinceHalfway ? null : new Wait { StoodUp = true };
    }

    private static State StartOf(TrialWorld trial, byte place) => trial.Start(Math.Max(0, place - 1));

    // What is made of a state while one who has stood up is waited for: Updated when its client knows where its body stands. Until it
    // is told it goes on sending where it lay. No credit of turns tells that from a walk, for where it lay may be a few steps from its
    // start: the credit grows again faster than the word comes there. And where it lay within a first step from the start, that place
    // itself is not taken for one: it would be there and told to be at the start, and the two would change places without end.
    // A server that took it over meanwhile does not know where it lay. The first state it hears tells it, if it was not yet told where it
    // stands; near the start that may be a step as well, so it waits for the next (Ignored), which is from the same place or not.
    private static UpdateResult Heard(State start, Wait wait, State said)
    {
        var isNear = DistanceCm(start, said) <= FirstStepCm;
        if (DistanceCm(start, said) <= SamePlaceCm)
        {
            return UpdateResult.Updated;
        }

        if (wait.LayAt is not { } layAt)
        {
            wait.LayAt = said;
            return isNear ? UpdateResult.Ignored : UpdateResult.Refused;
        }

        return isNear && (DistanceCm(layAt, said) > SamePlaceCm || DistanceCm(start, layAt) <= SamePlaceCm) ? UpdateResult.Updated : UpdateResult.Refused;
    }

    private void AllAreWhole()
    {
        // Not whoever was hurt after that: the word of the fall may come here late, with its player.
        (lastWholeAt, wholeAt) = (wholeAt, null);
        foreach (var member in members.Values.Where(m => !(m.HitAt >= lastWholeAt)))
        {
            member.MakeWhole();
        }

        foreach (var over in trialFalls.Where(f => !f.Value.Lies || members.ContainsKey(f.Key)).Select(f => f.Key).ToList())
        {
            trialFalls.Remove(over);
        }
    }

    /// <summary>
    /// Whoever has stood up, is waited for at its start and has not been told so here, each once, with what it is told in this order:
    /// that it is up, and the put-back to where it stands. Not only who has stood up in this turn: also one that was
    /// handed over, or taken up from a save, before its window was heard from there. It is asked straight after the tick; until then
    /// a refused state of such a one gives no put-back, which would come before the word that it is up. The put-back has the newest
    /// turn that its window is known to have come to, for a window takes none older than its last. One that was handed over with nothing
    /// left of a fall is not among them: most likely it never fell, and else it was told where it was before (<see cref="TrialToTell"/>).
    /// </summary>
    /// <returns>Each player's two messages.</returns>
    public IReadOnlyList<(int PlayerId, TrialNow Now, PutBack Place)> RisenToTell()
    {
        List<(int PlayerId, TrialNow Now, PutBack Place)> told = [];
        foreach (var (playerId, member) in members)
        {
            if (member.Wait is { StoodUp: true, IsTold: false } wait)
            {
                wait.IsTold = true;
                var now = Tells(member);
                told.Add((playerId, now, new PutBack(Math.Max(member.LastTurn ?? 0, member.HeardTurn ?? 0), member.State)));
            }
        }

        return told;
    }

    /// <summary>
    /// How it stands with a fall, to each member itself, when it came here, when anything but the turns changed, and when another fall
    /// put off what it waits for: the turns are told once and counted down by whoever is told. One that
    /// <see cref="RisenToTell"/> has told is not told again, so that is asked first. None in a world that is no trial.
    /// </summary>
    /// <returns>Each such member's message.</returns>
    public IReadOnlyList<(int PlayerId, TrialNow Message)> TrialToTell()
    {
        List<(int PlayerId, TrialNow Message)> told = [];
        if (Trial is null)
        {
            return told;
        }

        foreach (var (playerId, member) in members)
        {
            var (now, over) = (TrialOf(member), OverAt(member));
            if (member.TrialTold is not { } last || last.Now with { TurnsLeft = now.TurnsLeft } != now || last.OverAt != over)
            {
                told.Add((playerId, Tells(member)));

                // Waited for though nothing is left of a fall: from now on a refused state of it gives a put-back.
                if (member.Wait is { } wait)
                {
                    wait.IsTold = true;
                }
            }
        }

        return told;
    }

    /// <summary>
    /// Who has been heard from its start since the last call, after it stood up there. Each is to be saved in this turn: a save from
    /// before does not say so, and a server that began with it would call back one who has walked off.
    /// </summary>
    /// <returns>The players, each once.</returns>
    public IReadOnlyList<int> HeardFromTheirStart()
    {
        int[] heard = [.. heardFromStart.Distinct().Where(members.ContainsKey)];
        heardFromStart.Clear();
        return heard;
    }

    private TrialNow Tells(Member member)
    {
        var now = TrialOf(member);
        member.TrialTold = (now, OverAt(member));
        return now;
    }

    // The turn in which what TrialOf says of it is over; null when nothing goes on.
    private uint? OverAt(Member member) => member.Condition.Body == BodyState.Downed ? Trial!.Rules.UpAt(member.DownedAt ?? Turn) : wholeAt;

    private TrialNow TrialOf(Member member) =>
        member.Condition.Body == BodyState.Downed
            ? new TrialNow((byte)TrialState.Down, TrialRules.TurnsLeft(Trial!.Rules.UpAt(member.DownedAt ?? Turn), Turn), (byte)member.FellBy.What, member.FellBy.By)
            : wholeAt is { } at
                ? new TrialNow((byte)TrialState.Waits, TrialRules.TurnsLeft(at, Turn))
                : new TrialNow((byte)TrialState.Whole, 0);

    // It fell now, by a shot, whatever fall it has stood up from since all were last whole. Who shot is told it only if it was aware of
    // them: if they were among those that it was sent in the last turn. Nor is it waited for at its start, if it was: it lies there.
    private void FallsInTrial(int playerId, Member member, int shooterId)
    {
        var by = member.SawUp.Contains(shooterId) ? Seen().FirstOrDefault(o => o.PlayerId == shooterId)?.Place ?? 0 : (byte)0;
        (member.DownedAt, member.FellBy, member.Wait) = (Turn, (TrialHit.AimedShot, by), null);
        TakeFall(playerId, Turn);
    }

    /// <summary>One has stood up at its start, and its client has not yet sent a state from there.</summary>
    private sealed class Wait
    {
        /// <summary>Where it lay before, as its client had it; null while that is not known.</summary>
        public State? LayAt { get; set; }

        /// <summary>
        /// Whether it is known to have stood up there: here, or before it came here with a fall that not all were whole after. Without it, it
        /// was handed over exactly at its start and may never have fallen.
        /// </summary>
        public bool StoodUp { get; init; }

        /// <summary>Whether its client has been told how it stands, and where when it is known to have stood up, by this cell.</summary>
        public bool IsTold { get; set; }
    }

    private sealed partial class Member
    {
        /// <summary>The wait for its client to be at its start, since it stood up there; null when there is none.</summary>
        public Wait? Wait { get; set; }

        /// <summary>
        /// The newest client turn that has come from its window, whatever was made of that state, also while it lay there; null when
        /// there is none since it came here, or since it has that window.
        /// </summary>
        public uint? HeardTurn { get; set; }

        /// <summary>What it was last told of the trial, and the turn in which that is over; null before the first here.</summary>
        public (TrialNow Now, uint? OverAt)? TrialTold { get; set; }

        /// <summary>What it last fell by here, and the place number of who shot it, 0 when it was not aware of them.</summary>
        public (TrialHit What, byte By) FellBy { get; set; }

        /// <summary>The turn it was last hurt in here; null before that.</summary>
        public uint? HitAt { get; set; }

        /// <summary>
        /// Where its client last said that it is while it lay there, which moves nothing; null before it said so. One who ran as it
        /// fell ran on until it was told, and lies up to some metres from where the server has it.
        /// </summary>
        public State? SaysItLiesAt { get; set; }

        /// <summary>It stands whole in another place, with all it has, having gone nowhere: the client's turns go on.</summary>
        /// <param name="at">The place, and which way it looks.</param>
        public void StandUp(State at)
        {
            Wait = new Wait { LayAt = SaysItLiesAt ?? State, StoodUp = true };
            SaysItLiesAt = null;
            State = at;
            Previous = null;
            MakeWhole();
            ForgetAll();
            ShutBeside();
        }

        /// <summary>Everything that a fight takes of it is as it was before: the suit, the body, and the harm it is shown.</summary>
        public void MakeWhole()
        {
            Condition = Condition.Fresh;
            HitDamage = 0;
        }
    }
}
