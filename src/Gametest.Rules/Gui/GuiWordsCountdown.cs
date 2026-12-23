using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;

namespace Gametest.Rules.Gui;

/// <summary>
/// The words while something counts down. The danger is the headline, the cause is under it, and the way out stands beside
/// its key. The countdown runs in the work's own time: letting go stops both, and only the answer or the quiet way ends it.
/// That it stops is promised only to one who is alone: with a comrade there the server gives them the step if they hold for it.
/// </summary>
public static partial class GuiWords
{
    /// <summary>No one works, and it stands still.</summary>
    public const string Paused = "paused";

    /// <summary>The tool cannot be out before 0, once it is known.</summary>
    public const string TooLate = "too late";

    /// <summary>"Alarm in 8 s", or "Alarm soon" for a comrade's, whose time no one is told.</summary>
    public static string Danger(Countdown countdown) => (countdown.Kind, countdown.SecondsLeft) switch
    {
        (DisturbanceKind.CasingBinds, { } left) => "Cut lost in " + Seconds(left),
        (DisturbanceKind.CasingBinds, null) => "Cut lost soon",
        (_, { } left) => "Alarm in " + Seconds(left),
        _ => "Alarm soon",
    };

    /// <summary>How far off the alarm is heard, "1000 m"; empty for what no one hears.</summary>
    public static string DangerReach(DisturbanceKind kind, ChannelPercents conditions) =>
        kind == DisturbanceKind.LockCountdown ? Text($"{AlarmMetres(conditions)} m") : string.Empty;

    /// <summary>The same in whole words: "heard 1000 m away".</summary>
    public static string DangerReachFull(DisturbanceKind kind, ChannelPercents conditions) =>
        kind == DisturbanceKind.LockCountdown ? $"heard {DangerReach(kind, conditions)} away" : string.Empty;

    /// <summary>Whose step it is, when it is a comrade's.</summary>
    public static string ComradesStep(DisturbanceKind kind) =>
        kind == DisturbanceKind.CasingBinds ? "your comrade's cut is jammed" : "your comrade's lock";

    /// <summary>"tool in 3 s".</summary>
    public static string ToolIn(ThingKind tool, int seconds) => (tool == ThingKind.Torch ? "torch in " : "tool in ") + Seconds(seconds);

    /// <summary>"hands busy, 3 s".</summary>
    public static string HandsBusyFor(int seconds) => "hands busy, " + Seconds(seconds);

    /// <summary>"taking out the breaching tool, 3 s".</summary>
    public static string MovingFor(Coming coming)
    {
        ArgumentNullException.ThrowIfNull(coming);
        return Lower(Moving(coming)) + ", " + Seconds(coming.SecondsLeft);
    }

    /// <summary>"no time for the breaching tool".</summary>
    public static string TooLateFull(ThingKind tool) => $"no time for the {CrateLook.Name(tool)}";

    /// <summary>What the quiet way does: it has no disturbance.</summary>
    public static string QuietEnds(DisturbanceKind kind) => kind == DisturbanceKind.CasingBinds ? "Quiet frees it" : "Quiet stops it";

    /// <summary>The same with how it is done.</summary>
    public static string QuietEndsFull(DisturbanceKind kind) => kind == DisturbanceKind.CasingBinds ? "Roll down to quiet: it comes free" : "Roll down to quiet: it stops";

    /// <summary>What there is to know with the answer in hand.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="run">Whether it runs now, and who works.</param>
    /// <param name="near">Whether a comrade is at the silo.</param>
    public static string CountdownWhy(DisturbanceKind kind, CountdownRun run, bool near) => Join(
        kind != DisturbanceKind.CasingBinds ? string.Empty
            : run == CountdownRun.OtherWorks ? "At 0 the step starts over."
            : "It is jammed: at 0 the step starts over.",
        run == CountdownRun.YouWork && !near ? "It runs while you hold [E]. Let go, and it waits." : Holds(run, near));

    /// <summary>The same with the tool in the bag: the key takes it out, and then answers. No one needs to let go for it.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="run">Whether it runs now, and who works.</param>
    /// <param name="near">Whether a comrade is at the silo.</param>
    /// <param name="swaps">Whether another tool leaves the hand for it, which holds the work and its countdown.</param>
    /// <param name="key">The key.</param>
    public static string CountdownPackedWhy(DisturbanceKind kind, CountdownRun run, bool near, bool swaps, string key) => Join(
        Jammed(kind, run),
        run == CountdownRun.OtherWorks ? string.Empty : Holds(run, near),
        swaps && !near && run == CountdownRun.YouWork ? "It waits while you swap." : string.Empty,
        $"Then press [{key}] again.");

    /// <summary>What a countdown does while something is moved.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="run">Whether it runs now, and who works.</param>
    /// <param name="near">Whether a comrade is at the silo.</param>
    /// <param name="swaps">Whether it is a swap.</param>
    /// <param name="key">The key that answers once the move is done, or null when the move does not bring the answer.</param>
    public static string CountdownMovingWhy(DisturbanceKind kind, CountdownRun run, bool near, bool swaps, string? key) => Join(
        Jammed(kind, run),
        run == CountdownRun.OtherWorks ? string.Empty : Holds(run, near),
        swaps && !near && run == CountdownRun.YouWork ? "It waits while you swap." : string.Empty,
        key is null ? "Your hands are free after that." : $"Then press [{key}].");

    /// <summary>What helps when the answer is not to be had: quiet work has no disturbance.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="run">Whether it runs now, and who works; only the one who works chooses the way.</param>
    /// <param name="near">Whether a comrade is at the silo, who can answer if they have the tool.</param>
    public static string CountdownNoAnswerWhy(DisturbanceKind kind, CountdownRun run, bool near) => run == CountdownRun.OtherWorks
        ? "You cannot stop it. Warn your comrade."
        : Join(
            Jammed(kind, run),
            near ? "A comrade with the tool can stop it." : kind == DisturbanceKind.CasingBinds ? "Quiet work never jams." : "Quiet work sets off no alarm.");

    private static string Jammed(DisturbanceKind kind, CountdownRun run) =>
        kind == DisturbanceKind.CasingBinds && run != CountdownRun.OtherWorks ? "It is jammed." : string.Empty;

    // What the hold on E means for the step.
    private static string Holds(CountdownRun run, bool near) => (run, near) switch
    {
        (CountdownRun.OtherWorks, _) => "You can do it from here.",
        (CountdownRun.YouWork, true) => "Keep holding [E], or you can lose the step.",
        (CountdownRun.YouWork, false) => "Keep holding [E].",
        (_, true) => "It waits, unless your comrade takes your step.",
        _ => "It waits until you work again.",
    };
}
