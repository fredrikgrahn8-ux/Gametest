namespace Gametest.Logic.Work;

/// <summary>A change of the hand that works a step of the silo.</summary>
/// <param name="From">The old hand's player id, 0 for none.</param>
/// <param name="To">The new hand's player id.</param>
/// <param name="Step">The step the new hand goes on with, counted from 1.</param>
/// <param name="TurnsDoneOver">The turns of the step that are done over; 0 at a checkpoint.</param>
public readonly record struct HandChange(int From, int To, int Step, int TurnsDoneOver);

/// <summary>One step of the silo's job: its own progress, disturbance watch, hand and keeper.</summary>
public sealed class SiloStep
{
    internal SiloStep(int index, JobStep step)
    {
        Index = index;
        Step = step;
        Progress = new JobProgress([step]);
    }

    /// <summary>The step's index, counted from 0.</summary>
    public int Index { get; }

    /// <summary>The step.</summary>
    public JobStep Step { get; }

    /// <summary>How far the step has come: a job of this one step, begun in the safe way.</summary>
    public JobProgress Progress { get; }

    /// <summary>What has been seen of the step's disturbance.</summary>
    public DisturbanceWatch Watch { get; } = new();

    /// <summary>The player id of the step's hand: the one who works it, or last worked it; 0 until the first.</summary>
    public int Hand { get; internal set; }

    /// <summary>The player id that keeps the step this turn (<see cref="SiloJob.Assign"/>); 0 for none.</summary>
    public int Keeper { get; internal set; }

    /// <summary>Whether the step is finished.</summary>
    public bool Done => Progress.Done;
}

/// <summary>
/// The silo's job, step by step: each step its own progress, way, disturbance watch, hand and this turn's keeper, and
/// the order the steps may be worked in. Another hand that takes a step in the middle does the step over; at a
/// checkpoint nothing is lost. These are the AI's first figures of 20 December 2026, not the owner's.
/// <list type="table">
/// <listheader><term>Figure</term><description>value; where</description></listheader>
/// <item><term>The order</term><description>1 break the casing first; 2 bypass the lock and 3 release the vessel after the casing, side by side; 4 lift aboard after both; <c>Silo.Before</c></description></item>
/// <item><term>Hands on a step</term><description>one (35.1); the lift two (35.2); <c>JobStep.Hands</c>, <c>SiloJob.Assign</c></description></item>
/// <item><term>The step a member takes</term><description>the step it keeps (it is that step's hand, or, for a step with no hand yet, the hand of its highest-numbered before-step, and holds F); else the lowest-numbered available step with room; else it waits (<c>OtherHand</c>); <c>SiloJob.Assign</c></description></item>
/// <item><term>A half step on a change of hands</term><description>done over, per step, as batch 33; the lift only when both its hands change (35.2); <c>SiloJob.TakeHand</c>, <c>TakeHands</c></description></item>
/// <item><term>Disturbances, alarm, fast's ore, a safe run</term><description>per step: each step its own watch; anyone in reach answers any counting step; the alarm sounds in that step's worker; fast's ore once per finished step; a run works only its hand's step; <c>Cell.Work</c>, <c>Cell.TryUseAbility</c></description></item>
/// <item><term>Time, fully quiet</term><description>one hand 220 + 165 + 165 + 110 = 660 s (11 min); two hands 220 + 165 + 110 = 495 s (8 min 15 s); <c>Silo.Steps</c> (unchanged)</description></item>
/// <item><term>Time, safe / fast</term><description>one 360 s / 120 s; two 270 s / 90 s; the same</description></item>
/// <item><term>The lone player at the lift (35.2)</term><description>cannot lift: the lift waits for a second hand ("a second hand is needed to lift aboard"); <c>Cell.Work</c></description></item>
/// <item><term>The preset</term><description><c>silo-two</c> as it is: two places 2 m either side of the silo, the torch by the first, the breaching tool by the second; <c>cluster/presets/silo-two.json</c></description></item>
/// </list>
/// </summary>
public sealed class SiloJob
{
    private readonly IReadOnlyList<IReadOnlyList<int>> before;

    /// <summary>Starts the silo's job with no step done and no hand.</summary>
    /// <param name="steps">The steps in order; not empty.</param>
    /// <param name="before">
    /// For each step, the indexes of the steps that must be done before it, each lower than its own; null for each step
    /// after the one before.
    /// </param>
    /// <exception cref="ArgumentException">
    /// The steps are null or empty, or <paramref name="before"/> has another length or names a step not lower than its
    /// own.
    /// </exception>
    public SiloJob(IReadOnlyList<JobStep> steps, IReadOnlyList<IReadOnlyList<int>>? before = null)
    {
        if (steps is null || steps.Count == 0)
        {
            throw new ArgumentException("a job needs at least one step", nameof(steps));
        }

        if (before is null)
        {
            before = [.. Enumerable.Range(0, steps.Count).Select(i => i == 0 ? [] : (IReadOnlyList<int>)[i - 1])];
        }
        else if (before.Count != steps.Count)
        {
            throw new ArgumentException("the order needs one list per step", nameof(before));
        }
        else
        {
            for (var i = 0; i < before.Count; i++)
            {
                if (before[i] is null || before[i].Any(b => b < 0 || b >= i))
                {
                    throw new ArgumentException("a step can only wait for a lower step", nameof(before));
                }
            }
        }

        this.before = before;
        Steps = [.. steps.Select((s, i) => new SiloStep(i, s))];
    }

    /// <summary>The steps, in order.</summary>
    public IReadOnlyList<SiloStep> Steps { get; }

    /// <summary>How many steps are finished.</summary>
    public int StepsDone => Steps.Count(s => s.Done);

    /// <summary>Whether every step is finished.</summary>
    public bool Done => Steps.All(s => s.Done);

    /// <summary>The steps finished: bit <c>i</c> set when the step of index <c>i</c> is.</summary>
    public byte DoneSteps => (byte)Steps.Where(s => s.Done).Sum(s => 1 << s.Index);

    /// <summary>The player id of the hand last given a step; 0 until the first.</summary>
    public int Hand { get; private set; }

    /// <summary>Whether a step may be worked: it is not done and every step before it is.</summary>
    /// <param name="step">The step's index.</param>
    /// <returns>True when available.</returns>
    public bool Available(int step) => !Steps[step].Done && before[step].All(b => Steps[b].Done);

    /// <summary>
    /// Gives a step to a player. When the step has turns worked by another hand, it is done over: its turns go back to 0
    /// and its watch starts fresh. At a checkpoint nothing is lost. The change is from the step's hand, or, for a step
    /// with no hand yet, from the hand of its highest-numbered before-step (0 for a step with none).
    /// </summary>
    /// <param name="step">The step's index.</param>
    /// <param name="playerId">The player's id, at least 1.</param>
    /// <returns>The change, or null when the player already is the step's hand, the step is done, or the change would be from the player to itself.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="playerId"/> is below 1.</exception>
    public HandChange? TakeHand(int step, int playerId)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(playerId, 1);
        var s = Steps[step];
        if (playerId == s.Hand || s.Done)
        {
            return null;
        }

        var from = HandOf(step);
        var turns = s.Progress.TurnsIntoStep;
        if (turns > 0)
        {
            s.Progress.StartStepOver();
            s.Watch.NextStep();
        }

        s.Hand = playerId;
        Hand = playerId;
        return from == playerId ? null : new HandChange(from, playerId, step + 1, turns);
    }

    /// <summary>Whether a step has turns worked by a hand other than the player's.</summary>
    /// <param name="step">The step's index.</param>
    /// <param name="playerId">The player's id.</param>
    /// <returns>True when working it would start it over.</returns>
    public bool InOtherHands(int step, int playerId)
    {
        var s = Steps[step];
        return !s.Done && s.Progress.TurnsIntoStep > 0 && s.Hand != playerId;
    }

    /// <summary>
    /// Gives each member at most one step for this turn. Every keeper is cleared; then <paramref name="first"/> and each
    /// of <paramref name="holding"/> in ascending id keeps the lowest available step it is hand of that has room (a
    /// step with no hand yet counts as its highest-numbered before-step's hand's, as in <see cref="TakeHand"/>, so the
    /// hand that finished a step goes on with the next); then
    /// <paramref name="first"/> and each of <paramref name="could"/> in ascending id without a step takes the lowest
    /// available step with room. A step has room while it has no keeper.
    /// </summary>
    /// <param name="holding">The members that hold F on the silo.</param>
    /// <param name="could">The members that could work.</param>
    /// <param name="first">The hand of a safe run, 0 for none; it always comes first.</param>
    /// <returns>Each keeper and its step, by ascending step.</returns>
    public IReadOnlyList<(int PlayerId, int Step)> Assign(IReadOnlyCollection<int> holding, IReadOnlyCollection<int> could, int first = 0)
    {
        ArgumentNullException.ThrowIfNull(holding);
        ArgumentNullException.ThrowIfNull(could);
        var keepers = new int[Steps.Count];
        HashSet<int> placed = [];
        foreach (var id in Order(holding, first))
        {
            if (KeepOwn(id, keepers) >= 0)
            {
                placed.Add(id);
            }
        }

        foreach (var id in Order(could, first))
        {
            if (!placed.Contains(id) && TakeFree(id, keepers) >= 0)
            {
                placed.Add(id);
            }
        }

        foreach (var s in Steps)
        {
            s.Keeper = keepers[s.Index];
        }

        return [.. Steps.Where(s => s.Keeper != 0).Select(s => (s.Keeper, s.Index))];
    }

    /// <summary>
    /// The step <see cref="Assign"/> would give a player if it held F and could work, with <paramref name="holding"/>
    /// deciding the others' keeps. Changes nothing.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="holding">The members that hold F on the silo.</param>
    /// <returns>The step's index; −1 when none has room; <see cref="Steps"/>' count when the job is done.</returns>
    public int StepFor(int playerId, IReadOnlyCollection<int> holding)
    {
        ArgumentNullException.ThrowIfNull(holding);
        if (Done)
        {
            return Steps.Count;
        }

        var keepers = new int[Steps.Count];
        foreach (var id in holding.Append(playerId).Distinct().Order())
        {
            var kept = KeepOwn(id, keepers);
            if (id == playerId && kept >= 0)
            {
                return kept;
            }
        }

        return TakeFree(playerId, keepers);
    }

    /// <summary>
    /// The step a player is shown: after <see cref="Assign"/>, the step it keeps; else the step with room it would take
    /// (one it is hand of first); else the lowest available step.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <returns>The step's index; <see cref="Steps"/>' count when the job is done.</returns>
    public int ShownStep(int playerId)
    {
        if (Done)
        {
            return Steps.Count;
        }

        var keepers = Steps.Select(s => s.Keeper).ToArray();
        if (Array.IndexOf(keepers, playerId) is var kept and >= 0)
        {
            return kept;
        }

        var free = KeepOwn(playerId, keepers);
        free = free >= 0 ? free : TakeFree(playerId, keepers);
        return free >= 0 ? free : Steps.First(s => Available(s.Index)).Index;
    }

    // The members in the order they are placed: first, then the others in ascending id.
    private static IEnumerable<int> Order(IEnumerable<int> ids, int first) =>
        first != 0 ? ids.Where(id => id != first).Distinct().Order().Prepend(first) : ids.Distinct().Order();

    // The hand a step belongs to: its own, else, before its first, the hand of its highest-numbered before-step (0 for
    // a step with none), so the hand that finished a step goes on with the next.
    private int HandOf(int step) =>
        Steps[step].Hand != 0 ? Steps[step].Hand : before[step].Count == 0 ? 0 : Steps[before[step].Max()].Hand;

    // The lowest available step with room that belongs to the player, kept for it; −1 for none.
    private int KeepOwn(int playerId, int[] keepers) =>
        Place(playerId, keepers, s => HandOf(s.Index) == playerId);

    // The lowest available step with room, taken by the player; −1 for none.
    private int TakeFree(int playerId, int[] keepers) => Place(playerId, keepers, _ => true);

    private int Place(int playerId, int[] keepers, Func<SiloStep, bool> fits)
    {
        foreach (var s in Steps)
        {
            if (keepers[s.Index] == 0 && Available(s.Index) && fits(s))
            {
                keepers[s.Index] = playerId;
                return s.Index;
            }
        }

        return -1;
    }
}
