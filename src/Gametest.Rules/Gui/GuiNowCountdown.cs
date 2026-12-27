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

    // What counts and is to be told of. One that a comrade has left stands still for as long as nobody touches it: who can
    // neither answer nor take it over has their own work told instead.
    private static Countdown? CountdownOf(GuiState state) =>
        state.Countdown is { Kind: DisturbanceKind.LockCountdown or DisturbanceKind.CasingBinds } known && !IsNoneOfTheirs(state, known) ? known : null;

    private static bool IsNoneOfTheirs(GuiState state, Countdown countdown)
    {
        var tool = ToolAbilities.ToolOf(DisturbanceText.Answer(countdown.Kind, Silo.Numbers));
        return MayWork(state.Silo) && RunOf(state, countdown) == CountdownRun.Left && !CanTakeOver(state)
            && (WhereIs(state, tool) == ToolWhere.NotPacked || (WhereIs(state, tool) == ToolWhere.Packed && !CanTakeOut(state, tool)));
    }

    private static Draft OfCountdown(GuiState state, Countdown countdown)
    {
        var answer = DisturbanceText.Answer(countdown.Kind, Silo.Numbers);
        var (tool, run) = (ToolAbilities.ToolOf(answer), RunOf(state, countdown));
        var key = (ToolAbilities.Of(tool).ToList().IndexOf(answer) + 1).ToString(CultureInfo.InvariantCulture);
        var where = WhereIs(state, tool);

        // A tool on its way out of the hand can still be used; any other move keeps the hands from taking one out.
        return state switch
        {
            { Silo.Pause: JobPause.OutOfReach } => OfTooFar(state, countdown, run, where),
            _ when where == ToolWhere.InHand => Counts(state, countdown, new(key, GuiWords.AbilityName(answer)), null, WhyIn(run, state, true, GuiWords.CountdownWhy(countdown.Kind, run, IsNear(state)))),
            { Coming: { } coming } when InTime(countdown, run, coming.Swaps ? 0 : coming.SecondsLeft) => OfHandsMoving(state, countdown, tool, key, coming),
            { Coming: null } when where == ToolWhere.Packed && HasTimeToTakeOut(state, countdown, tool) => OfPacked(state, countdown, tool, key),
            _ => run == CountdownRun.Left ? OfLeft(state, countdown) : OfNoAnswer(state, countdown, tool, where),
        };
    }

    private static Draft OfHandsMoving(GuiState state, Countdown countdown, ThingKind tool, string key, Coming coming)
    {
        var (run, isIt) = (RunOf(state, countdown), WhereIs(state, tool) == ToolWhere.ComingToHand);
        return Counts(
            state,
            countdown,
            null,
            (isIt ? GuiWords.ToolIn(tool, coming.SecondsLeft) : GuiWords.HandsBusyFor(coming.SecondsLeft), GuiWords.MovingFor(coming)),
            WhyIn(run, state, isIt, GuiWords.CountdownMovingWhy(countdown.Kind, run, IsNear(state), coming.Swaps, isIt ? key : null)));
    }

    private static Draft OfPacked(GuiState state, Countdown countdown, ThingKind tool, string key)
    {
        var (run, takes) = (RunOf(state, countdown), SecondsTo(state, GearPlace.Tool));
        return Counts(
            state,
            countdown,
            new(key, GuiWords.TakeOutIn(tool, Runs(run) ? takes : null), $"{GuiWords.TakeOut(tool)}, {GuiWords.Takes(takes)}", GuiDo.TakeOut),
            null,
            WhyIn(run, state, true, GuiWords.CountdownPackedWhy(countdown.Kind, run, IsNear(state), Swaps(state), key)));
    }

    // A swap holds the work and its countdown, and an empty hand takes the tool while both go on.
    private static bool HasTimeToTakeOut(GuiState state, Countdown countdown, ThingKind tool) =>
        CanTakeOut(state, tool) && InTime(countdown, RunOf(state, countdown), (Swaps(state) ? 0 : SecondsTo(state, GearPlace.Tool)) + SecondsToPress);

    private static bool Swaps(GuiState state) => state.Carried.Any(c => c.Place == GearPlace.Tool);

    private static bool IsNear(GuiState state) => state.Silo?.Party?.Near ?? false;

    // A step that is left has words of its own, whether the player has what answers it or not.
    private static string WhyIn(CountdownRun run, GuiState state, bool answered, string why) =>
        run == CountdownRun.Left ? GuiWords.CountdownLeftWhy(CanTakeOver(state), answered) : why;

    // The server hears no answer from here. One who could do nothing there either is not sent there.
    private static Draft OfTooFar(GuiState state, Countdown countdown, CountdownRun run, ToolWhere where) =>
        run == CountdownRun.OtherWorks && where == ToolWhere.NotPacked
            ? Counts(state, countdown, null, null, GuiWords.CountdownNoAnswerWhy(countdown.Kind, run, near: true, late: false))
            : Counts(state, countdown, null, (GuiWords.StepCloser, GuiWords.StepCloser), GuiWords.StepCloserWhy);

    // Nobody works the step and the player has no answer: at hand, it is there to take, with a new press.
    private static Draft OfLeft(GuiState state, Countdown countdown)
    {
        var mine = CanTakeOver(state);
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
        var run = RunOf(state, countdown);
        var way = state.BagOpen && wayOut is { Key: WheelKey or DoKey } ? new("B", GuiWords.CloseBag, run == CountdownRun.Left ? null : GuiWords.CloseBagFull(countdown.Kind)) : wayOut ?? new(string.Empty, string.Empty);
        return new(
            InFewWords(Counting(state, countdown, way, cause?.Known, full: false) with { Why = null }, CardWordsKnownAtMost) with { Why = why },
            InFewWords(Counting(state, countdown, way, cause?.Full, full: true) with { Why = why }, CardWordsNewAtMost));
    }

    // The countdown in few words or in whole ones. In the open bag the wheel and E are the bag's.
    private static GuiItem Counting(GuiState state, Countdown countdown, WayOut wayOut, string? cause, bool full)
    {
        var (run, takesOver) = (RunOf(state, countdown), wayOut.Key == DoKey);
        var way = IsOwn(run) && MayWork(state.Silo) ? state.Silo!.Way : (WorkWay?)null;
        var chosen = way is { } w ? full ? GuiWords.WayFull(w) : WorkWays.Name(w) : null;
        return new GuiItem(
            GuiKind.Countdown, GuiPlace.BottomMiddle, wayOut.Key, GuiWords.Danger(countdown, run), FactsOf(state, countdown, takesOver, cause, chosen), null, ShareOf(countdown))
        {
            Reach = run == CountdownRun.Left ? string.Empty
                : full ? GuiWords.DangerReachFull(countdown.Kind, state.Conditions)
                : GuiWords.DangerReach(countdown.Kind, state.Conditions),
            Action = (full ? wayOut.Full : null) ?? wayOut.Known,
            Hold = wayOut.Hold,
            KeyDoes = wayOut.Does,
            Does = DoesWhileCounting(state, countdown),
            Aside = OrTakeOver(state, run, takesOver),
            HasWays = way is not null && !state.BagOpen,
        };
    }

    // Under a key that loses nothing: that E takes the step over.
    private static string OrTakeOver(GuiState state, CountdownRun run, bool isTheKey) =>
        run == CountdownRun.Left && !isTheKey && !state.BagOpen && CanTakeOver(state) ? GuiWords.OrTakeOver(MustLetGo(state, GuiDo.TakeOver)) : string.Empty;

    // Whose it is, that it waits, what stands in the way of ending it, and the way chosen: the first of them.
    private static IReadOnlyList<string> FactsOf(GuiState state, Countdown countdown, bool takesOver, string? cause, string? way) => RunOf(state, countdown) switch
    {
        CountdownRun.OtherWorks => AtMost(GuiWords.ComradesStep(countdown.Kind), cause, way),
        CountdownRun.Left when !CanTakeOver(state) => AtMost(GuiWords.ComradesStep(countdown.Kind), cause),
        CountdownRun.Left => AtMost(takesOver ? GuiWords.StartsOver : cause, state.Silo?.Party is { InReach: true } ? GuiWords.ComradeLetGo : GuiWords.NobodyIsAtIt),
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

    private static bool CanTakeOver(GuiState state) => DoesHeld(state.Silo) == GuiDo.TakeOver && ReadyIn(state) is null;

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
