using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>What is on the screen at the silo: the step at hand, and who does which step.</summary>
public static partial class GuiNow
{
    // Whether there is work here that E, held, can go on with or begin.
    private static bool MayWork(SiloHere? silo) => silo is { Finished: false, Pause: not JobPause.OutOfReach };

    // A hold is for the player's own step: at a comrade's it waits, and one that they have begun takes a press of its own.
    private static GuiDo DoesHeld(SiloHere? silo) =>
        !MayWork(silo) ? GuiDo.None
        : IsComrades(silo!) ? GuiDo.Wait
        : silo!.BegunByOther ? GuiDo.TakeOver
        : GuiDo.Work;

    // What ore lies in the open silo, and whether there is room for it. A server that does not say what one holds gives none away.
    private static bool HasRest(SiloHere silo) => IsLifted(silo) && silo is { Ore: > 0, Holds: not null };

    private static string? RestInside(SiloHere silo) => HasRest(silo) ? GuiWords.OreInside(silo.Ore) : null;

    private static int RestThatFits(GuiState state) => state.Silo is { Pause: not JobPause.OutOfReach } silo && HasRest(silo)
        ? Math.Min(silo.Ore, Backpack.RoomForOre([.. Loose(state).Select(Packed.Of)], state.Ore))
        : 0;

    private static BackpackFit NoMoreOre(GuiState state) => Backpack.WhyNoMoreOre([.. Loose(state).Select(Packed.Of)], state.Ore);

    // Whether something can be had out of it here, by one who has room for it or not.
    private static bool HasAnything(SiloHere silo) => silo.Pause != JobPause.OutOfReach && (HasRest(silo) || HasThings(silo));

    private static bool HasThings(SiloHere silo) => IsLifted(silo) && silo is { Inside: > 0, Holds: not null };

    // It is opened and nothing is taken. That there is no room is said of the ore alone: what a thing weighs is seen in there.
    private static Draft OfOpening(GuiState state, SiloHere silo) => Card(
        DoKey,
        GuiWords.OpenSilo,
        Said(GuiWords.LiesInside(silo.Ore, silo.Inside), HasRest(silo) && RestThatFits(state) < 1 ? GuiWords.WhyNoRoom(NoMoreOre(state)) : null),
        null,
        GuiDo.OpenBeside);

    private static Draft OfSiloDone(GuiState state, SiloHere silo)
    {
        if (HasAnything(silo))
        {
            return OfOpening(state, silo);
        }

        if (silo.Job == JobKind.Repair)
        {
            return Card(string.Empty, GuiWords.LockMended, silo.Lock is { } mended ? [GuiWords.LockNow(mended)] : [], GuiWords.LockMendedWhy) with { AltFact = RestInside(silo) };
        }

        // From too far away.
        if (HasRest(silo) || HasThings(silo))
        {
            return Card(string.Empty, GuiWords.SiloOpen, [silo.Inside > 0 ? GuiWords.LiesInside(silo.Ore, silo.Inside) : GuiWords.OreInside(silo.Ore), GuiWords.StepCloser], GuiWords.StepCloserWhy);
        }

        // Nothing lies there, or it is not told what anybody holds, and then nothing is offered.
        var inside = silo.Ore < 0 ? null : silo.Ore == 0 ? GuiWords.SiloIsEmpty : GuiWords.OreInside(silo.Ore);
        var facts = Said(inside, silo.Holds is > 0 and var holds ? GuiWords.YouHold(holds) : null);
        return Card(string.Empty, GuiWords.SiloOpen, facts, null);
    }

    // Whether the ore is out of the silo: what is left there is to mend its lock, which nobody waits for.
    private static bool IsLifted(SiloHere silo) => silo.Finished || silo.Job == JobKind.Repair;

    // With the ore on the back it is the way home that comes first, also where a broken lock can be mended. That is said
    // under it, and it wants a press of its own: who still holds the key after the lift has not asked for it.
    private static Draft OfWayHome(GuiState state, SiloHere silo, Goal goal)
    {
        var card = Card(string.Empty, GuiWords.GoalTitle(goal.What), [GuiWords.WhereAndHowFar(goal.Side, goal.Metres)], GuiWords.WayHomeWhy(goal.What));
        var inside = RestInside(silo);
        return silo.Finished || !MayWork(silo) || IsComrades(silo) || ReadyIn(state) is not null
            ? card with { AltFact = inside }
            : new(
                card.Item with { Does = GuiDo.TakeOver, Title = GuiWords.WayHomeShort(goal.What), Aside = GuiWords.OrMendShort(MustLetGo(state, GuiDo.TakeOver)) },
                card.Item with { Does = GuiDo.TakeOver, Aside = GuiWords.OrMend(MustLetGo(state, GuiDo.TakeOver)) },
                AltFact: inside);
    }

    // First whose the step is, then what stands in the way of it, then the work itself.
    private static Draft OfSilo(GuiState state, SiloHere silo)
    {
        var step = silo.Steps[silo.StepsDone];
        var title = TitleOf(silo, step);
        if (silo.HeldForYou)
        {
            var held = Card(string.Empty, title, HeldFacts(silo, step), GuiWords.HeldForYouWhy);
            return held with { Item = held.Item with { Progress = ProgressOf(silo) } };
        }

        if (IsComrades(silo))
        {
            return Card(string.Empty, title, [GuiWords.ComradeIsAtIt], GuiWords.ComradeIsAtItWhy(silo), DoesHeld(silo));
        }

        // One who has just come back holds nothing yet: the seconds stand in place of the key. A hold begins by itself after them.
        if (ReadyIn(state) is { } seconds)
        {
            return Card(string.Empty, title, [GuiWords.ReadyIn(seconds)], null, DoesHeld(silo));
        }

        var (happens, tool) = (Happens(silo), ToolFor(silo));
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
            return AsWork(WithWay(Card(DoKey, title, [GuiWords.WaitsForComrade], GuiWords.WaitsForComradeWhy), silo, null, null), silo);
        }

        return OfWork(state, silo, step, happens, tool is { } lacking ? LacksOf(state, silo, lacking) : null);
    }

    // A disturbance comes once in a step: settled, it is neither told of nor needs its tool.
    private static DisturbanceKind Happens(SiloHere silo) =>
        silo.Phase is DisturbancePhase.Answered or DisturbancePhase.WentOff ? DisturbanceKind.None : silo.CanHappen?.Kind ?? DisturbanceKind.None;

    private static ThingKind? ToolFor(SiloHere silo) =>
        Happens(silo) is var happens && happens == DisturbanceKind.None ? null : ToolAbilities.ToolOf(DisturbanceText.Answer(happens, Silo.Numbers));

    // A step that takes one, and a comrade has it.
    private static bool IsComrades(SiloHere silo) =>
        silo.Pause == JobPause.OtherHand || (silo is { ComradeIsHere: true, Working: false } && silo.Steps[silo.StepsDone].Hands == 1);

    // The lift is for both, and its name says so.
    private static string TitleOf(SiloHere silo, JobStep step)
    {
        var name = GuiWords.Step(step.Name);
        return step.Hands > 1 && (silo.NeedsTwo || silo.Pause == JobPause.SecondHand || silo.Party is not null) ? GuiWords.StepTogether(name) : name;
    }

    // The way, what can happen in it and what it costs, or else the tool that is not there, on a line of its own beside the
    // wheel that changes it. One who is new is told what can happen in the sentence under it.
    private static Draft WithWay(Draft card, SiloHere silo, (string Known, string Full)? price, (string Known, string Full)? lacks, DisturbanceKind happens = DisturbanceKind.None)
    {
        var (way, full) = (WorkWays.Name(silo.Way), GuiWords.WayFull(silo.Way));
        var item = card.Item with { AsideKey = WheelKey, HasWays = true };
        var known = AsidesOnceKnown(way, GuiWords.CanHappen(happens), price?.Known, lacks?.Known).FirstOrDefault(a => (item with { Why = null, Hold = true, Aside = a }).Words <= CardWordsKnownAtMost);
        return card with
        {
            Item = item with { Aside = known ?? price?.Known ?? way },
            Whole = (card.Whole ?? card.Item) with { AsideKey = WheelKey, HasWays = true, Aside = string.Join(", ", Said(full, (price ?? lacks)?.Full)) },
        };
    }

    // Where there is not room for all of it the tool that is not there goes first: it stands under Alt and in the bag. A price
    // stays, and tells the way that has it from the others; the danger stays always.
    private static IEnumerable<string> AsidesOnceKnown(string way, (string Known, string Short)? danger, string? price, string? lacks)
    {
        yield return string.Join(", ", Said(way, danger?.Known, price ?? lacks));
        yield return string.Join(", ", Said(way, danger?.Known, price));
        if (danger is { } can)
        {
            yield return string.Join(", ", Said(way, can.Short, price));
            yield return string.Join(", ", Said(can.Known, price));
            yield return string.Join(", ", Said(can.Short, price));
        }
    }

    // The way is chosen here too, since the quiet one needs no tool.
    private static Draft OfTakingOut(GuiState state, SiloHere silo, ThingKind tool, DisturbanceKind happens)
    {
        var takes = GuiWords.Takes(SecondsTo(state, GearPlace.Tool));
        return WithWay(Card(DoKey, GuiWords.TakeOut(tool), [takes], GuiWords.TakeOutWhy(happens, silo.Job), GuiDo.TakeOut), silo, null, null, happens);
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

    // Under the title how long and who notices, always in the same place; what else there is to know has the line under it.
    private static Draft OfWork(GuiState state, SiloHere silo, JobStep step, DisturbanceKind happens, (string Known, string Full)? lacks)
    {
        var work = step.In(silo.Way);
        var price = PriceOf(silo, step);
        var first = silo is { Working: false, ComradeIsHere: true } && step.Hands > 1
            ? GuiWords.ComradeWaits
            : GuiWords.Seconds(silo.BegunByOther ? work.Seconds : work.Seconds - silo.SecondsDone);
        var (noticed, noticedFull) = state.AlarmSounds
            ? (GuiWords.AlarmNoticed(state.Conditions), GuiWords.AlarmNoticedFull(state.Conditions))
            : (GuiWords.Noticed(work, state.Conditions), GuiWords.NoticedFull(work, state.Conditions));
        var why = WorkWhy(silo, step, happens, price is null && !silo.BegunByOther ? null : lacks?.Full);
        var card = Card(silo.ByItself ? string.Empty : DoKey, TitleOf(silo, step), [first, noticed], why);
        card = card with { Whole = card.Item with { Facts = [first, noticedFull] } };
        var aside = silo.BegunByOther ? GuiWords.StartsOver : silo.ByItself ? GuiWords.ByItself : null;
        card = aside is null ? WithWay(card, silo, price, lacks, happens) : card with { Item = card.Item with { Aside = aside }, Whole = card.Whole with { Aside = aside } };
        return AsWork(card, silo);
    }

    private static string WorkWhy(SiloHere silo, JobStep step, DisturbanceKind happens, string? lacks) => silo switch
    {
        { ByItself: true } => GuiWords.ByItselfWhy,
        { Working: true, ComradeIsHere: true } when step.Hands > 1 => GuiWords.TogetherWhy,
        { Working: true } => GuiWords.WorkingWhy(lacks, step.Hands == 1 && silo.Party is { Near: true }),
        { NeedsTwo: true } => GuiWords.NeedsTwoWhy(silo.Way),
        { BegunByOther: true } => GuiWords.RestartsWhy(lacks),
        { Job: JobKind.Repair } => GuiWords.RepairWhy(silo.StepsDone, silo.Way, happens, lacks),
        _ => GuiWords.StepWhy(silo.StepsDone, silo.Way, happens, silo.BreaksLock, lacks),
    };

    private static Draft AsWork(Draft card, SiloHere silo)
    {
        GuiItem Work(GuiItem item) => item with { Hold = item.Key.Length > 0, Does = DoesHeld(silo), HasWays = !silo.ByItself, Progress = ProgressOf(silo) };
        return card with { Item = Work(card.Item), Whole = card.Whole is null ? null : Work(card.Whole) };
    }

    private static float? ProgressOf(SiloHere silo) =>
        silo.BegunByOther || (silo.SecondsDone == 0 && !silo.Working)
            ? null
            : Math.Clamp((float)silo.SecondsDone / silo.Steps[silo.StepsDone].In(silo.Way).Seconds, 0f, 1f);

    // The whole job, a line for each step, for one who is new and for Alt; then only the comrade's step, or the one that
    // is free for them. That a comrade is at the player's own step stands on the card. A window that only holds a step for
    // the player says no more than that: the rest is in the other.
    private static List<GuiItem> OfSteps(GuiState state, Screen screen)
    {
        if (state is not { BagOpen: false, Silo: { Finished: false, Party: { } party } silo } || (screen.Waits && !screen.More))
        {
            return [];
        }

        // Beside the way home, or the ore that is left, the lock's steps would say something else than the card, unless a comrade is at them.
        if (!screen.More && !silo.Working && (state.Goal is not null || RestThatFits(state) > 0) && IsLifted(silo) && !IsComrades(silo))
        {
            return [];
        }

        // One lesson at a time, and in the window with the keys. At the lift there is no longer anything to do at once,
        // and the card says that it takes both.
        var why = GuiWords.StepsWhy(silo.Job);
        var atOnce = silo.Steps[silo.StepsDone].Hands == 1;
        if (!screen.More && (!atOnce || state.KeysElsewhere || state.Word is not null || !IsNew(why, screen.Learned)))
        {
            return !silo.HeldForYou && ComradesLine(silo, party) is { } line ? [Line(line)] : [];
        }

        var lines = silo.Steps.Select((_, i) => Line(GuiWords.StepShort(silo.Job, i), MarkOf(silo, party, i)) with { Progress = Has(party.DoneSteps, i) ? 1 : null }).ToList();
        lines[0] = atOnce ? lines[0] with { Why = why, Learns = why } : lines[0];
        return screen.More && KDoes(state, silo) ? [.. lines, OfK(silo)] : lines;
    }

    // It begins a step that somebody else has begun from its beginning, as E does.
    private static GuiItem OfK(SiloHere silo)
    {
        string[] price = silo is { ByItself: false, BegunByOther: true } ? [GuiWords.StartsOver] : [];
        return Line(silo.ByItself ? GuiWords.StopByItself : GuiWords.AllByItself, price) with { Key = "K" };
    }

    // It always stops a run. It begins none at the lift, at a comrade's step, from too far away or while the player works
    // by hand, nor while something counts or sounds, someone would hear it, or one has just come back.
    private static bool KDoes(GuiState state, SiloHere silo) =>
        silo.ByItself || (silo.Steps[silo.StepsDone].Hands == 1
            && silo is { Working: false, SomeoneHears: false, ComradeIsHere: false, Pause: not JobPause.OutOfReach }
            && state is { AlarmSounds: false, Countdown: null } && ReadyIn(state) is null);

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
