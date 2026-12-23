using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;

namespace Gametest.Rules;

/// <summary>The words for the disturbances of the silo's steps: the AI's first draft of 20 December 2026.</summary>
public static class DisturbanceText
{
    private const int TurnsPerSecond = 10;
    private const int MillisecondsPerTurn = 100;
    private const int MillisecondsPerSecond = 1000;
    private const int CentimetresPerMetre = 100;

    // Figures under which every row of the table comes: a new lock and a wall thick enough to bind.
    private static readonly SiloNumbers WholeTable = new(0, Disturbances.CasingBindsFromWallMm);

    /// <summary>The name of a disturbance.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>"the lock's countdown"; "the binding casing".</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is none or not a kind.</exception>
    public static string Name(DisturbanceKind kind) => kind switch
    {
        DisturbanceKind.LockCountdown => "the lock's countdown",
        DisturbanceKind.CasingBinds => "the binding casing",
        _ => throw NoWords(kind),
    };

    /// <summary>What comes, in words.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>"the lock counts toward an alarm"; "the casing binds on the cut".</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is none or not a kind.</exception>
    public static string Comes(DisturbanceKind kind) => kind switch
    {
        DisturbanceKind.LockCountdown => "the lock counts toward an alarm",
        DisturbanceKind.CasingBinds => "the casing binds on the cut",
        _ => throw NoWords(kind),
    };

    /// <summary>What comes and how long it counts, for the log.</summary>
    /// <param name="disturbance">The disturbance that came.</param>
    /// <returns>"the lock counts toward an alarm, 10 s to answer", with the row's own seconds.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The kind has no words.</exception>
    public static string Came(Disturbance disturbance)
    {
        ArgumentNullException.ThrowIfNull(disturbance);
        return string.Create(
            CultureInfo.InvariantCulture, $"{Comes(disturbance.Kind)}, {disturbance.CountdownSeconds} s to answer");
    }

    /// <summary>Why it comes, from the silo's number.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>"the lock is worn 30 %"; "the casing's wall is 12 mm".</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is none or not a kind.</exception>
    public static string Cause(DisturbanceKind kind) => kind switch
    {
        DisturbanceKind.LockCountdown => string.Create(
            CultureInfo.InvariantCulture, $"the lock is worn {Silo.Numbers.LockWearPercent} %"),
        DisturbanceKind.CasingBinds => string.Create(
            CultureInfo.InvariantCulture, $"the casing's wall is {Silo.Numbers.CasingWallMm} mm"),
        _ => throw NoWords(kind),
    };

    /// <summary>What it costs unanswered, in the panel's short form.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="step">The step counted from 1.</param>
    /// <returns>"the alarm goes off"; "step 1 is done over".</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is none or not a kind.</exception>
    public static string Price(DisturbanceKind kind, int step) => kind switch
    {
        DisturbanceKind.LockCountdown => "the alarm goes off",
        DisturbanceKind.CasingBinds => string.Create(CultureInfo.InvariantCulture, $"step {step} is done over"),
        _ => throw NoWords(kind),
    };

    /// <summary>What it costs unanswered, in the log's form.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="step">The step counted from 1.</param>
    /// <returns>The price and, for the lock, how far and how long the alarm is heard; the casing's price alone.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is none or not a kind.</exception>
    public static string Consequence(DisturbanceKind kind, int step) => kind switch
    {
        DisturbanceKind.LockCountdown => string.Create(
            CultureInfo.InvariantCulture,
            $"{Price(kind, step)}, heard to {AlarmMetres()} m for {Disturbances.AlarmSeconds} s"),
        DisturbanceKind.CasingBinds => Price(kind, step),
        _ => throw NoWords(kind),
    };

    /// <summary>The panel's lines for the next step in a way.</summary>
    /// <param name="stepsDone">The steps done, 0 or more.</param>
    /// <param name="way">The way.</param>
    /// <returns>No line when the silo is open, one when nothing disturbs the step, two when something does.</returns>
    public static IReadOnlyList<string> Ahead(int stepsDone, WorkWay way) =>
        AheadCore(Silo.Steps, string.Empty, Disturbances.ForSilo, stepsDone, way);

    /// <summary>
    /// The panel's lines for the next step in a way, knowing the job's disturbance: a step whose disturbance is
    /// answered or went off has one line that says so instead of the lines ahead.
    /// </summary>
    /// <param name="stepsDone">The steps done, 0 or more.</param>
    /// <param name="way">The way.</param>
    /// <param name="kind">The kind of the job's disturbance, belonging to the player's own step.</param>
    /// <param name="phase">Its phase.</param>
    /// <returns>The settled line; else, and for a kind without words, the lines of <see cref="Ahead(int, WorkWay)"/>.</returns>
    public static IReadOnlyList<string> Ahead(int stepsDone, WorkWay way, DisturbanceKind kind, DisturbancePhase phase) =>
        AheadCore(Silo.Steps, string.Empty, Disturbances.ForSilo, stepsDone, way, kind, phase);

    /// <summary>The panel's lines for the next step of the lock's repair in a way.</summary>
    /// <param name="stepsDone">The steps done, 0 or more.</param>
    /// <param name="way">The way.</param>
    /// <returns>No line when the lock is mended, one when nothing disturbs the step, two when something does.</returns>
    public static IReadOnlyList<string> RepairAhead(int stepsDone, WorkWay way) =>
        AheadCore(LockRepair.Steps, "repair ", Disturbances.ForLockRepair, stepsDone, way);

    /// <summary>
    /// The panel's lines for the next step of the lock's repair, knowing the job's disturbance, as
    /// <see cref="Ahead(int, WorkWay, DisturbanceKind, DisturbancePhase)"/>.
    /// </summary>
    /// <param name="stepsDone">The steps done, 0 or more.</param>
    /// <param name="way">The way.</param>
    /// <param name="kind">The kind of the job's disturbance, belonging to the player's own step.</param>
    /// <param name="phase">Its phase.</param>
    /// <returns>The settled line; else the lines of <see cref="RepairAhead(int, WorkWay)"/>.</returns>
    public static IReadOnlyList<string> RepairAhead(int stepsDone, WorkWay way, DisturbanceKind kind, DisturbancePhase phase) =>
        AheadCore(LockRepair.Steps, "repair ", Disturbances.ForLockRepair, stepsDone, way, kind, phase);

    /// <summary>The log line for a disturbance of the lock's repair coming or going.</summary>
    /// <param name="playerId">The player's id, 1 or more.</param>
    /// <param name="step">The step counted from 1.</param>
    /// <param name="way">The way.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="change">The change: it came or it is gone.</param>
    /// <returns>The line.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The player is below 1, the kind has no words, or the change is neither came nor gone.</exception>
    public static string RepairLine(int playerId, int step, WorkWay way, DisturbanceKind kind, DisturbanceChange change)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(playerId, 1);
        var head = string.Create(CultureInfo.InvariantCulture, $"disturbance: player {playerId}, repair {step}, {WorkWays.Name(way)}:");
        return change switch
        {
            DisturbanceChange.Came => $"{head} {Comes(kind)}",
            DisturbanceChange.Gone => $"{head} {Name(kind)} is gone",
            _ => throw new ArgumentOutOfRangeException(nameof(change), change, "not a change that is told here"),
        };
    }

    private static IReadOnlyList<string> AheadCore(IReadOnlyList<JobStep> steps, string job, Func<int, WorkWay, Disturbance?> forStep, int stepsDone, WorkWay way)
    {
        if (stepsDone >= steps.Count)
        {
            return [];
        }

        var head = string.Create(CultureInfo.InvariantCulture, $"{job}step {stepsDone + 1}, {WorkWays.Name(way)}:");
        if (forStep(stepsDone, way) is not { } d)
        {
            return [$"{head} nothing disturbs it"];
        }

        var start = d.StartTurn(steps[stepsDone].In(way).Seconds, TurnsPerSecond) / TurnsPerSecond;
        var answer = string.Create(
            CultureInfo.InvariantCulture,
            $"{d.CountdownSeconds} s to answer: {AbilityText.Name(d.Answer)} ({CrateLook.Name(ToolAbilities.ToolOf(d.Answer))}), or {Price(d.Kind, stepsDone + 1)}");
        return
        [
            string.Create(CultureInfo.InvariantCulture, $"{head} {Comes(d.Kind)} at {start} s ({Cause(d.Kind)})"),
            answer,
        ];
    }

    private static IReadOnlyList<string> AheadCore(IReadOnlyList<JobStep> steps, string job, Func<int, WorkWay, Disturbance?> forStep, int stepsDone, WorkWay way, DisturbanceKind kind, DisturbancePhase phase)
    {
        if (stepsDone >= steps.Count
            || kind is not (DisturbanceKind.LockCountdown or DisturbanceKind.CasingBinds)
            || phase is not (DisturbancePhase.Answered or DisturbancePhase.WentOff))
        {
            return AheadCore(steps, job, forStep, stepsDone, way);
        }

        var step = string.Create(CultureInfo.InvariantCulture, $"{job}step {stepsDone + 1}:");
        return phase == DisturbancePhase.Answered
            ? [$"{step} {Name(kind)} was answered"]
            : kind == DisturbanceKind.CasingBinds
                ? [$"{step} the casing bound; nothing more binds it"]
                : [$"{step} the alarm went off; nothing more counts"];
    }

    /// <summary>The whole seconds a countdown has left.</summary>
    /// <param name="endTurn">The turn into the step at which it goes off.</param>
    /// <param name="turnsIntoStep">The turns into the step so far.</param>
    /// <param name="working">Whether the step is being worked now.</param>
    /// <param name="msSince">The milliseconds since the last turn; counted only while working.</param>
    /// <returns>The turns left times 100 ms, less the milliseconds since when working, rounded up, 0 to the countdown.</returns>
    public static int SecondsLeft(int endTurn, int turnsIntoStep, bool working, long msSince)
    {
        var ms = ((long)(endTurn - turnsIntoStep) * MillisecondsPerTurn) - (working ? msSince : 0);
        var seconds = ms > 0 ? (ms + MillisecondsPerSecond - 1) / MillisecondsPerSecond : 0;
        return (int)Math.Min(seconds, Disturbances.CountdownSeconds);
    }

    /// <summary>The line for the disturbance of the step being worked.</summary>
    /// <param name="kind">The kind; none gives no line unless the alarm sounds.</param>
    /// <param name="phase">The phase.</param>
    /// <param name="secondsLeft">The seconds left while counting, or null.</param>
    /// <param name="alarm">Whether the member's alarm sounds.</param>
    /// <returns>The line, or empty.</returns>
    public static string Line(DisturbanceKind kind, DisturbancePhase phase, int? secondsLeft, bool alarm) =>
        Line(kind, phase, secondsLeft, alarm, Silo.Numbers);

    /// <summary>The line for the disturbance of the step being worked, its answer read from given figures.</summary>
    /// <param name="kind">The kind; none gives no line unless the alarm sounds.</param>
    /// <param name="phase">The phase.</param>
    /// <param name="secondsLeft">The seconds left while counting, or null.</param>
    /// <param name="alarm">Whether the member's alarm sounds.</param>
    /// <param name="numbers">The silo's figures.</param>
    /// <returns>The line, or empty.</returns>
    public static string Line(DisturbanceKind kind, DisturbancePhase phase, int? secondsLeft, bool alarm, SiloNumbers numbers)
    {
        var sounds = string.Create(CultureInfo.InvariantCulture, $"the alarm sounds, heard to {AlarmMetres()} m");
        switch (phase)
        {
            case DisturbancePhase.Counting:
                var left = secondsLeft is { } s ? string.Create(CultureInfo.InvariantCulture, $": {s} s") : string.Empty;
                return $"{Comes(kind)}{left} · answer: {AbilityText.Name(Answer(kind, numbers))}";
            case DisturbancePhase.Answered:
                return $"{Name(kind)} answered with {AbilityText.Name(Answer(kind, numbers))}";
            case DisturbancePhase.WentOff when kind == DisturbanceKind.CasingBinds:
                return "the casing bound: the step is done over";
            case DisturbancePhase.WentOff:
                return alarm ? sounds : "the alarm went off";
            default:
                return alarm ? sounds : string.Empty;
        }
    }

    /// <summary>The line for the disturbance of the step being worked, saying where the answering tool is.</summary>
    /// <param name="kind">The kind; none gives no line unless the alarm sounds.</param>
    /// <param name="phase">The phase.</param>
    /// <param name="secondsLeft">The seconds left while counting, or null.</param>
    /// <param name="alarm">Whether the member's alarm sounds.</param>
    /// <param name="where">Where the answering tool is; only a counting line changes with it.</param>
    /// <returns>The line, or empty.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The kind has no words while counting.</exception>
    public static string Line(DisturbanceKind kind, DisturbancePhase phase, int? secondsLeft, bool alarm, ToolWhere where)
    {
        if (phase != DisturbancePhase.Counting || where == ToolWhere.InHand)
        {
            return Line(kind, phase, secondsLeft, alarm, Silo.Numbers);
        }

        var tool = CrateLook.Name(ToolAbilities.ToolOf(Answer(kind, Silo.Numbers)));
        var left = secondsLeft is { } s ? string.Create(CultureInfo.InvariantCulture, $": {s} s") : string.Empty;
        var words = where switch
        {
            ToolWhere.Packed => $"H for the {tool}",
            ToolWhere.ComingToHand => $"swapping to the {tool}",
            ToolWhere.NotPacked => $"the {tool} is not packed",
            _ => throw new ArgumentOutOfRangeException(nameof(where), where, "where is not a place of a tool."),
        };
        return $"{Comes(kind)}{left} · {words}";
    }

    /// <summary>What to add to a missed answer about the tool that was not in hand.</summary>
    /// <param name="where">Where the tool was.</param>
    /// <param name="tool">The kind of the answering tool.</param>
    /// <returns>"; the cutting torch was not packed" and the like; empty when it was in hand.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="where"/> is not a place of a tool.</exception>
    public static string Missing(ToolWhere where, ThingKind tool)
    {
        var name = CrateLook.Name(tool);
        return where switch
        {
            ToolWhere.NotPacked => $"; the {name} was not packed",
            ToolWhere.Packed => $"; the {name} was in the backpack",
            ToolWhere.ComingToHand => $"; the {name} was still coming to hand",
            ToolWhere.InHand => string.Empty,
            _ => throw new ArgumentOutOfRangeException(nameof(where), where, "where is not a place of a tool."),
        };
    }

    /// <summary>The ability that answers a kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="numbers">The silo's figures; their row of the kind, else the kind's row of the whole table.</param>
    /// <returns>The answer of the row; a kind the figures drop still has its own answer.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is none or not a kind.</exception>
    public static ToolAbility Answer(DisturbanceKind kind, SiloNumbers numbers)
    {
        ArgumentNullException.ThrowIfNull(numbers);
        return (Disturbances.Of(numbers).FirstOrDefault(d => d.Kind == kind)
                ?? Disturbances.Of(WholeTable).FirstOrDefault(d => d.Kind == kind))?.Answer
            ?? throw NoWords(kind);
    }

    private static long AlarmMetres() => Sensing.ReachCm(Disturbances.AlarmSound, 100) / CentimetresPerMetre;

    private static ArgumentOutOfRangeException NoWords(DisturbanceKind kind) =>
        new(nameof(kind), kind, "disturbance has no words.");
}
