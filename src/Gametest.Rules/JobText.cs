using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>The words on screen for the silo's steps, their times and hearing, and the work under way.</summary>
public static class JobText
{
    /// <summary>How near the silo's centre, in centimetres, its words are shown.</summary>
    public const int ShowWithinCm = 1000;

    private const int MillisecondsPerSecond = 1000;
    private const int CentimetresPerMetre = 100;

    /// <summary>Whether the silo's words are shown: the player is at a silo and within <see cref="ShowWithinCm"/> of its centre.</summary>
    /// <param name="silo">Whether the world has a silo.</param>
    /// <param name="xCm">East position in centimetres.</param>
    /// <param name="zCm">North position in centimetres.</param>
    /// <returns>True when the words are shown.</returns>
    public static bool Shows(bool silo, int xCm, int zCm)
    {
        if (!silo)
        {
            return false;
        }

        long dx = (long)xCm - Silo.XCm;
        long dz = (long)zCm - Silo.ZCm;
        return (dx * dx) + (dz * dz) <= (long)ShowWithinCm * ShowWithinCm;
    }

    /// <summary>What a way costs in ore, in words.</summary>
    /// <param name="ore">The ore lost, 0 or more.</param>
    /// <returns>"loses no ore", "loses n ore, a tenth" for a tenth of the silo's ore, or "loses n ore".</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="ore"/> is negative.</exception>
    public static string Price(int ore)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ore);
        if (ore == 0)
        {
            return "loses no ore";
        }

        return ore * 10 == Silo.Ore
            ? string.Create(CultureInfo.InvariantCulture, $"loses {ore} ore, a tenth")
            : string.Create(CultureInfo.InvariantCulture, $"loses {ore} ore");
    }

    /// <summary>One step's line: number, name, seconds, how far it is heard and felt, and its price when it has one.</summary>
    /// <param name="number">The step's number, from 1.</param>
    /// <param name="step">The step.</param>
    /// <param name="ore">The ore the step loses; the price is shown from 1.</param>
    /// <param name="oneAnchor">Whether the step lies on one anchor point; the words follow the price.</param>
    /// <param name="breaks">Whether the step breaks the lock; " · breaks the lock" ends the line.</param>
    /// <returns>The line.</returns>
    public static string StepLine(int number, WorkStep step, int ore = 0, bool oneAnchor = false, bool breaks = false)
    {
        ArgumentNullException.ThrowIfNull(step);
        var heard = Sensing.ReachCm(step.Sound, 100) / CentimetresPerMetre;
        var felt = Sensing.ReachCm(step.Vibration, 100) / CentimetresPerMetre;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{number}. {step.Name} · {step.Seconds} s · heard to {heard} m, felt to {felt} m{(ore >= 1 ? " · " + Price(ore) : string.Empty)}{(oneAnchor ? " · one anchor point" : string.Empty)}{(breaks ? " · breaks the lock" : string.Empty)}");
    }

    /// <summary>One way's line for a step: the way, seconds, and how far it is heard and felt, chosen or not.</summary>
    /// <param name="way">The way.</param>
    /// <param name="step">The step in that way.</param>
    /// <param name="ore">The ore the step loses in that way.</param>
    /// <param name="chosen">Whether this is the way chosen.</param>
    /// <param name="oneAnchor">Whether the step lies on one anchor point in this way; the price then ends ", one anchor point".</param>
    /// <param name="breaks">Whether the step breaks the lock in this way; the price then ends ", breaks the lock".</param>
    /// <returns>The line.</returns>
    public static string WayLine(WorkWay way, WorkStep step, int ore, bool chosen, bool oneAnchor = false, bool breaks = false)
    {
        ArgumentNullException.ThrowIfNull(step);
        return Way(way, step, Price(ore) + (oneAnchor ? ", one anchor point" : string.Empty) + (breaks ? ", breaks the lock" : string.Empty), chosen);
    }

    // A way's line from its price text: the way, seconds, how far it is heard and felt, the price, and whether it is chosen.
    private static string Way(WorkWay way, WorkStep step, string price, bool chosen)
    {
        var heard = Sensing.ReachCm(step.Sound, 100) / CentimetresPerMetre;
        var felt = Sensing.ReachCm(step.Vibration, 100) / CentimetresPerMetre;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{WorkWays.Name(way)} · {step.Seconds} s · heard to {heard} m, felt to {felt} m · {price}{(chosen ? " · chosen" : string.Empty)}");
    }

    /// <summary>The step the player is on: <see cref="JobNow.Step"/>, else the steps done.</summary>
    /// <param name="job">The job.</param>
    /// <returns>0 to 4; 4 only when the silo is open; for the lock's repair 0 to 3.</returns>
    public static int StepOf(JobNow job)
    {
        ArgumentNullException.ThrowIfNull(job);
        return Math.Clamp(job.Step ?? job.StepsDone, 0, CountOf(job));
    }

    /// <summary>Whether the job has no step left to work.</summary>
    /// <param name="job">The job; null before the server has told one, which is not done.</param>
    /// <returns>True when all of its steps are done.</returns>
    public static bool Done(JobNow? job) => job is not null && StepOf(job) >= CountOf(job);

    /// <summary>The steps done, a bit per step: <see cref="JobNow.DoneSteps"/>, else the first steps done.</summary>
    /// <param name="job">The job.</param>
    /// <returns>The mask, bit 0 the first step.</returns>
    public static int DoneOf(JobNow job)
    {
        ArgumentNullException.ThrowIfNull(job);
        return job.DoneSteps ?? (byte)((1 << Math.Min((int)job.StepsDone, CountOf(job))) - 1);
    }

    /// <summary>The silo's heading, the four step lines in the chosen way, and the next step's three ways.</summary>
    /// <param name="stepsDone">How many steps are done, 0 to 4.</param>
    /// <param name="way">The chosen way.</param>
    /// <param name="ore">The ore in the silo, clamped to 0 to <see cref="Silo.Ore"/>.</param>
    /// <param name="lockBreaks">Whether to say which steps break the lock.</param>
    /// <returns>The lines.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="stepsDone"/> is not 0 to 4.</exception>
    public static IReadOnlyList<string> Steps(int stepsDone, WorkWay way, int ore, bool lockBreaks = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(stepsDone);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(stepsDone, Silo.Steps.Count);
        return StepsCore(stepsDone, (1 << stepsDone) - 1, 0, false, false, way, ore, lockBreaks);
    }

    /// <summary>The silo's heading, the four step lines with each step's mark, and the player's step's three ways.</summary>
    /// <param name="step">The player's step, 0 to 4.</param>
    /// <param name="doneSteps">The steps done, a bit per step.</param>
    /// <param name="othersOn">The steps another hand keeps, a bit per step.</param>
    /// <param name="working">Whether the player is working; a waiting player's own step that another hand keeps is marked " · another hand".</param>
    /// <param name="way">The chosen way.</param>
    /// <param name="ore">The ore in the silo, clamped to 0 to <see cref="Silo.Ore"/>.</param>
    /// <param name="lockBreaks">Whether to say which steps break the lock: " · breaks the lock" after a step's price, ", breaks the lock" after a way's.</param>
    /// <returns>
    /// The lines: " · done", " · working", " · working, two hands" (the player's step that needs two hands, another hand on it too),
    /// " · next", " · another hand", " · another hand, needs two" (a step that needs two hands, another hand on it),
    /// " · open" or nothing for each step.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="step"/> is not 0 to 4.</exception>
    public static IReadOnlyList<string> Steps(int step, int doneSteps, int othersOn, bool working, WorkWay way, int ore, bool lockBreaks = false) =>
        StepsCore(step, doneSteps, othersOn, working, true, way, ore, lockBreaks);

    private static List<string> StepsCore(int step, int doneSteps, int othersOn, bool working, bool marksOpen, WorkWay way, int ore, bool lockBreaks)
    {
        var steps = Silo.Steps;
        ArgumentOutOfRangeException.ThrowIfNegative(step);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(step, steps.Count);
        var lines = new List<string>
        {
            string.Create(
                CultureInfo.InvariantCulture,
                $"silo: {steps.Count} steps, {WorkWays.Name(way)}, {Silo.TotalSeconds(way)} s in all, {Price(Silo.OreLost(way))}"),
        };
        for (var i = 0; i < steps.Count; i++)
        {
            var line = StepLine(i + 1, steps[i].In(way), steps[i].OreLost(way), steps[i].OneAnchor(way), lockBreaks && steps[i].Breaks(way));
            lines.Add(line + Mark(steps[i], i, step, doneSteps, othersOn, working, marksOpen && Silo.Before[i].All(before => Has(doneSteps, before))));
        }

        if (step < steps.Count)
        {
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"ways of step {step + 1} (Q changes):"));
            foreach (var shown in WorkWays.Shown)
            {
                lines.Add(WayLine(shown, steps[step].In(shown), steps[step].OreLost(shown), shown == way, steps[step].OneAnchor(shown), lockBreaks && steps[step].Breaks(shown)));
            }
        }

        lines.Add(string.Create(CultureInfo.InvariantCulture, $"ore in the silo: {Math.Clamp(ore, 0, Silo.Ore)} of {Silo.Ore}"));
        return lines;
    }

    private static string Mark(JobStep jobStep, int i, int step, int doneSteps, int othersOn, bool working, bool open)
    {
        if (Has(doneSteps, i))
        {
            return " · done";
        }

        if (i == step)
        {
            return working && Has(othersOn, i) && jobStep.Hands == 2 ? " · working, two hands"
                : working ? " · working"
                : Has(othersOn, i) ? " · another hand"
                : " · next";
        }

        if (Has(othersOn, i))
        {
            return jobStep.Hands == 2 ? " · another hand, needs two" : " · another hand";
        }

        return open ? " · open" : string.Empty;
    }

    private static int CountOf(JobNow job) =>
        job.Job == (byte)JobKind.Repair ? LockRepair.Steps.Count : Silo.Steps.Count;

    /// <summary>
    /// The lock's repair: its heading with the maximum the lock will have once mended, the three step lines with each
    /// step's mark and what it costs the lock, the player's step's three ways, and the lock itself.
    /// </summary>
    /// <param name="step">The player's step, 0 to 3.</param>
    /// <param name="doneSteps">The steps done, a bit per step.</param>
    /// <param name="othersOn">The steps another hand keeps, a bit per step.</param>
    /// <param name="working">Whether the player is working.</param>
    /// <param name="way">The chosen way.</param>
    /// <param name="lockNow">The lock's durability now.</param>
    /// <param name="lowered">What the repair's fast steps have lowered its maximum so far.</param>
    /// <param name="carried">The ore the player holds; shown from 1.</param>
    /// <param name="oneAnchor">Whether the ore lies on one anchor point.</param>
    /// <returns>The lines.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="step"/> is not 0 to 3, or <paramref name="lowered"/> is negative.</exception>
    public static IReadOnlyList<string> RepairSteps(int step, int doneSteps, int othersOn, bool working, WorkWay way, Durability lockNow, int lowered, int? carried = null, bool oneAnchor = false)
    {
        var steps = LockRepair.Steps;
        ArgumentOutOfRangeException.ThrowIfNegative(step);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(step, steps.Count);
        var coming = lowered;
        for (var i = 0; i < steps.Count; i++)
        {
            coming += Has(doneSteps, i) ? 0 : steps[i].MaxLost(way);
        }

        var lines = new List<string>
        {
            string.Create(
                CultureInfo.InvariantCulture,
                $"the lock's repair: {steps.Count} steps, {WorkWays.Name(way)}, {LockRepair.TotalSeconds(way)} s in all; its maximum {LockRepair.Whole.Max} to {LockRepair.Mended(coming).Max}"),
        };
        for (var i = 0; i < steps.Count; i++)
        {
            var lost = steps[i].MaxLost(way);
            var line = StepLine(i + 1, steps[i].In(way)) + (lost >= 1 ? string.Create(CultureInfo.InvariantCulture, $" · its maximum {lost} lower") : string.Empty);
            lines.Add(line + Mark(steps[i], i, step, doneSteps, othersOn, working, false));
        }

        if (step < steps.Count)
        {
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"ways of step {step + 1} (Q changes):"));
            foreach (var shown in WorkWays.Shown)
            {
                var lost = steps[step].MaxLost(shown);
                var price = lost >= 1 ? string.Create(CultureInfo.InvariantCulture, $"lowers its maximum {lost} more") : "spares the lock";
                lines.Add(Way(shown, steps[step].In(shown), price, shown == way));
            }
        }

        lines.Add(lockNow.Broken
            ? string.Create(CultureInfo.InvariantCulture, $"the lock: broken, 0 of at most {lockNow.Max}")
            : string.Create(CultureInfo.InvariantCulture, $"the lock: {lockNow.Now} of at most {lockNow.Max}; it was at most {LockRepair.Whole.Max}"));
        if (carried is >= 1)
        {
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"you hold {carried} ore, on {(oneAnchor ? "one anchor point" : "two anchor points")}"));
        }

        return lines;
    }

    /// <summary>The whole seconds worked into the current step.</summary>
    /// <param name="turnsIntoStep">Turns counted into the step.</param>
    /// <param name="working">Whether work counted on the last turn.</param>
    /// <param name="msSince">Milliseconds since the last server message.</param>
    /// <param name="stepSeconds">The step's seconds, the most to show.</param>
    /// <returns>Seconds from 0 to <paramref name="stepSeconds"/>.</returns>
    public static int SecondsDone(int turnsIntoStep, bool working, long msSince, int stepSeconds)
    {
        var ms = ((long)turnsIntoStep * TurnClock.TurnMilliseconds) + (working ? msSince : 0);
        var seconds = ms / MillisecondsPerSecond;
        return (int)Math.Clamp(seconds, 0, stepSeconds);
    }

    /// <summary>What the work line says. When the lift left ore in the silo the line says how much, and names the ore tank more shortly to have room for it.</summary>
    /// <param name="stepsDone">The player's step, 0 to 4; 4 only when the silo is open.</param>
    /// <param name="secondsDone">Seconds worked into the current step.</param>
    /// <param name="working">Whether work is counting.</param>
    /// <param name="pause">Why held work counts nothing.</param>
    /// <param name="held">Whether the work key is held.</param>
    /// <param name="way">The chosen way.</param>
    /// <param name="ore">The ore in the silo.</param>
    /// <param name="otherHand">Whether the step in progress was begun by another hand, so that working it starts it over.</param>
    /// <param name="safely">Whether the player is doing it all safely.</param>
    /// <param name="why">Why a safe run was refused or stopped.</param>
    /// <param name="carried">The ore the player holds: 0 until the ore tank is aboard (or when the hands took nothing), the player's share once taken, null from an older sender or a cell that does not take ore.</param>
    /// <param name="oneAnchor">Whether the lift lay on one anchor point.</param>
    /// <returns>The line.</returns>
    public static string Work(int stepsDone, int secondsDone, bool working, JobPause pause, bool held, WorkWay way, int ore, bool otherHand = false, bool safely = false, SafelyReason why = SafelyReason.None, int? carried = null, bool oneAnchor = false)
    {
        var steps = Silo.Steps;
        if (stepsDone >= steps.Count)
        {
            if (carried is { } hold)
            {
                var anchors = oneAnchor ? "one anchor point" : "two anchor points";
                return (hold >= 1, ore >= 1) switch
                {
                    (true, true) => string.Create(CultureInfo.InvariantCulture, $"aboard: you hold {hold} ore, on {anchors}, {ore} left in the silo"),
                    (true, false) => string.Create(CultureInfo.InvariantCulture, $"the ore tank is aboard: you hold {hold} ore, on {anchors}"),
                    (false, true) => string.Create(CultureInfo.InvariantCulture, $"the ore tank is aboard: {ore} ore left in the silo"),
                    _ => "the ore tank is aboard: the hands that lifted it hold its ore",
                };
            }

            return string.Create(CultureInfo.InvariantCulture, $"the silo is open: all {steps.Count} steps done, {ore} ore inside");
        }

        return WorkCore(steps, JobKind.Breaching, stepsDone, secondsDone, working, pause, held, way, otherHand, safely, why);
    }

    /// <summary>What the work line says for the lock's repair, as <see cref="Work"/> for the silo's steps.</summary>
    /// <param name="stepsDone">The player's step, 0 to 3; 3 only when the lock is mended.</param>
    /// <param name="secondsDone">Seconds worked into the current step.</param>
    /// <param name="working">Whether work is counting.</param>
    /// <param name="pause">Why held work counts nothing.</param>
    /// <param name="held">Whether the work key is held.</param>
    /// <param name="way">The chosen way.</param>
    /// <param name="lockNow">The lock's durability now.</param>
    /// <param name="otherHand">Whether the step in progress was begun by another hand, so that working it starts it over.</param>
    /// <param name="safely">Whether the player is doing it all safely.</param>
    /// <param name="why">Why a safe run was refused or stopped.</param>
    /// <returns>The line.</returns>
    public static string RepairWork(int stepsDone, int secondsDone, bool working, JobPause pause, bool held, WorkWay way, Durability lockNow, bool otherHand = false, bool safely = false, SafelyReason why = SafelyReason.None)
    {
        var steps = LockRepair.Steps;
        return stepsDone >= steps.Count
            ? string.Create(CultureInfo.InvariantCulture, $"the lock is mended: {lockNow.Now} of at most {lockNow.Max}, it was at most {LockRepair.Whole.Max}")
            : WorkCore(steps, JobKind.Repair, stepsDone, secondsDone, working, pause, held, way, otherHand, safely, why);
    }

    private static string WorkCore(IReadOnlyList<JobStep> steps, JobKind job, int stepsDone, int secondsDone, bool working, JobPause pause, bool held, WorkWay way, bool otherHand, bool safely, SafelyReason why)
    {
        var step = steps[stepsDone].In(way);
        var wayName = WorkWays.Name(way);
        if (held && pause == JobPause.OutOfReach)
        {
            return "too far from the silo to work";
        }

        if (held && pause == JobPause.NotStill)
        {
            return "stand still to work";
        }

        if (held && pause == JobPause.HandsBusy)
        {
            return "swapping tools: the work waits";
        }

        if (held && pause == JobPause.OtherHand)
        {
            return "another hand is on the silo: the work waits";
        }

        if (held && pause == JobPause.PressAgain)
        {
            return $"another hand has begun to {step.Name}: let go, then hold F to take it over; it starts over";
        }

        if (held && pause == JobPause.SecondHand)
        {
            return $"a second hand is needed to {step.Name}: the work waits";
        }

        if (safely)
        {
            var safe = steps[stepsDone].Safe;
            return string.Create(CultureInfo.InvariantCulture, $"doing it all safely, K stops: {safe.Name}, {secondsDone} of {safe.Seconds} s");
        }

        if (working)
        {
            return string.Create(CultureInfo.InvariantCulture, $"working: {step.Name}, {wayName}, {secondsDone} of {step.Seconds} s");
        }

        if (why != SafelyReason.None)
        {
            return $"not doing it all safely: {SafelyWhy(why, stepsDone, job)}";
        }

        if (otherHand)
        {
            return $"hold F to {step.Name}, {wayName}: begun by another hand, it starts over";
        }

        return secondsDone > 0
            ? string.Create(CultureInfo.InvariantCulture, $"let go: {step.Name}, {wayName}, stays at {secondsDone} of {step.Seconds} s")
            : $"hold F to {step.Name}, {wayName}";
    }

    /// <summary>Why a safe run was refused or stopped, in words.</summary>
    /// <param name="reason">The reason.</param>
    /// <param name="stepsDone">The run's step, as the steps done; for <see cref="SafelyReason.Heard"/> and <see cref="SafelyReason.NeedsTwo"/> 0 to 3.</param>
    /// <returns>The words.</returns>
    /// <param name="job">The job whose steps the run is on.</param>
    /// <exception cref="ArgumentOutOfRangeException">The reason is none or unknown, or Heard or NeedsTwo with <paramref name="stepsDone"/> not a step of the job.</exception>
    public static string SafelyWhy(SafelyReason reason, int stepsDone, JobKind job = JobKind.Breaching) => reason switch
    {
        SafelyReason.NotAtSilo => "not at the silo",
        SafelyReason.OtherHand => "another hand is on the silo",
        SafelyReason.Clock => "a clock is running",
        SafelyReason.Heard => string.Create(
            CultureInfo.InvariantCulture,
            $"someone within {Safely.HearingCm(StepAt(stepsDone, job)) / CentimetresPerMetre} m can hear"),
        SafelyReason.Disturbance => "a disturbance counts",
        SafelyReason.Pressed => "K pressed",
        SafelyReason.ByHand => "worked by hand",
        SafelyReason.Done => "the job is done",
        SafelyReason.PressAgain => "another hand has begun what is left: press K again to take it over",
        SafelyReason.NeedsTwo => $"a second hand is needed to {StepAt(stepsDone, job).Name}",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "not a reason that is told"),
    };

    /// <summary>The words for a change of a safe run.</summary>
    /// <param name="change">The change.</param>
    /// <param name="job">The job the run is on.</param>
    /// <returns>The line.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="SafelyChange.PlayerId"/> is below 1.</exception>
    public static string SafelyLine(SafelyChange change, JobKind job = JobKind.Breaching)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(change.PlayerId, 1);
        return change.Kind switch
        {
            SafelyChangeKind.Started => string.Create(CultureInfo.InvariantCulture, $"work: player {change.PlayerId} does it all safely from {(job == JobKind.Repair ? "repair " : string.Empty)}step {change.Step}"),
            SafelyChangeKind.Stopped => string.Create(CultureInfo.InvariantCulture, $"work: player {change.PlayerId} stopped doing it all safely: {SafelyWhy(change.Reason, change.Step - 1, job)}"),
            SafelyChangeKind.Refused => string.Create(CultureInfo.InvariantCulture, $"work: player {change.PlayerId} may not do it all safely: {SafelyWhy(change.Reason, change.Step - 1, job)}"),
            _ => throw new ArgumentOutOfRangeException(nameof(change), change.Kind, "not a kind of change"),
        };
    }

    /// <summary>Whether the safe key asks this frame: K pressed while the work key is not held.</summary>
    /// <param name="keyPressed">Whether K was pressed.</param>
    /// <param name="workHeld">Whether the work key is held.</param>
    /// <returns>True when it asks.</returns>
    public static bool AsksSafely(bool keyPressed, bool workHeld) => keyPressed && !workHeld;

    private static bool Has(int mask, int step) => (mask & (1 << step)) != 0;

    private static JobStep StepAt(int stepsDone, JobKind job)
    {
        var steps = job == JobKind.Repair ? LockRepair.Steps : Silo.Steps;
        ArgumentOutOfRangeException.ThrowIfNegative(stepsDone);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(stepsDone, steps.Count);
        return steps[stepsDone];
    }

    /// <summary>
    /// The words for the ore a lifting hand took from the silo at the lift's finish, for the cell server's log.
    /// </summary>
    /// <param name="playerId">The hand's player id, 1 or more.</param>
    /// <param name="ore">The ore taken, 1 or more.</param>
    /// <param name="oneAnchor">Whether it lies on one anchor point (else two).</param>
    /// <returns>The line.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="playerId"/> or <paramref name="ore"/> is below 1.
    /// </exception>
    public static string TakeLine(int playerId, int ore, bool oneAnchor)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(playerId, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(ore, 1);
        var anchor = oneAnchor ? "one anchor point" : "two anchor points";
        return string.Create(CultureInfo.InvariantCulture, $"ore: player {playerId} takes {ore} ore from the silo, on {anchor}");
    }

    /// <summary>The words for a take of ore the ledger booked, for the cell server's log.</summary>
    /// <param name="ore">The ore taken, 1 or more.</param>
    /// <returns>The line.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="ore"/> is below 1.</exception>
    public static string TakeBookedLine(int ore)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(ore, 1);
        return string.Create(CultureInfo.InvariantCulture, $"ore: {ore} ore taken from the silo booked");
    }

    /// <summary>The words for what the ledger answered a fetch of what the lift left, for the cell server's log.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="message">What it is told.</param>
    /// <returns>The line.</returns>
    public static string FetchLine(int playerId, Emptied message)
    {
        ArgumentNullException.ThrowIfNull(message);
        return (EmptiedWhat)message.What == EmptiedWhat.Took
            ? string.Create(CultureInfo.InvariantCulture, $"ore: player {playerId} fetched {message.Ore} ore from the silo, {message.OreLeft} left")
            : string.Create(CultureInfo.InvariantCulture, $"ore: player {playerId} fetched nothing from the silo: {(EmptiedWhat)message.What}");
    }

    /// <summary>The words for what the ledger answered of ore that goes one way or another, for the cell server's log.</summary>
    /// <param name="moved">What came of it.</param>
    /// <returns>The line.</returns>
    public static string OreLine(OreMoved moved)
    {
        ArgumentNullException.ThrowIfNull(moved);
        var (player, message) = (moved.PlayerId, moved.Message);
        return (moved.Goes, (EmptiedWhat)message.What) switch
        {
            (OreGoes.FromSilo, _) => FetchLine(player, message),
            (OreGoes.ToSilo, EmptiedWhat.Took) => string.Create(CultureInfo.InvariantCulture, $"ore: player {player} put {message.Ore} ore back in the silo, {message.OreLeft} there"),
            (OreGoes.ToSilo, _) => string.Create(CultureInfo.InvariantCulture, $"ore: player {player} put nothing back in the silo: {(EmptiedWhat)message.What}"),
            (_, EmptiedWhat.Took) => string.Create(CultureInfo.InvariantCulture, $"ore: player {player} threw {message.Ore} ore away for good"),
            _ => string.Create(CultureInfo.InvariantCulture, $"ore: player {player} threw nothing away: {(EmptiedWhat)message.What}"),
        };
    }

    /// <summary>The words for a change of the silo's hand: a takeover, a hand going on after another, or one joining another beside it.</summary>
    /// <param name="change">The change.</param>
    /// <param name="turnsPerSecond">The server's turns per second, at least 1.</param>
    /// <param name="job">The job the hands are on; the repair's steps read "repair step n".</param>
    /// <returns>The line.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="HandChange.From"/> or <paramref name="turnsPerSecond"/> is below 1.</exception>
    public static string HandLine(HandChange change, int turnsPerSecond, JobKind job = JobKind.Breaching)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(change.From, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(turnsPerSecond, 1);
        var at = job == JobKind.Repair ? $"repair step {change.Step}" : $"step {change.Step}";
        var of = job == JobKind.Repair ? string.Empty : " of the silo";
        return change.TurnsDoneOver > 0
            ? string.Create(CultureInfo.InvariantCulture, $"work: player {change.To} takes over {at}{of} from player {change.From}: {change.TurnsDoneOver / turnsPerSecond} s done over")
            : change.Beside
            ? string.Create(CultureInfo.InvariantCulture, $"work: player {change.To} joins player {change.From} at {at}{of}")
            : string.Create(CultureInfo.InvariantCulture, $"work: player {change.To} goes on with {at}{of} after player {change.From}");
    }

    /// <summary>The words for a player finishing a step of the lock's repair, for the cell server's log.</summary>
    /// <param name="playerId">The player's id, 1 or more.</param>
    /// <param name="step">The step, from 1.</param>
    /// <param name="way">The way it was done in.</param>
    /// <returns>The line; the fast way adds what it lowered the lock's maximum by.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="playerId"/> is below 1 or <paramref name="step"/> is not 1 to 3.</exception>
    public static string RepairDoneLine(int playerId, int step, WorkWay way)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(playerId, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(step, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(step, LockRepair.Steps.Count);
        var lost = LockRepair.Steps[step - 1].MaxLost(way);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"work: player {playerId} done repair step {step}, {WorkWays.Name(way)}{(lost >= 1 ? $"; its maximum {lost} lower" : string.Empty)}");
    }

    /// <summary>The words for a cell server taking a saved silo up, for its log.</summary>
    /// <param name="server">The cell server whose save it was, 1 or more.</param>
    /// <param name="silo">The saved silo.</param>
    /// <returns>The line: the steps done of 4 and the ore left.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="server"/> is below 1.</exception>
    public static string SiloLoadedLine(int server, SavedSilo silo)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(server, 1);
        ArgumentNullException.ThrowIfNull(silo);
        return string.Create(CultureInfo.InvariantCulture, $"loads the silo of cell server {server}: {silo.Done.Length} of {Silo.Steps.Count} steps done, {silo.Ore} ore");
    }

    /// <summary>The words for a cell server taking a saved lock up, for its log (only with the repair).</summary>
    /// <param name="server">The cell server whose save it was, 1 or more.</param>
    /// <param name="silo">The saved silo.</param>
    /// <returns>The line: the lock now, its maximum and the repair's steps done of 3.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="server"/> is below 1.</exception>
    public static string LockLoadedLine(int server, SavedSilo silo)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(server, 1);
        ArgumentNullException.ThrowIfNull(silo);
        return string.Create(CultureInfo.InvariantCulture, $"loads the lock of cell server {server}: {silo.LockNow} of at most {silo.LockMax}, repair {silo.RepairDone} of {LockRepair.Steps.Count}");
    }

    /// <summary>The words for a saved silo not taken because the silo was worked here, for the log.</summary>
    /// <param name="server">The cell server whose save it was, 1 or more.</param>
    /// <returns>The line.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="server"/> is below 1.</exception>
    public static string SiloNotLoadedLine(int server)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(server, 1);
        return string.Create(CultureInfo.InvariantCulture, $"does not load the silo of cell server {server}: it was worked here");
    }

    /// <summary>The words for a saved silo taken while a half step here was done over, for the log.</summary>
    /// <param name="server">The cell server whose save it was, 1 or more.</param>
    /// <returns>The line.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="server"/> is below 1.</exception>
    public static string SiloHalfStepDoneOverLine(int server)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(server, 1);
        return string.Create(CultureInfo.InvariantCulture, $"loads the silo of cell server {server}: a half step here is done over");
    }

    /// <summary>The words for the silo forgotten because its place went to another server, for the log.</summary>
    /// <param name="server">The cell server the silo's place went to, 1 or more.</param>
    /// <returns>The line.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="server"/> is below 1.</exception>
    public static string SiloForgottenLine(int server)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(server, 1);
        return string.Create(CultureInfo.InvariantCulture, $"forgets the silo: its place went to cell server {server}");
    }

    /// <summary>The words for the silo asked for because its place came from another server, for the log.</summary>
    /// <param name="server">The cell server the silo's place came from, 1 or more.</param>
    /// <returns>The line.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="server"/> is below 1.</exception>
    public static string SiloAskedLine(int server)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(server, 1);
        return string.Create(CultureInfo.InvariantCulture, $"asks for the silo: its place came from cell server {server}");
    }

    /// <summary>The words for a silo whose place moved here but has no save, for the log.</summary>
    /// <returns>The line.</returns>
    public static string SiloMovedFreshLine() => "the silo moved here has no save; it starts fresh";

    /// <summary>The words for a saved silo not taken because it does not fit this cell, for the log.</summary>
    /// <param name="server">The cell server whose save it was, 1 or more.</param>
    /// <returns>The line.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="server"/> is below 1.</exception>
    public static string SiloDoesNotFitLine(int server)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(server, 1);
        return string.Create(CultureInfo.InvariantCulture, $"does not load the silo of cell server {server}: it does not fit");
    }

    /// <summary>The words for the silo's lock breaking in a player's hands, for the cell server's log.</summary>
    /// <param name="playerId">The player's id, 1 or more.</param>
    /// <returns>The line.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="playerId"/> is below 1.</exception>
    public static string LockBrokeLine(int playerId)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(playerId, 1);
        return string.Create(CultureInfo.InvariantCulture, $"lock: player {playerId} broke the silo's lock, fast");
    }

    /// <summary>The words for the lock mended, for the cell server's log.</summary>
    /// <param name="mended">The lock as mended.</param>
    /// <returns>The line.</returns>
    public static string LockMendedLine(Durability mended) =>
        string.Create(CultureInfo.InvariantCulture, $"lock: mended, {mended.Now} of at most {mended.Max}; it was at most {LockRepair.Whole.Max}");

    /// <summary>Whether the way changes this frame: Q, or the stick pressed while the work key is held.</summary>
    /// <param name="wayKeyPressed">Whether the way key was pressed.</param>
    /// <param name="workHeld">Whether the work key is held.</param>
    /// <param name="padRunPressed">Whether the pad's run stick was pressed.</param>
    /// <returns>True when the way changes.</returns>
    public static bool ChangesWay(bool wayKeyPressed, bool workHeld, bool padRunPressed) =>
        wayKeyPressed || (workHeld && padRunPressed);
}
