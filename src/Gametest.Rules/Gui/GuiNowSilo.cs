using System.Globalization;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>What is on the screen at the silo: the step at hand, its countdown, and who does which step.</summary>
public static partial class GuiNow
{
    private static Draft OfCountdown(GuiState state, Countdown countdown)
    {
        var kind = countdown.Kind;
        var answer = DisturbanceText.Answer(kind, Silo.Numbers);
        var tool = ToolAbilities.ToolOf(answer);
        var key = (ToolAbilities.Of(tool).ToList().IndexOf(answer) + 1).ToString(CultureInfo.InvariantCulture);
        var run = RunOf(state, countdown);
        Draft Say(string press, string title, string why, params string[] facts) => new(new(
            GuiKind.Countdown, GuiPlace.BottomMiddle, press, title, [LeftOf(countdown), .. facts], why, ShareOf(countdown))
        {
            // One who let go to look goes on with E while it counts, and the wheel to quiet ends it.
            Does = press == DoKey ? GuiDo.TakeOut : DoesHeld(state.Silo),
            HasWays = MayWork(state.Silo),
        });

        var where = WhereIs(state, tool);

        // A tool on its way out of the hand can still be used; any other move keeps the hands from taking one out.
        if (where == ToolWhere.InHand)
        {
            return Say(key, AbilityText.Name(answer), countdown.Comrades ? GuiWords.ComradesCountdownWhy(kind, key) : GuiWords.CountdownWhy(kind, key, run));
        }

        if (state.Coming is { } coming)
        {
            var then = where == ToolWhere.ComingToHand ? key : null;
            return Say(
                string.Empty, GuiWords.Moving(coming), GuiWords.CountdownMovingWhy(kind, coming.Swaps && !countdown.Comrades, then, run), GuiWords.DoneIn(coming.SecondsLeft));
        }

        if (where == ToolWhere.Packed && CanTakeOut(state, tool))
        {
            var holds = countdown.Comrades && state.Silo is { Working: true };
            return Say(DoKey, GuiWords.TakeOut(tool), GuiWords.CountdownPackedWhy(kind, DoKey, key, run, holds), GuiWords.Takes(SecondsTo(state, GearPlace.Tool)));
        }

        // Without the answer only the quiet way ends it, and only the one who works the step can choose the way.
        var why = GuiWords.CountdownNoAnswerWhy(kind, run, where == ToolWhere.NotPacked && (state.Silo?.Party?.Near ?? false));
        return where == ToolWhere.Packed
            ? Say(string.Empty, GuiWords.TakeOut(tool), why, GuiWords.CannotSwapFull)
            : Say(string.Empty, GuiWords.NotPacked(tool), why);
    }

    private static CountdownRun RunOf(GuiState state, Countdown countdown) =>
        countdown.Comrades || state.Silo is { Pause: JobPause.OtherHand } ? CountdownRun.OtherWorks
        : state.Silo is { Working: false } ? CountdownRun.Waits
        : CountdownRun.YouWork;

    // The time that is left, or whose it is when that is not known.
    private static string LeftOf(Countdown countdown) =>
        countdown.SecondsLeft is { } left ? GuiWords.Seconds(left) : GuiWords.InComradesStep;

    private static float? ShareOf(Countdown countdown) => countdown.SecondsLeft is { } left
        ? Math.Clamp((float)left / Disturbances.Of(Silo.Numbers).First(d => d.Kind == countdown.Kind).CountdownSeconds, 0f, 1f)
        : null;

    // Whether E, held, does anything here: also for a hand that waits its turn, which goes on by itself when it comes.
    private static bool MayWork(SiloHere? silo) => silo is { Finished: false, Pause: not JobPause.OutOfReach };

    private static GuiDo DoesHeld(SiloHere? silo) => MayWork(silo) ? GuiDo.Work : GuiDo.None;

    private static Draft OfSiloDone(SiloHere silo)
    {
        if (silo.Job == JobKind.Repair)
        {
            return Card(string.Empty, GuiWords.LockMended, silo.Lock is { } mended ? [GuiWords.LockNow(mended)] : [], GuiWords.LockMendedWhy);
        }

        IReadOnlyList<string> facts = silo.Holds switch
        {
            > 0 => [GuiWords.YouHold(silo.Holds.Value)],
            0 => [GuiWords.ComradeHolds],
            _ => silo.Ore < 0 ? [] : [GuiWords.OreInside(silo.Ore)],
        };
        return Card(string.Empty, GuiWords.SiloOpen, facts, null);
    }

    // First whose the step is, then what stands in the way of it, then the work itself.
    private static Draft OfSilo(GuiState state, SiloHere silo)
    {
        var step = silo.Steps[silo.StepsDone];
        var title = GuiWords.Step(step.Name);
        if (silo.HeldForYou)
        {
            var held = Card(string.Empty, title, HeldFacts(silo, step), GuiWords.HeldForYouWhy);
            return held with { Item = held.Item with { Progress = ProgressOf(silo) } };
        }

        if (IsComrades(silo, step))
        {
            return Card(string.Empty, title, [GuiWords.ComradeIsAtIt], GuiWords.ComradeIsAtItWhy(silo), DoesHeld(silo));
        }

        // A disturbance comes once in a step: settled, it is neither told of nor needs its tool.
        var settled = silo.Phase is DisturbancePhase.Answered or DisturbancePhase.WentOff;
        var happens = settled ? DisturbanceKind.None : silo.CanHappen?.Kind ?? DisturbanceKind.None;
        ThingKind? tool = happens == DisturbanceKind.None ? null : ToolAbilities.ToolOf(DisturbanceText.Answer(happens, Silo.Numbers));
        if (tool is { } takesOut && !silo.Working && WhereIs(state, takesOut) == ToolWhere.Packed && CanTakeOut(state, takesOut))
        {
            return OfTakingOut(state, silo, takesOut, happens);
        }

        if (GuiWords.Hindrance(silo.Pause) is { } hindrance)
        {
            return Card(string.Empty, title, [hindrance.Fact], hindrance.Why, DoesHeld(silo));
        }

        if (silo.Pause == JobPause.SecondHand)
        {
            return AsWork(
                Card(DoKey, title, [GuiWords.Seconds(step.In(silo.Way).Seconds - silo.SecondsDone), GuiWords.WaitsForComrade], GuiWords.WaitsForComradeWhy), silo);
        }

        return OfWork(state, silo, step, happens, tool is { } lacking ? LacksOf(state, silo, lacking) : null);
    }

    // A step that takes one, and a comrade has it.
    private static bool IsComrades(SiloHere silo, JobStep step) =>
        silo.Pause == JobPause.OtherHand || (silo is { ComradeIsHere: true, Working: false } && step.Hands == 1);

    // The way is chosen here too, since the quiet one needs no tool.
    private static Draft OfTakingOut(GuiState state, SiloHere silo, ThingKind tool, DisturbanceKind happens)
    {
        var takes = GuiWords.Takes(SecondsTo(state, GearPlace.Tool));
        var card = Card(DoKey, GuiWords.TakeOut(tool), [takes, WorkWays.Name(silo.Way)], GuiWords.TakeOutWhy(happens, silo.Job), GuiDo.TakeOut);
        return card with { Item = card.Item with { HasWays = true }, LongFacts = [takes, GuiWords.WayFull(silo.Way)] };
    }

    private static IReadOnlyList<string> HeldFacts(SiloHere silo, JobStep step) =>
    [
        silo.Pause == JobPause.SecondHand ? GuiWords.WaitsForComrade : GuiWords.Seconds(step.In(silo.Way).Seconds - silo.SecondsDone),
        GuiWords.HeldForYou,
    ];

    // The tool that answers and is not to be had, in few words and in whole ones.
    private static (string Known, string Full)? LacksOf(GuiState state, SiloHere silo, ThingKind tool) => WhereIs(state, tool) switch
    {
        ToolWhere.Packed when !silo.Working => (GuiWords.CannotSwap, GuiWords.CannotSwapFull),
        ToolWhere.NotPacked => (GuiWords.Without(tool), GuiWords.No(tool)),
        _ => null,
    };

    private static (string Known, string Full)? PriceOf(SiloHere silo, JobStep step)
    {
        var ore = step.OreLost(silo.Way);
        return ore > 0 ? (GuiWords.LosesOre(ore), GuiWords.LosesOreFull(ore))
            : silo.BreaksLock ? (GuiWords.BreaksLock, GuiWords.BreaksLockFull)
            : step.MaxLost(silo.Way) > 0 ? (GuiWords.WeakensLock, GuiWords.WeakensLockFull(step.MaxLost(silo.Way)))
            : null;
    }

    // The facts in the order they matter: how long, who notices, what it costs or lacks, and the way last. The known
    // card has room for twelve words, so it has them short, and a price takes the place of a missing tool, which then
    // stands among the words of Alt.
    private static Draft OfWork(GuiState state, SiloHere silo, JobStep step, DisturbanceKind happens, (string Known, string Full)? lacks)
    {
        var work = step.In(silo.Way);
        var price = PriceOf(silo, step);
        var costs = price ?? lacks;
        var lacksWhy = price is null ? null : lacks?.Full;
        var seconds = GuiWords.Seconds(silo.BegunByOther ? work.Seconds : work.Seconds - silo.SecondsDone);
        var restarts = silo.BegunByOther ? GuiWords.Restarts : null;
        var two = TwoOf(silo, step);
        var (way, wayFull) = silo.BegunByOther ? (null, null)
            : silo.ByItself ? (GuiWords.ByItself, GuiWords.ByItself)
            : ((string?)WorkWays.Name(silo.Way), (string?)GuiWords.WayFull(silo.Way));
        var (noticed, noticedFull) = state.AlarmSounds
            ? (GuiWords.AlarmNoticed(state.Conditions), GuiWords.AlarmNoticedFull(state.Conditions))
            : (GuiWords.Noticed(work, state.Conditions), GuiWords.NoticedFull(work, state.Conditions));
        var title = GuiWords.Step(step.Name);
        var known = Said(restarts, seconds, noticed, costs?.Known, two, way);
        var card = AsWork(Card(silo.ByItself ? string.Empty : DoKey, title, known, WorkWhy(silo, step, happens, lacksWhy)), silo);
        if (card.Item with { Why = null } is { Words: > CardWordsKnownAtMost } full)
        {
            // The longest title leaves no room for the way, which its time tells too.
            card = card with { Item = full with { Facts = [.. known.SkipLast(1)], Why = card.Item.Why } };
        }

        return card with { LongFacts = Said(restarts, seconds, noticedFull, costs?.Full, two, wayFull) };
    }

    private static string WorkWhy(SiloHere silo, JobStep step, DisturbanceKind happens, string? lacks) => silo switch
    {
        { ByItself: true } => GuiWords.ByItselfWhy,
        { Working: true, ComradeIsHere: true } when step.Hands > 1 => GuiWords.TogetherWhy,
        { Working: true } => GuiWords.WorkingWhy(lacks),
        { NeedsTwo: true } => GuiWords.NeedsTwoWhy(silo.Way),
        { BegunByOther: true } => GuiWords.RestartsWhy(lacks),
        { Job: JobKind.Repair } => GuiWords.RepairWhy(silo.StepsDone, silo.Way, happens, lacks),
        _ => GuiWords.StepWhy(silo.StepsDone, silo.Way, happens, silo.BreaksLock, lacks),
    };

    // What a step for two says of the other: needed, waiting there already, or at it too.
    private static string? TwoOf(SiloHere silo, JobStep step) => silo switch
    {
        { Working: true, ComradeIsHere: true } when step.Hands > 1 => GuiWords.Together,
        { Working: true } or { NeedsTwo: false } => null,
        { ComradeIsHere: true } => GuiWords.ComradeWaits,
        _ => GuiWords.NeedsTwo,
    };

    private static Draft AsWork(Draft card, SiloHere silo) => card with
    {
        Item = card.Item with
        {
            Hold = card.Item.Key.Length > 0,
            Does = GuiDo.Work,
            HasWays = !silo.ByItself,
            Progress = ProgressOf(silo),
        },
    };

    private static float? ProgressOf(SiloHere silo) =>
        silo.BegunByOther || (silo.SecondsDone == 0 && !silo.Working)
            ? null
            : Math.Clamp((float)silo.SecondsDone / silo.Steps[silo.StepsDone].In(silo.Way).Seconds, 0f, 1f);

    // The whole job, a line for each step, for one who is new and for Alt; then only the comrade's step, or the one that
    // is free for them. That a comrade is at the player's own step stands on the card.
    private static List<GuiItem> OfSteps(GuiState state, Screen screen)
    {
        if (state is not { BagOpen: false, Silo: { Finished: false, Party: { } party } silo })
        {
            return [];
        }

        // One lesson at a time, and in the window with the keys.
        var why = GuiWords.StepsWhy(silo.Job);
        var waits = screen.Waits || state.KeysElsewhere || state.Word is not null;
        if (!screen.More && (waits || !IsNew(why, screen.Learned)))
        {
            return ComradesLine(silo, party) is { } line ? [Line(line) with { HasMore = true }] : [];
        }

        var lines = silo.Steps.Select((_, i) => Line(GuiWords.StepShort(silo.Job, i), MarkOf(silo, party, i)) with { Progress = Has(party.DoneSteps, i) ? 1 : null }).ToList();
        lines[0] = lines[0] with { Why = why, Learns = why };
        if (screen.More && KDoes(silo))
        {
            lines.Add(Line(silo.ByItself ? GuiWords.StopByItself : GuiWords.AllByItself) with { Key = "K" });
        }

        return lines;
    }

    // Not at the lift, at a comrade's step, from too far away, or while the player works by hand.
    private static bool KDoes(SiloHere silo) =>
        silo.ByItself == silo.Working && silo.Steps[silo.StepsDone].Hands == 1 && silo.Pause != JobPause.OutOfReach && !silo.ComradeIsHere;

    private static GuiItem Line(string title, params string[] facts) => new(GuiKind.Steps, GuiPlace.Left, string.Empty, title, facts, null, null);

    private static string? ComradesLine(SiloHere silo, Party party)
    {
        var at = Enumerable.Range(0, silo.Steps.Count).Where(i => Has(party.ComradesSteps, i)).Select(i => (int?)i).FirstOrDefault();
        return at is { } step ? (step == silo.StepsDone ? null : GuiWords.ComradeDoes(silo.Job, step))
            : party.Near && FreeStep(silo, party) is { } free ? GuiWords.ComradeCanDo(silo.Job, free)
            : null;
    }

    // A step beside the player's own that can be begun now.
    private static int? FreeStep(SiloHere silo, Party party) => silo.Steps
        .Select((_, i) => (int?)i)
        .FirstOrDefault(i => i != silo.StepsDone && IsOpen(silo, party, i!.Value));

    private static bool IsOpen(SiloHere silo, Party party, int step) =>
        silo.Job == JobKind.Breaching && silo.Steps[step].Hands == 1 && !Has(party.DoneSteps, step) && !Has(party.ComradesSteps, step) && Silo.Before[step].All(b => Has(party.DoneSteps, b));

    private static string MarkOf(SiloHere silo, Party party, int step)
    {
        var (mine, takesTwo) = (step == silo.StepsDone, silo.Steps[step].Hands > 1);
        return (Done: Has(party.DoneSteps, step), Comrades: Has(party.ComradesSteps, step)) switch
        {
            { Done: true } => GuiWords.StepDone,
            { Comrades: true } when mine && takesTwo => silo.Working ? GuiWords.StepBoth : GuiWords.ComradeWaits,
            { Comrades: true } => GuiWords.StepComrades,
            _ when takesTwo => GuiWords.StepTakesTwo,
            _ when mine => GuiWords.StepYours,
            _ when !IsOpen(silo, party, step) => GuiWords.StepLater,
            _ => party.Near ? GuiWords.StepForComrade : GuiWords.StepFree,
        };
    }

    private static bool Has(int steps, int step) => (steps & (1 << step)) != 0;
}
