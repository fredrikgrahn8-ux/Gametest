using System.Globalization;
using System.Text.RegularExpressions;
using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>What is on the screen now, from what the client knows and what the player has learned.</summary>
public static partial class GuiNow
{
    /// <summary>The most things at once; the owner's <see cref="GuiLimits.ThingsAtMost"/>.</summary>
    public const int ThingsAtMost = 3;

    /// <summary>The places for abilities, and so the number of dots.</summary>
    public const int AbilityPlaces = 8;

    // The key that does what the card or the bag offers.
    private const string DoKey = "E";

    /// <summary>
    /// The items, the most important first. When more is true than there is room for, the last wait: a countdown, the
    /// card, a notice, the target, the row of abilities. The row rests as dots, which are not counted. An open bag takes
    /// the place of all but a countdown and a notice. While a countdown is shown only it says why, and the row rests.
    /// Alt unfolds the row beside all of this, with every reason: it has its own limit, in how much it covers.
    /// </summary>
    /// <param name="state">What the client knows.</param>
    /// <param name="learned">What the player has been shown.</param>
    /// <param name="more">Whether Alt is held.</param>
    /// <returns>The items; empty when nothing is worth saying.</returns>
    public static IReadOnlyList<GuiItem> Of(GuiState state, Learned learned, bool more)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(learned);
        var countdown = state.Countdown is { Kind: DisturbanceKind.LockCountdown or DisturbanceKind.CasingBinds } known ? known : null;
        var drafts = new List<Draft>();
        if (countdown is not null)
        {
            drafts.Add(OfCountdown(state, countdown));
        }

        if (state.BagOpen)
        {
            drafts.AddRange(OfBag(state, eIsFree: drafts.All(d => d.Item.Key != DoKey)));
        }
        else if (countdown is null && OfCard(state) is { } card)
        {
            drafts.Add(card);
        }

        if (state.Notice is { By: not Channels.None } notice)
        {
            drafts.Add(OfNotice(state, notice));
        }
        else if (state.AlarmSounds)
        {
            drafts.Add(new(new(GuiKind.Notice, GuiPlace.Top, string.Empty, GuiWords.AlarmSounds, [], GuiWords.AlarmWhy, null)));
        }

        if (state.Target is { } target && !state.BagOpen)
        {
            drafts.Add(OfTarget(target));
        }

        var shown = drafts.Select(d => Told(d, learned, more, waits: countdown is not null && d.Item.Kind != GuiKind.Countdown)).ToList();
        if (state.InHand.Count > 0 && (more || !state.BagOpen))
        {
            var wanted = countdown is null && (state.InHandChanged || state.Target is not null);
            shown.AddRange(more || (wanted && Things(shown) < ThingsAtMost) ? OfRow(state.InHand, learned, more) : [Told(new(OfDots(state.InHand)), learned, more, waits: countdown is not null)]);
        }

        // Orange is for one key: what is done here comes first, and an ability only against a target.
        var now = shown.FindIndex(i => i is { Kind: GuiKind.Countdown or GuiKind.Card, Key.Length: > 0 } or { Kind: GuiKind.Bag, Key: DoKey });
        now = now < 0 && state.Target is not null ? shown.FindIndex(i => i.Ready) : now;
        if (now >= 0)
        {
            shown[now] = shown[now] with { Now = true };
        }

        return shown;
    }

    /// <summary>How many things the items are: each kind is one, and the resting dots are none.</summary>
    /// <param name="items">The items.</param>
    /// <returns>The count.</returns>
    public static int Things(IEnumerable<GuiItem> items) =>
        items.Select(i => i.Kind).Where(k => k != GuiKind.Dots).Distinct().Count();

    // The words for one who is new, or the item without them and a mark that there is more. What is learned is the
    // sentence itself, whatever its numbers, so that words never read are always shown; what waits is not learned.
    private static GuiItem Told(Draft draft, Learned learned, bool more, bool waits)
    {
        if (draft.Item.Why is not { } why)
        {
            return draft.Item;
        }

        if (waits && !more)
        {
            return draft.Item with { Why = null, HasMore = true };
        }

        var item = draft.Item with { Learns = Numbers().Replace(why, "#") };
        return more || IsNew(item.Learns, learned)
            ? item with { Facts = draft.LongFacts ?? item.Facts }
            : item with { Why = null, HasMore = true };
    }

    private static bool IsNew(string kind, Learned learned) => learned.Times(kind) < Learned.FirstTimes;

    private static Draft OfCountdown(GuiState state, Countdown countdown)
    {
        var kind = countdown.Kind;
        var answer = DisturbanceText.Answer(kind, Silo.Numbers);
        var tool = ToolAbilities.ToolOf(answer);
        var key = (ToolAbilities.Of(tool).ToList().IndexOf(answer) + 1).ToString(CultureInfo.InvariantCulture);
        var left = GuiWords.Seconds(countdown.SecondsLeft);
        var whole = Disturbances.Of(Silo.Numbers).First(d => d.Kind == kind).CountdownSeconds;
        var share = Math.Clamp((float)countdown.SecondsLeft / whole, 0f, 1f);
        var run = state.Silo is { Pause: JobPause.OtherHand } ? CountdownRun.OtherWorks
            : state.Silo is { Working: false } ? CountdownRun.Waits
            : CountdownRun.YouWork;
        Draft Say(string press, string title, string why, params string[] facts) => new(new(
            GuiKind.Countdown, GuiPlace.BottomMiddle, press, title, [left, .. facts], why, share));

        var where = WhereIs(state, tool);

        // A tool on its way out of the hand can still be used; any other move keeps the hands from taking one out.
        if (where == ToolWhere.InHand)
        {
            return Say(key, AbilityText.Name(answer), GuiWords.CountdownWhy(kind, key, run));
        }

        if (state.Coming is { } coming)
        {
            var then = where == ToolWhere.ComingToHand ? key : null;
            return Say(
                string.Empty, GuiWords.Moving(coming), GuiWords.CountdownMovingWhy(kind, coming.Swaps, then, run), GuiWords.DoneIn(coming.SecondsLeft));
        }

        if (where == ToolWhere.Packed && CanTakeOut(state, tool))
        {
            return Say(DoKey, GuiWords.TakeOut(tool), GuiWords.CountdownPackedWhy(kind, DoKey, key, run), GuiWords.Takes(SecondsTo(state, GearPlace.Tool)));
        }

        // Without the answer only the quiet way ends it, and only the one who works the step can choose the way.
        var why = GuiWords.CountdownNoAnswerWhy(kind, run);
        return where == ToolWhere.Packed
            ? Say(string.Empty, GuiWords.TakeOut(tool), why, GuiWords.CannotSwapFull)
            : Say(string.Empty, GuiWords.NotPacked(tool), why);
    }

    // What can be done comes before what cannot, and work under way before all but a swap, which makes it wait.
    private static Draft? OfCard(GuiState state)
    {
        var inBag = Loose(state);
        var tooMuch = state.Thing is null ? null : GuiWords.TooMuch(inBag, CrateMeasures.Of(state.Thing));
        return state switch
        {
            { Coming: { Swaps: true } swap } => OfMove(swap),
            { Silo: { Working: true } silo } => OfSilo(state, silo),
            { Coming: { } move } => OfMove(move),
            { Thing: { } thing } when tooMuch is null => OfThing(thing),
            { Silo: { } silo } => OfSilo(state, silo),
            { Comrade: { } comrade } => Card(DoKey, GuiWords.Give(comrade.Gives, comrade.Place), [], GuiWords.GiveWhy),
            { Thing: { } thing } => Card(string.Empty, GuiWords.DoesNotFit(CellThings.KindOf(thing)), [tooMuch!], GuiWords.DoesNotFitWhy(inBag.Length == 0)),
            _ => null,
        };
    }

    private static Draft OfMove(Coming coming) => Card(
        string.Empty, GuiWords.Moving(coming), [GuiWords.Seconds(coming.SecondsLeft)], coming.Swaps ? GuiWords.SwapWhy : GuiWords.MoveWhy);

    private static Draft OfThing(CrateRecipe thing)
    {
        var kind = CellThings.KindOf(thing);
        return Card(DoKey, GuiWords.PickUp(kind), [GuiWords.Weight(thing)], GuiWords.PickUpWhy(kind));
    }

    private static Draft OfSilo(GuiState state, SiloHere silo)
    {
        if (silo.StepsDone >= Silo.Steps.Count)
        {
            return Card(string.Empty, GuiWords.SiloOpen, silo.Ore < 0 ? [] : [GuiWords.OreInside(silo.Ore)], null);
        }

        var step = Silo.Steps[silo.StepsDone];
        var title = GuiWords.Step(step.Name);
        if (silo.Pause == JobPause.OtherHand)
        {
            return Card(string.Empty, title, [GuiWords.SomeoneElse], GuiWords.SomeoneElseWhy);
        }

        // A disturbance comes once in a step: settled, it is neither told of nor needs its tool.
        var settled = silo.Phase is DisturbancePhase.Answered or DisturbancePhase.WentOff;
        var happens = settled ? DisturbanceKind.None : Disturbances.ForSilo(silo.StepsDone, silo.Way)?.Kind ?? DisturbanceKind.None;
        (string Known, string Full)? lacks = null;
        if (happens != DisturbanceKind.None)
        {
            var tool = ToolAbilities.ToolOf(DisturbanceText.Answer(happens, Silo.Numbers));
            var where = WhereIs(state, tool);
            var takesOut = where == ToolWhere.Packed && !silo.Working;
            if (takesOut && CanTakeOut(state, tool))
            {
                return Card(DoKey, GuiWords.TakeOut(tool), [GuiWords.Takes(SecondsTo(state, GearPlace.Tool))], GuiWords.TakeOutWhy(happens));
            }

            lacks = takesOut ? (GuiWords.CannotSwap, GuiWords.CannotSwapFull)
                : where == ToolWhere.NotPacked ? (GuiWords.Without(tool), GuiWords.No(tool))
                : null;
        }

        if (GuiWords.Hindrance(silo.Pause) is { } hindrance)
        {
            return Card(string.Empty, title, [hindrance.Fact], hindrance.Why);
        }

        // The facts in the order they matter: how long, who notices, what it costs or lacks, and the way last. The known
        // card has room for twelve words, so it has them short, and a price takes the place of a missing tool, which then
        // stands among the words of Alt.
        var work = step.In(silo.Way);
        var ore = step.OreLost(silo.Way);
        (string Known, string Full)? price = ore > 0 ? (GuiWords.LosesOre(ore), GuiWords.LosesOreFull(ore))
            : silo.BreaksLock ? (GuiWords.BreaksLock, GuiWords.BreaksLockFull)
            : null;
        var waitsForTwo = silo is { NeedsTwo: true, Working: false };
        var costs = price ?? lacks;
        var lacksWhy = price is null ? null : lacks?.Full;
        var seconds = GuiWords.Seconds(silo.BegunByOther ? work.Seconds : work.Seconds - silo.SecondsDone);
        var two = waitsForTwo ? GuiWords.NeedsTwo : null;
        var restarts = silo.BegunByOther ? GuiWords.Restarts : null;
        var why = silo.Working ? GuiWords.WorkingWhy(lacksWhy)
            : waitsForTwo ? GuiWords.NeedsTwoWhy(silo.Way)
            : silo.BegunByOther ? GuiWords.RestartsWhy(lacksWhy)
            : GuiWords.StepWhy(silo.StepsDone, silo.Way, happens, silo.BreaksLock, lacksWhy);
        var (noticed, noticedFull) = state.AlarmSounds
            ? (GuiWords.AlarmNoticed(state.Conditions), GuiWords.AlarmNoticedFull(state.Conditions))
            : (GuiWords.Noticed(work, state.Conditions), GuiWords.NoticedFull(work, state.Conditions));
        var card = Card(
            DoKey,
            title,
            Said(restarts, seconds, noticed, costs?.Known, two, restarts is null ? WorkWays.Name(silo.Way) : null),
            why,
            ProgressOf(silo));
        return card with
        {
            Item = card.Item with { Hold = true },
            LongFacts = Said(
                restarts, seconds, noticedFull, costs?.Full, two, restarts is null ? GuiWords.WayFull(silo.Way) : null),
        };
    }

    private static Draft OfNotice(GuiState state, Notice notice) => new(new(
        GuiKind.Notice,
        notice.Side switch
        {
            GuiSide.Left => GuiPlace.LeftEdge,
            GuiSide.Right => GuiPlace.RightEdge,
            GuiSide.Ahead => GuiPlace.TopEdge,
            _ => GuiPlace.BottomEdge,
        },
        string.Empty,
        GuiWords.Notices(notice),
        [GuiWords.Where(notice.Side)],
        GuiWords.NoticesWhy(notice, state.Silo is { Working: true } silo ? silo.Way : null, state.AlarmSounds),
        null));

    private static Draft OfTarget(Target target)
    {
        var percent = Math.Clamp(target.LockPercent, 0, 100);
        return new(new(
            GuiKind.Target, GuiPlace.AtTarget, string.Empty, GuiWords.Percent(percent), [], GuiWords.TargetWhy(target.Place), percent / 100f));
    }

    // The name goes once it is known; what an ability does is said only with Alt.
    private static IEnumerable<GuiItem> OfRow(IReadOnlyList<AbilityNow> abilities, Learned learned, bool more)
    {
        for (var i = 0; i < abilities.Count; i++)
        {
            var ability = abilities[i];
            var learns = "ability " + ability.Name;
            yield return Ability(
                (i + 1).ToString(CultureInfo.InvariantCulture),
                more || IsNew(learns, learned) ? ability.Name : string.Empty,
                ability.ReadyInSeconds > 0 ? [GuiWords.ReadyIn(ability.ReadyInSeconds)] : more ? [GuiWords.Ready] : [],
                more ? ability.Does : null) with
            {
                Learns = learns,
                HasMore = !more,
                Ready = ability.ReadyInSeconds <= 0,
            };
        }

        if (more)
        {
            foreach (var (key, title) in GuiWords.EmptyPlaces)
            {
                yield return Ability(key, title, [], null);
            }
        }
    }

    private static GuiItem OfDots(IReadOnlyList<AbilityNow> abilities) => new(
        GuiKind.Dots,
        GuiPlace.BottomRight,
        "Alt",
        string.Empty,
        [.. Enumerable.Range(1, abilities.Count).Select(n => n.ToString(CultureInfo.InvariantCulture))],
        GuiWords.DotsWhy,
        null)
    {
        HasMore = true,
    };

    // E does one thing at a time: while a countdown asks for it, the bag does not.
    private static IEnumerable<Draft> OfBag(GuiState state, bool eIsFree)
    {
        yield return new(new(GuiKind.Bag, GuiPlace.Bag, "B", GuiWords.Bag, [GuiWords.Load(Loose(state))], GuiWords.BagWhy, null));
        var moving = state.Coming is { To: not GearPlace.None } coming ? coming : null;
        foreach (var thing in state.Carried.Where(c => c.Place == GearPlace.None))
        {
            var kind = CellThings.KindOf(thing.Recipe);
            var (key, fact) = (string.Empty, (string?)null);
            if (moving?.Tool == kind)
            {
                (fact, moving) = (GuiWords.DoneIn(moving.SecondsLeft), null);
            }
            else if (thing.Chosen && eIsFree)
            {
                (key, fact) = OfChosen(state, kind);
            }

            yield return new(new(GuiKind.Bag, GuiPlace.Bag, key, GuiWords.Thing(kind), Said(GuiWords.Charge(thing), fact), null, null));
        }
    }

    // What E does with the chosen thing, or why it does nothing.
    private static (string Key, string Fact) OfChosen(GuiState state, ThingKind kind)
    {
        if (GearPlaces.PlacesFor(kind) is not [var place, ..])
        {
            return (DoKey, GuiWords.PutDown);
        }

        var hand = GearPlaces.GroupOf(place) == GearGroup.Hands;
        return state.Coming is not null ? (string.Empty, GuiWords.HandsBusy)
            : !hand && state.Carried.Any(c => c.Place == place) ? (string.Empty, GuiWords.WornAlready)
            : hand && !CanTakeOut(state, kind) ? (string.Empty, GuiWords.CannotSwapFull)
            : (DoKey, hand ? GuiWords.TakeInHand(SecondsTo(state, place)) : GuiWords.PutOn(SecondsTo(state, place)));
    }

    private static Draft Card(string key, string title, IReadOnlyList<string> facts, string? why, float? progress = null) =>
        new(new(GuiKind.Card, GuiPlace.BottomMiddle, key, title, facts, why, progress));

    private static GuiItem Ability(string key, string title, IReadOnlyList<string> facts, string? why) =>
        new(GuiKind.Ability, GuiPlace.BottomRight, key, title, facts, why, null);

    private static IReadOnlyList<string> Said(params string?[] facts) => [.. facts.OfType<string>()];

    private static float? ProgressOf(SiloHere? silo) =>
        silo is null || silo.BegunByOther || silo.StepsDone >= Silo.Steps.Count || (silo.SecondsDone == 0 && !silo.Working)
            ? null
            : Math.Clamp((float)silo.SecondsDone / Silo.Steps[silo.StepsDone].In(silo.Way).Seconds, 0f, 1f);

    private static ToolWhere WhereIs(GuiState state, ThingKind tool) => ToolPacking.Where(
        tool,
        [.. state.Carried.Select(c => (CellThings.KindOf(c.Recipe), c.Place))],
        state.Coming is { To: GearPlace.Tool } coming ? coming.Tool : null);

    private static CrateMeasures[] Loose(GuiState state) =>
        [.. state.Carried.Where(c => c.Place == GearPlace.None).Select(c => CrateMeasures.Of(c.Recipe))];

    // Whether the tool in hand, if there is one, has room in the bag once this one has left it, as the rules ask.
    private static bool CanTakeOut(GuiState state, ThingKind tool)
    {
        if (state.Carried.FirstOrDefault(c => c.Place == GearPlace.Tool) is not { } inHand)
        {
            return true;
        }

        var left = Loose(state).ToList();
        left.Remove(CrateMeasures.Of(state.Carried.First(c => c.Place == GearPlace.None && CellThings.KindOf(c.Recipe) == tool).Recipe));
        return Backpack.Fits(left, CrateMeasures.Of(inHand.Recipe)) == BackpackFit.Fits;
    }

    // A hand that holds something makes it a swap.
    private static int SecondsTo(GuiState state, GearPlace place) =>
        GearPlaces.GroupOf(place) == GearGroup.Hands && state.Carried.Any(c => c.Place == place) ? GearPlaces.SwapSeconds : GearPlaces.MoveSeconds(GearPlace.None, place);

    [GeneratedRegex("[0-9]+")]
    private static partial Regex Numbers();

    // An item before it is known whether its reader is new. The long facts are for one who is.
    private sealed record Draft(GuiItem Item, IReadOnlyList<string>? LongFacts = null);
}
