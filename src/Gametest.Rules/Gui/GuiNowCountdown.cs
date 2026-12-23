using System.Globalization;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>
/// What is on the screen while something counts down. The danger comes first, with its seconds; under it the cause, and
/// then the way out with the key to press now: the ability that answers, the tool that has it, or the wheel to the quiet
/// way. No way out asks the player to let go of E: with a comrade at the silo the server can give them the step.
/// </summary>
public static partial class GuiNow
{
    /// <summary>The wheel, where it stands as a key does.</summary>
    public const string WheelKey = "Wheel";

    // The most facts under a title.
    private const int FactsAtMost = 2;

    private static Draft OfCountdown(GuiState state, Countdown countdown)
    {
        var answer = DisturbanceText.Answer(countdown.Kind, Silo.Numbers);
        var tool = ToolAbilities.ToolOf(answer);
        var key = (ToolAbilities.Of(tool).ToList().IndexOf(answer) + 1).ToString(CultureInfo.InvariantCulture);
        var (run, near, where) = (RunOf(state, countdown), state.Silo?.Party?.Near ?? false, WhereIs(state, tool));

        // A tool on its way out of the hand can still be used; any other move keeps the hands from taking one out.
        if (where == ToolWhere.InHand)
        {
            return Counts(state, countdown, new(key, GuiWords.AbilityName(answer)), null, GuiWords.CountdownWhy(countdown.Kind, run, near));
        }

        if (state.Coming is { } coming && InTime(countdown, run, coming.Swaps, coming.SecondsLeft))
        {
            var isIt = where == ToolWhere.ComingToHand;
            return Counts(
                state,
                countdown,
                null,
                (isIt ? GuiWords.ToolIn(tool, coming.SecondsLeft) : GuiWords.HandsBusyFor(coming.SecondsLeft), GuiWords.MovingFor(coming)),
                GuiWords.CountdownMovingWhy(countdown.Kind, run, near, coming.Swaps, isIt ? key : null));
        }

        var takes = SecondsTo(state, GearPlace.Tool);
        var swaps = state.Carried.Any(c => c.Place == GearPlace.Tool);
        if (state.Coming is null && where == ToolWhere.Packed && CanTakeOut(state, tool) && InTime(countdown, run, swaps, takes))
        {
            return Counts(
                state,
                countdown,
                new(key, GuiWords.TakeOutIn(tool, run == CountdownRun.YouWork ? takes : null), $"{GuiWords.TakeOut(tool)}, {GuiWords.Takes(takes)}", GuiDo.TakeOut),
                null,
                GuiWords.CountdownPackedWhy(countdown.Kind, run, near, swaps, key));
        }

        return OfNoAnswer(state, countdown, tool, where);
    }

    // Without the answer only the quiet way ends it, and only the one whose step it is can choose the way.
    private static Draft OfNoAnswer(GuiState state, Countdown countdown, ThingKind tool, ToolWhere where)
    {
        var (run, near) = (RunOf(state, countdown), state.Silo?.Party?.Near ?? false);
        (string Known, string Full) lacks = where switch
        {
            ToolWhere.NotPacked => (GuiWords.Without(tool), GuiWords.NotPacked(tool)),
            _ when CanTakeOut(state, tool) => (GuiWords.TooLate, GuiWords.TooLateFull(tool)),
            _ => (GuiWords.CannotSwap, GuiWords.CannotSwapFull),
        };
        var quiet = run != CountdownRun.OtherWorks && MayWork(state.Silo) ? new WayOut(WheelKey, GuiWords.QuietEnds(countdown.Kind), GuiWords.QuietEndsFull(countdown.Kind)) : null;
        return Counts(state, countdown, quiet, lacks, GuiWords.CountdownNoAnswerWhy(countdown.Kind, run, near));
    }

    private static Draft Counts(GuiState state, Countdown countdown, WayOut? wayOut, (string Known, string Full)? cause, string why)
    {
        var way = RunOf(state, countdown) != CountdownRun.OtherWorks && MayWork(state.Silo) ? state.Silo!.Way : (WorkWay?)null;
        var item = new GuiItem(
            GuiKind.Countdown,
            GuiPlace.BottomMiddle,
            wayOut?.Key ?? string.Empty,
            GuiWords.Danger(countdown),
            FactsOf(state, countdown, cause?.Known, way is { } w ? WorkWays.Name(w) : null),
            why,
            ShareOf(countdown))
        {
            Reach = GuiWords.DangerReach(countdown.Kind, state.Conditions),
            Action = wayOut?.Known ?? string.Empty,
            KeyDoes = wayOut?.Does ?? GuiDo.None,
            Does = DoesWhileCounting(state, countdown),
            HasWays = way is not null,
        };
        return new(InFewWords(item), item with
        {
            Facts = FactsOf(state, countdown, cause?.Full, way is { } full ? GuiWords.WayFull(full) : null),
            Reach = GuiWords.DangerReachFull(countdown.Kind, state.Conditions),
            Action = wayOut?.Full ?? item.Action,
        });
    }

    // Whose it is, that it waits, what stands in the way of ending it, and the way chosen: the first of them.
    private static IReadOnlyList<string> FactsOf(GuiState state, Countdown countdown, string? cause, string? way) => RunOf(state, countdown) switch
    {
        CountdownRun.OtherWorks => AtMost(GuiWords.ComradesStep(countdown.Kind), cause, way),
        CountdownRun.Waits => AtMost(GuiWords.Paused, cause, way),
        _ => AtMost(cause, way),
    };

    // The last facts go when there is no room for them on what is known.
    private static GuiItem InFewWords(GuiItem item)
    {
        while (item with { Why = null } is { Words: > CardWordsKnownAtMost, Facts.Count: > 0 })
        {
            item = item with { Facts = [.. item.Facts.SkipLast(1)] };
        }

        return item;
    }

    private static IReadOnlyList<string> AtMost(params string?[] facts) => [.. Said(facts).Take(FactsAtMost)];

    // E goes on with the player's own step, or takes the tool out for one who has let go. It never takes a step over
    // while it counts, since the screen does not say so then.
    private static GuiDo DoesWhileCounting(GuiState state, Countdown countdown)
    {
        var tool = ToolAbilities.ToolOf(DisturbanceText.Answer(countdown.Kind, Silo.Numbers));
        var canTake = state.Coming is null && WhereIs(state, tool) == ToolWhere.Packed && CanTakeOut(state, tool);
        return canTake && state.Silo is not { Working: true } ? GuiDo.TakeOut
            : DoesHeld(state.Silo) is var does && does == GuiDo.TakeOver ? GuiDo.Wait
            : does;
    }

    private static CountdownRun RunOf(GuiState state, Countdown countdown) =>
        countdown.Comrades || state.Silo is { Pause: JobPause.OtherHand } ? CountdownRun.OtherWorks
        : state.Silo is { Working: false } ? CountdownRun.Waits
        : CountdownRun.YouWork;

    // Whether hands that are busy for so long are free before it reaches 0. A swap holds it, and so does not working.
    private static bool InTime(Countdown countdown, CountdownRun run, bool swaps, int seconds) =>
        run != CountdownRun.YouWork || swaps || countdown.SecondsLeft is not { } left || left > seconds;

    private static float? ShareOf(Countdown countdown) => countdown.SecondsLeft is { } left
        ? Math.Clamp((float)left / Disturbances.Of(Silo.Numbers).First(d => d.Kind == countdown.Kind).CountdownSeconds, 0f, 1f)
        : null;

    // What ends a countdown: a key, and what it does in few words and in whole ones.
    private sealed record WayOut(string Key, string Known, string? Full = null, GuiDo Does = GuiDo.None);
}
