namespace Gametest.Logic.Work;

/// <summary>A change of the hand that works a step of the silo.</summary>
/// <param name="From">The old hand's player id, 0 for none.</param>
/// <param name="To">The new hand's player id.</param>
/// <param name="Step">The step the new hand goes on with, counted from 1.</param>
/// <param name="TurnsDoneOver">The turns of the step that are done over; 0 at a checkpoint.</param>
/// <param name="Beside">Whether the new hand joins the old one, which stays on the step.</param>
public readonly record struct HandChange(int From, int To, int Step, int TurnsDoneOver, bool Beside = false);

/// <summary>One step of the silo's job: its own progress, disturbance watch, hands and keepers.</summary>
public sealed class SiloStep
{
    internal SiloStep(int index, JobStep step, bool twoHands)
    {
        Index = index;
        Step = step;
        Progress = new JobProgress([step]);
        Needs = twoHands ? step.Hands : 1;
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

    /// <summary>The player id of the step's second hand, beside <see cref="Hand"/> on a step that needs two; 0 for none.</summary>
    public int SecondHand { get; internal set; }

    /// <summary>The hands the step needs: its <see cref="JobStep.Hands"/> when the job has two hands, else 1.</summary>
    public int Needs { get; }

    /// <summary>
    /// The player ids that keep the step this turn (<see cref="SiloJob.Assign"/>), in ascending id; at most
    /// <see cref="Needs"/>.
    /// </summary>
    public IReadOnlyList<int> Keepers { get; internal set; } = [];

    /// <summary>Whether the step is finished.</summary>
    public bool Done => Progress.Done;
}

/// <summary>
/// The silo's job, step by step: each step its own progress, way, disturbance watch, hands and this turn's keepers, and
/// the order the steps may be worked in. Another hand that takes a step in the middle does the step over; at a
/// checkpoint nothing is lost. These are the AI's first figures of 20 December 2026, not the owner's.
/// <list type="table">
/// <listheader><term>Figure</term><description>value; where</description></listheader>
/// <item><term>The order</term><description>1 break the casing first; 2 bypass the lock and 3 release the vessel after the casing, side by side; 4 lift aboard after both; <c>Silo.Before</c></description></item>
/// <item><term>Hands on a step</term><description>one (35.1); the lift two (35.2); <c>JobStep.Hands</c>, <c>SiloJob.Assign</c></description></item>
/// <item><term>The step a member takes</term><description>the step it keeps (it is that step's hand, or, for a step with no hand yet, the hand of its highest-numbered before-step, and holds F); else the lowest-numbered available step with room, one that another has begun only with a new press; else it waits (<c>OtherHand</c>); <c>SiloJob.Assign</c></description></item>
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
    /// <param name="twoHands">Whether a step needs its <see cref="JobStep.Hands"/>; without it every step needs one hand.</param>
    /// <exception cref="ArgumentException">
    /// The steps are null or empty, or <paramref name="before"/> has another length or names a step not lower than its
    /// own.
    /// </exception>
    public SiloJob(IReadOnlyList<JobStep> steps, IReadOnlyList<IReadOnlyList<int>>? before = null, bool twoHands = false)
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
        Steps = [.. steps.Select((s, i) => new SiloStep(i, s, twoHands))];
    }

    /// <summary>The steps, in order.</summary>
    public IReadOnlyList<SiloStep> Steps { get; }

    /// <summary>How many steps are finished.</summary>
    public int StepsDone => Steps.Count(s => s.Done);

    /// <summary>Whether every step is finished.</summary>
    public bool Done => Steps.All(s => s.Done);

    /// <summary>The steps finished: bit <c>i</c> set when the step of index <c>i</c> is.</summary>
    public byte DoneSteps => (byte)Steps.Where(s => s.Done).Sum(s => 1 << s.Index);

    /// <summary>The indexes of the steps finished, ascending.</summary>
    public IReadOnlyList<int> DoneIndexes => [.. Steps.Where(s => s.Done).Select(s => s.Index)];

    /// <summary>
    /// Marks steps done when a job is restored: no hand, no keepers, no step half done (a step with turns that is not
    /// named done is done over, its watch started afresh).
    /// </summary>
    /// <param name="done">The indexes of the finished steps, each with all its before-steps named too.</param>
    /// <exception cref="ArgumentNullException"><paramref name="done"/> is null.</exception>
    /// <exception cref="ArgumentException">An index is out of range or repeated, a step is named without its before-steps, or a step is already done.</exception>
    public void Restore(IReadOnlyCollection<int> done)
    {
        if (!CanRestore(done))
        {
            throw new ArgumentException("the steps done do not fit the job", nameof(done));
        }

        foreach (var step in Steps)
        {
            step.Hand = 0;
            step.SecondHand = 0;
            step.Keepers = [];
        }

        Hand = 0;
        foreach (var index in done)
        {
            Steps[index].Progress.Complete();
        }

        foreach (var step in Steps.Where(s => !s.Done && s.Progress.TurnsIntoStep > 0))
        {
            step.Progress.StartStepOver();
            step.Watch.NextStep();
        }
    }

    /// <summary>Whether <see cref="Restore"/> would accept these indexes.</summary>
    /// <param name="done">The indexes of the finished steps.</param>
    /// <returns>True when they fit.</returns>
    public bool CanRestore(IReadOnlyCollection<int> done)
    {
        ArgumentNullException.ThrowIfNull(done);
        var named = done.Distinct().ToArray();
        return StepsDone == 0
            && named.Length == done.Count
            && named.All(i => i >= 0 && i < Steps.Count && before[i].All(named.Contains));
    }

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

    /// <summary>
    /// Gives a step to the hands that keep it, for a step that needs two. A lone keeper (<paramref name="second"/> 0)
    /// becomes the step's hand only when it has none, as in <see cref="TakeHand"/>; else nothing changes. A pair becomes
    /// the step's <see cref="SiloStep.Hand"/> and <see cref="SiloStep.SecondHand"/>; the step is done over only when
    /// neither of the two was one of its hands and it has turns. Each of the two that was not a hand is listed: from an
    /// old hand that is not in the pair; else, joining an old hand that stays, beside it; else from the step's own hand,
    /// or, for a step with no hand yet, the hand of its highest-numbered before-step (0 for a step with none), not listed
    /// when that is itself.
    /// </summary>
    /// <param name="step">The step's index.</param>
    /// <param name="first">The first keeper's id, at least 1.</param>
    /// <param name="second">The second keeper's id, above <paramref name="first"/>; 0 for a lone keeper.</param>
    /// <returns>The changes; the turns done over are on the first. Empty when the step is done or nothing changes.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="first"/> is below 1, or <paramref name="second"/> is neither 0 nor above <paramref name="first"/>.
    /// </exception>
    public IReadOnlyList<HandChange> TakeHands(int step, int first, int second = 0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(first, 1);
        if (second != 0)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(second, first);
        }

        var s = Steps[step];
        if (s.Done)
        {
            return [];
        }

        if (second == 0)
        {
            return s.Hand == 0 && TakeHand(step, first) is { } change ? [change] : [];
        }

        int[] pair = [first, second];
        int[] old = [.. new[] { s.Hand, s.SecondHand }.Where(h => h != 0)];
        var leaving = new Queue<int>(old.Where(h => !pair.Contains(h)));
        var staying = old.FirstOrDefault(pair.Contains);
        var ownHand = HandOf(step);
        var turns = s.Progress.TurnsIntoStep;
        var over = turns > 0 && !old.Any(pair.Contains);
        if (over)
        {
            s.Progress.StartStepOver();
            s.Watch.NextStep();
        }

        s.Hand = first;
        s.SecondHand = second;
        Hand = first;
        List<HandChange> changes = [];
        foreach (var id in pair.Where(id => !old.Contains(id)))
        {
            HandChange? change = leaving.Count > 0 ? new HandChange(leaving.Dequeue(), id, step + 1, 0)
                : staying != 0 ? new HandChange(staying, id, step + 1, 0, Beside: true)
                : ownHand != id ? new HandChange(ownHand, id, step + 1, 0)
                : null;
            if (change is { } c)
            {
                changes.Add(over && changes.Count == 0 ? c with { TurnsDoneOver = turns } : c);
            }
        }

        return changes;
    }

    /// <summary>Whether a step has turns worked by a hand other than the player's; its second hand is the player's own.</summary>
    /// <param name="step">The step's index.</param>
    /// <param name="playerId">The player's id.</param>
    /// <returns>True when working it would start it over.</returns>
    public bool InOtherHands(int step, int playerId)
    {
        var s = Steps[step];
        return !s.Done && s.Progress.TurnsIntoStep > 0 && s.Hand != playerId && !(s.SecondHand != 0 && s.SecondHand == playerId);
    }

    /// <summary>
    /// Gives each member at most one step for this turn. Every keeper is cleared; then <paramref name="first"/> and each
    /// of <paramref name="holding"/> in ascending id keeps the lowest available step it is hand or second hand of that
    /// has room (a step with no hand yet counts as its highest-numbered before-step's hand's, as in
    /// <see cref="TakeHand"/>, so the hand that finished a step goes on with the next); then
    /// <paramref name="first"/> and each of <paramref name="could"/> in ascending id without a step takes the lowest
    /// available step with room. A step has room while it has fewer keepers than it <see cref="SiloStep.Needs"/>. A step
    /// that another has begun (<see cref="NeedsNewPress"/>) is taken only by one who <paramref name="takesOver"/> it.
    /// </summary>
    /// <param name="holding">The members that hold F on the silo.</param>
    /// <param name="could">The members that could work.</param>
    /// <param name="first">The hand of a safe run, 0 for none; it always comes first.</param>
    /// <param name="takesOver">The steps a member's press may take over, bit <c>i</c> for the step of index <c>i</c>; null for all, to everyone.</param>
    /// <returns>Each keeper and its step, by ascending step, then ascending id.</returns>
    public IReadOnlyList<(int PlayerId, int Step)> Assign(IReadOnlyCollection<int> holding, IReadOnlyCollection<int> could, int first = 0, Func<int, int>? takesOver = null)
    {
        ArgumentNullException.ThrowIfNull(holding);
        ArgumentNullException.ThrowIfNull(could);
        var keepers = NoKeepers();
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
            if (!placed.Contains(id) && TakeFree(id, keepers, takesOver?.Invoke(id) ?? EveryStep) >= 0)
            {
                placed.Add(id);
            }
        }

        foreach (var s in Steps)
        {
            s.Keepers = [.. keepers[s.Index].Order()];
        }

        return [.. Steps.SelectMany(s => s.Keepers.Select(id => (id, s.Index)))];
    }

    /// <summary>
    /// The step <see cref="Assign"/> would give a player if it held F and could work, with <paramref name="holding"/>
    /// deciding the others' keeps. Changes nothing.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="holding">The members that hold F on the silo.</param>
    /// <param name="takesOver">The steps that another has begun which the player may take over, as in <see cref="Assign"/>.</param>
    /// <returns>The step's index; −1 when none has room; <see cref="Steps"/>' count when the job is done.</returns>
    public int StepFor(int playerId, IReadOnlyCollection<int> holding, int takesOver = EveryStep)
    {
        ArgumentNullException.ThrowIfNull(holding);
        if (Done)
        {
            return Steps.Count;
        }

        var keepers = NoKeepers();
        foreach (var id in holding.Append(playerId).Distinct().Order())
        {
            var kept = KeepOwn(id, keepers);
            if (id == playerId && kept >= 0)
            {
                return kept;
            }
        }

        return TakeFree(playerId, keepers, takesOver);
    }

    /// <summary>
    /// Whether a step is taken by this player only with a new press: another has begun it, and it would start over. The
    /// owner's rule of 24 December 2026. The lift is not touched by it, nor is a step with no turns.
    /// </summary>
    /// <param name="step">The step's index.</param>
    /// <param name="playerId">The player's id.</param>
    /// <returns>True when a press held since before it lay free does not take it.</returns>
    public bool NeedsNewPress(int step, int playerId) => Steps[step].Step.Hands == 1 && InOtherHands(step, playerId);

    /// <summary>Every step, as the steps a press may take over.</summary>
    public const int EveryStep = -1;

    /// <summary>After <see cref="Assign"/>, the steps that a new press would take over: half done, with nobody on them; bit <c>i</c> for the step of index <c>i</c>.</summary>
    public int LeftHalfDone => Steps.Where(s => s.Keepers.Count == 0 && Available(s.Index) && s.Step.Hands == 1 && s.Progress.TurnsIntoStep > 0).Sum(s => 1 << s.Index);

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

        if (Steps.FirstOrDefault(s => s.Keepers.Contains(playerId)) is { } kept)
        {
            return kept.Index;
        }

        var keepers = Steps.Select(s => s.Keepers.ToList()).ToArray();
        var free = KeepOwn(playerId, keepers);
        free = free >= 0 ? free : TakeFree(playerId, keepers, EveryStep);
        return free >= 0 ? free : Steps.First(s => Available(s.Index)).Index;
    }

    // The members in the order they are placed: first, then the others in ascending id.
    private static IEnumerable<int> Order(IEnumerable<int> ids, int first) =>
        first != 0 ? ids.Where(id => id != first).Distinct().Order().Prepend(first) : ids.Distinct().Order();

    // The hand a step belongs to: its own, else, before its first, the hand of its highest-numbered before-step (0 for
    // a step with none), so the hand that finished a step goes on with the next.
    private int HandOf(int step) =>
        Steps[step].Hand != 0 ? Steps[step].Hand : before[step].Count == 0 ? 0 : Steps[before[step].Max()].Hand;

    // No keeper on any step.
    private List<int>[] NoKeepers() => [.. Steps.Select(_ => new List<int>())];

    // The lowest available step with room that belongs to the player (its hand or second hand), kept for it; −1 for none.
    private int KeepOwn(int playerId, List<int>[] keepers) =>
        Place(playerId, keepers, s => HandOf(s.Index) == playerId || (s.SecondHand != 0 && s.SecondHand == playerId));

    // The lowest available step with room, taken by the player; one that another has begun only when it takes that over; −1 for none.
    private int TakeFree(int playerId, List<int>[] keepers, int takesOver) => Place(playerId, keepers, s => (takesOver & (1 << s.Index)) != 0 || !NeedsNewPress(s.Index, playerId));

    private int Place(int playerId, List<int>[] keepers, Func<SiloStep, bool> fits)
    {
        foreach (var s in Steps)
        {
            if (keepers[s.Index].Count < s.Needs && Available(s.Index) && fits(s))
            {
                keepers[s.Index].Add(playerId);
                return s.Index;
            }
        }

        return -1;
    }
}
