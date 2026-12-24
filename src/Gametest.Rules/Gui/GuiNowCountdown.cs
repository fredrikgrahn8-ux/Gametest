using System.Globalization;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>
/// What is on the screen while something counts down. The danger comes first, with its seconds; under it the cause, and
/// then the way out with the key to press now: the ability that answers, the tool that has it, or the wheel to the quiet
/// way. No way out asks the player to let go of E while a comrade is at the silo, who could take the step. A countdown in a
/// step that a comrade has left stands still, and there E can take the step over, which is said with what it costs.
/// </summary>
public static partial class GuiNow
{
    /// <summary>The wheel, where it stands as a key does.</summary>
    public const string WheelKey = "Wheel";

    // A person sees that the tool is there, and presses.
    private const int SecondsToPress = 1;

    // The most facts under a title.
    private const int FactsAtMost = 2;

    private static Draft OfCountdown(GuiState state, Countdown countdown)
    {
        var answer = DisturbanceText.Answer(countdown.Kind, Silo.Numbers);
        var tool = ToolAbilities.ToolOf(answer);
        var key = (ToolAbilities.Of(tool).ToList().IndexOf(answer) + 1).ToString(CultureInfo.InvariantCulture);
        var (run, near, where) = (RunOf(state, countdown), state.Silo?.Party?.Near ?? false, WhereIs(state, tool));
        var takes = SecondsTo(state, GearPlace.Tool);
        var swaps = state.Carried.Any(c => c.Place == GearPlace.Tool);
        if (state.Silo is { Pause: JobPause.OutOfReach })
        {
            return OfTooFar(state, countdown, run, where);
        }

        // A tool on its way out of the hand can still be used; any other move keeps the hands from taking one out.
        if (where == ToolWhere.InHand)
        {
            return Counts(state, countdown, new(key, GuiWords.AbilityName(answer)), null, WhyIn(run, state, true, GuiWords.CountdownWhy(countdown.Kind, run, near)));
        }

        if (state.Coming is { } coming && InTime(countdown, run, coming.Swaps ? 0 : coming.SecondsLeft))
        {
            var isIt = where == ToolWhere.ComingToHand;
            return Counts(
                state,
                countdown,
                null,
                (isIt ? GuiWords.ToolIn(tool, coming.SecondsLeft) : GuiWords.HandsBusyFor(coming.SecondsLeft), GuiWords.MovingFor(coming)),
                WhyIn(run, state, isIt, GuiWords.CountdownMovingWhy(countdown.Kind, run, near, coming.Swaps, isIt ? key : null)));
        }

        // A swap holds the work and its countdown, and an empty hand takes the tool while both go on.
        if (state.Coming is null && where == ToolWhere.Packed && CanTakeOut(state, tool) && InTime(countdown, run, (swaps ? 0 : takes) + SecondsToPress))
        {
            return Counts(
                state,
                countdown,
                new(key, GuiWords.TakeOutIn(tool, Runs(run) ? takes : null), $"{GuiWords.TakeOut(tool)}, {GuiWords.Takes(takes)}", GuiDo.TakeOut),
                null,
                WhyIn(run, state, true, GuiWords.CountdownPackedWhy(countdown.Kind, run, near, swaps, key)));
        }

        return run == CountdownRun.Left ? OfLeft(state, countdown) : OfNoAnswer(state, countdown, tool, where);
    }

    // A step that is left has words of its own, whether the player has what answers it or not.
    private static string WhyIn(CountdownRun run, GuiState state, bool answered, string why) =>
        run == CountdownRun.Left ? GuiWords.CountdownLeftWhy(CanTakeOver(state.Silo), answered) : why;

    // The server hears no answer from here. One who could do nothing there either is not sent there.
    private static Draft OfTooFar(GuiState state, Countdown countdown, CountdownRun run, ToolWhere where) =>
        run == CountdownRun.OtherWorks && where == ToolWhere.NotPacked
            ? Counts(state, countdown, null, null, GuiWords.CountdownNoAnswerWhy(countdown.Kind, run, near: true, late: false))
            : Counts(state, countdown, null, (GuiWords.StepCloser, GuiWords.StepCloser), GuiWords.StepCloserWhy);

    // Nobody works the step and the player has no answer: at hand, it is there to take, with a new press.
    private static Draft OfLeft(GuiState state, Countdown countdown)
    {
        var mine = CanTakeOver(state.Silo);
        return Counts(state, countdown, mine ? new(DoKey, GuiWords.TakeOver, Hold: true) : null, null, GuiWords.CountdownLeftWhy(mine, kept: false));
    }

    // Without the answer only the quiet way ends it, and only the one whose step it is can choose the way.
    private static Draft OfNoAnswer(GuiState state, Countdown countdown, ThingKind tool, ToolWhere where)
    {
        var (run, near, room) = (RunOf(state, countdown), state.Silo?.Party?.Near ?? false, where != ToolWhere.NotPacked && CanTakeOut(state, tool));
        (string Known, string Full) lacks = where == ToolWhere.NotPacked ? (GuiWords.Without(tool), GuiWords.NotPacked(tool))
            : room ? (GuiWords.TooLate, GuiWords.TooLateFull(tool))
            : (GuiWords.CannotSwap, GuiWords.CannotSwapFull);
        var quiet = IsOwn(run) && MayWork(state.Silo) ? new WayOut(WheelKey, GuiWords.QuietEnds(countdown.Kind), GuiWords.QuietEndsFull(countdown.Kind)) : null;
        return Counts(state, countdown, quiet, lacks, GuiWords.CountdownNoAnswerWhy(countdown.Kind, run, near, late: room));
    }

    private static Draft Counts(GuiState state, Countdown countdown, WayOut? wayOut, (string Known, string Full)? cause, string why)
    {
        // In the open bag the wheel and E are the bag's.
        var run = RunOf(state, countdown);
        wayOut = state.BagOpen && wayOut is { Key: WheelKey or DoKey } ? new("B", GuiWords.CloseBag, run == CountdownRun.Left ? null : GuiWords.CloseBagFull(countdown.Kind)) : wayOut;
        var takesOver = wayOut?.Key == DoKey;
        var way = IsOwn(run) && MayWork(state.Silo) ? state.Silo!.Way : (WorkWay?)null;
        var item = new GuiItem(
            GuiKind.Countdown,
            GuiPlace.BottomMiddle,
            wayOut?.Key ?? string.Empty,
            GuiWords.Danger(countdown, run),
            FactsOf(state, countdown, takesOver, cause?.Known, way is { } w ? WorkWays.Name(w) : null),
            why,
            ShareOf(countdown))
        {
            Reach = run == CountdownRun.Left ? string.Empty : GuiWords.DangerReach(countdown.Kind, state.Conditions),
            Action = wayOut?.Known ?? string.Empty,
            Hold = wayOut?.Hold ?? false,
            KeyDoes = wayOut?.Does ?? GuiDo.None,
            Does = DoesWhileCounting(state, countdown),
            Aside = run == CountdownRun.Left && !takesOver && !state.BagOpen && CanTakeOver(state.Silo) ? GuiWords.OrTakeOver(MustLetGo(state.E, GuiDo.TakeOver)) : string.Empty,
            HasWays = way is not null && !state.BagOpen,
        };
        var whole = item with
        {
            Facts = FactsOf(state, countdown, takesOver, cause?.Full, way is { } full ? GuiWords.WayFull(full) : null),
            Reach = run == CountdownRun.Left ? string.Empty : GuiWords.DangerReachFull(countdown.Kind, state.Conditions),
            Action = wayOut?.Full ?? item.Action,
        };
        return new(InFewWords(item with { Why = null }, CardWordsKnownAtMost) with { Why = why }, InFewWords(whole, CardWordsNewAtMost));
    }

    // Whose it is, that it waits, what stands in the way of ending it, and the way chosen: the first of them.
    private static IReadOnlyList<string> FactsOf(GuiState state, Countdown countdown, bool takesOver, string? cause, string? way) => RunOf(state, countdown) switch
    {
        CountdownRun.OtherWorks => AtMost(GuiWords.ComradesStep(countdown.Kind), cause, way),
        CountdownRun.Left when !CanTakeOver(state.Silo) => AtMost(GuiWords.ComradesStep(countdown.Kind), cause),
        CountdownRun.Left => AtMost(takesOver ? GuiWords.StartsOver : cause, GuiWords.NobodyIsAtIt),
        CountdownRun.Waits => AtMost(GuiWords.Paused, cause, way),
        _ => AtMost(cause, way),
    };

    // The last facts go when there is no room for them.
    private static GuiItem InFewWords(GuiItem item, int atMost)
    {
        while (item.Words > atMost && item.Facts.Count > 0)
        {
            item = item with { Facts = [.. item.Facts.SkipLast(1)] };
        }

        return item;
    }

    private static IReadOnlyList<string> AtMost(params string?[] facts) => [.. Said(facts).Take(FactsAtMost)];

    // E goes on with the player's own step, or takes the tool out for one who has let go. It takes a comrade's over only
    // when they have left it, since only then does the screen say so.
    private static GuiDo DoesWhileCounting(GuiState state, Countdown countdown)
    {
        var tool = ToolAbilities.ToolOf(DisturbanceText.Answer(countdown.Kind, Silo.Numbers));
        var canTake = state.Coming is null && WhereIs(state, tool) == ToolWhere.Packed && CanTakeOut(state, tool);
        var does = DoesHeld(state.Silo);
        return state.Silo is { Pause: JobPause.OutOfReach } ? GuiDo.None
            : does == GuiDo.TakeOver && RunOf(state, countdown) == CountdownRun.Left ? GuiDo.TakeOver
            : canTake && state.Silo is not { Working: true } ? GuiDo.TakeOut
            : does == GuiDo.TakeOver ? GuiDo.Wait
            : does;
    }

    private static CountdownRun RunOf(GuiState state, Countdown countdown) => state switch
    {
        _ when countdown.Comrades || state.Silo is { Pause: JobPause.OtherHand } => IsLeft(state.Silo, countdown.Kind) ? CountdownRun.Left : CountdownRun.OtherWorks,
        { Silo: { Working: false } } => CountdownRun.Waits,
        { Silo.HeldForYou: true } or { KeysElsewhere: true } => CountdownRun.WindowWorks,
        _ => CountdownRun.YouWork,
    };

    // Whether nobody is at the step that counts, as the server tells who is where; an older one does not.
    private static bool IsLeft(SiloHere? silo, DisturbanceKind kind) =>
        silo is { Party: { } party, Pause: not JobPause.OtherHand } && !Has(party.ComradesSteps, StepOf(silo, kind));

    // A repair has one step at a time; the silo's two kinds have a step each.
    private static int StepOf(SiloHere silo, DisturbanceKind kind) => silo.Job == JobKind.Repair
        ? silo.StepsDone
        : Enumerable.Range(0, Silo.Steps.Count).First(i => Disturbances.ForSilo(i, WorkWay.Fast)?.Kind == kind);

    private static bool CanTakeOver(SiloHere? silo) => DoesHeld(silo) == GuiDo.TakeOver;

    private static bool IsOwn(CountdownRun run) => run is not (CountdownRun.OtherWorks or CountdownRun.Left);

    private static bool Runs(CountdownRun run) => run is CountdownRun.YouWork or CountdownRun.WindowWorks;

    // Whether there is so much time before it reaches 0; what stands still has all there is.
    private static bool InTime(Countdown countdown, CountdownRun run, int seconds) =>
        !Runs(run) || seconds == 0 || countdown.SecondsLeft is not { } left || left > seconds;

    private static float? ShareOf(Countdown countdown) => countdown.SecondsLeft is { } left
        ? Math.Clamp((float)left / Disturbances.Of(Silo.Numbers).First(d => d.Kind == countdown.Kind).CountdownSeconds, 0f, 1f)
        : null;

    // What ends a countdown: a key, and what it does in few words and in whole ones.
    private sealed record WayOut(string Key, string Known, string? Full = null, GuiDo Does = GuiDo.None, bool Hold = false);
}
