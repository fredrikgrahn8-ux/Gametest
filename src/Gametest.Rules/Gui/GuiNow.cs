using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>What is on the screen now, from what the client knows and what the player has learned.</summary>
public static class GuiNow
{
    /// <summary>The most things at once; the owner's <see cref="GuiLimits.ThingsAtMost"/>.</summary>
    public const int ThingsAtMost = 3;

    /// <summary>The places for abilities, and so the number of dots.</summary>
    public const int AbilityPlaces = 8;

    // The key that does what the card or the bag offers.
    private const string DoKey = "E";

    /// <summary>
    /// The items, the most important first. When more is true than there is room for, the last wait: a countdown, the
    /// card, a notice, the target, the row of abilities. The row rests as dots, which are not counted. An open bag is
    /// alone, save for a countdown. Alt unfolds the row beside all of this: it has its own limit, in how much it covers.
    /// </summary>
    /// <param name="state">What the client knows.</param>
    /// <param name="learned">What the player has been shown.</param>
    /// <param name="more">Whether Alt is held.</param>
    /// <returns>The items; empty when nothing is worth saying.</returns>
    public static IReadOnlyList<GuiItem> Of(GuiState state, Learned learned, bool more)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(learned);
        var items = new List<GuiItem>();
        if (state.Countdown is { } countdown)
        {
            items.Add(OfCountdown(state, countdown));
        }

        if (state.BagOpen)
        {
            items.AddRange(OfBag(state, eIsFree: items.All(i => i.Key != DoKey)));
        }
        else
        {
            if (state.Countdown is null && OfCard(state) is { } card)
            {
                items.Add(card);
            }

            if (state.Notice is { By: not Channels.None } notice)
            {
                items.Add(OfNotice(state, notice));
            }

            if (state.Target is { } target)
            {
                items.Add(OfTarget(target));
            }
        }

        var shown = items.Select(i => Told(i, learned, more)).ToList();
        if (state.InHand.Count > 0 && (more || !state.BagOpen))
        {
            var wanted = state.InHandChanged || state.Target is not null || state.Countdown is not null;
            shown.AddRange(more || (wanted && Things(shown) < ThingsAtMost) ? OfRow(state.InHand, learned, more) : [OfDots(state.InHand)]);
        }

        return shown;
    }

    /// <summary>How many things the items are: each kind is one, and the resting dots are none.</summary>
    /// <param name="items">The items.</param>
    /// <returns>The count.</returns>
    public static int Things(IEnumerable<GuiItem> items) =>
        items.Select(i => i.Kind).Where(k => k != GuiKind.Dots).Distinct().Count();

    // Keeps the words for one who is new, or takes them away and says that there is more.
    private static GuiItem Told(GuiItem item, Learned learned, bool more) =>
        item.Why is null || more || IsNew(item.Learns, learned) ? item : item with { Why = null, HasMore = true };

    private static bool IsNew(string kind, Learned learned) => learned.Times(kind) < Learned.FirstTimes;

    private static GuiItem OfCountdown(GuiState state, Countdown countdown)
    {
        var kind = countdown.Kind;
        var answer = DisturbanceText.Answer(kind, Silo.Numbers);
        var tool = ToolAbilities.ToolOf(answer);
        var key = ToolAbilities.Of(tool).ToList().IndexOf(answer) + 1;
        var left = GuiWords.Seconds(countdown.SecondsLeft);
        var item = Card("countdown " + kind, string.Empty, string.Empty, [left], null, ProgressOf(state.Silo)) with
        {
            Kind = GuiKind.Countdown,
        };
        var where = WhereIs(state, tool);

        // A tool on its way out of the hand can still be used; any other move keeps the hands busy.
        if (state.Coming is { } coming && where != ToolWhere.InHand)
        {
            return item with { Title = GuiWords.TakingOut(coming.Tool), Why = GuiWords.CountdownComingWhy(kind) };
        }

        return where switch
        {
            ToolWhere.InHand => item with
            {
                Key = key.ToString(CultureInfo.InvariantCulture),
                Title = AbilityText.Name(answer),
                Why = GuiWords.CountdownWhy(kind),
            },
            ToolWhere.Packed => item with
            {
                Key = DoKey,
                Title = GuiWords.TakeOut(tool),
                Facts = [left, GuiWords.Takes(SecondsTo(state, GearPlace.Tool))],
                Why = GuiWords.CountdownWhy(kind),
            },
            _ => item with { Title = GuiWords.NotPacked(tool), Why = GuiWords.CountdownNoToolWhy(kind) },
        };
    }

    // Work under way comes first, then what lies here, then the silo, then a comrade.
    private static GuiItem? OfCard(GuiState state) => state switch
    {
        { Coming: { } coming } => Card(
            "taking out", string.Empty, GuiWords.TakingOut(coming.Tool), [GuiWords.Seconds(coming.SecondsLeft)], GuiWords.ComingWhy),
        { Silo: { Working: true } silo } => OfSilo(state, silo),
        { Thing: { } thing } => OfThing(thing),
        { Silo: { } silo } => OfSilo(state, silo),
        { Comrade: { } comrade } => Card("give", DoKey, GuiWords.Give(comrade.Gives, comrade.Place), [], GuiWords.GiveWhy),
        _ => null,
    };

    private static GuiItem OfThing(CrateRecipe thing)
    {
        var kind = CellThings.KindOf(thing);
        return Card("pick up " + CrateLook.Name(kind), DoKey, GuiWords.PickUp(kind), [GuiWords.Weight(thing)], GuiWords.PickUpWhy(kind));
    }

    private static GuiItem OfSilo(GuiState state, SiloHere silo)
    {
        if (silo.StepsDone >= Silo.Steps.Count)
        {
            return Card("silo open", string.Empty, GuiWords.SiloOpen, [GuiWords.OreInside(silo.Ore)], null);
        }

        var step = Silo.Steps[silo.StepsDone];
        var title = GuiWords.Step(step.Name);
        var happens = Disturbances.ForSilo(silo.StepsDone, silo.Way)?.Kind ?? DisturbanceKind.None;
        if (silo.Pause == JobPause.OtherHand)
        {
            return Card("silo someone else", string.Empty, title, [GuiWords.SomeoneElse], GuiWords.SomeoneElseWhy);
        }

        var where = silo.ToolNeeded is { } needed ? WhereIs(state, needed) : ToolWhere.InHand;
        if (silo is { Working: false, ToolNeeded: { } tool } && where == ToolWhere.Packed)
        {
            return Card(
                "silo take out", DoKey, GuiWords.TakeOut(tool), [GuiWords.Takes(SecondsTo(state, GearPlace.Tool))], GuiWords.TakeOutWhy(happens));
        }

        if (silo.Pause == JobPause.NotStill)
        {
            return Card("silo stand still", string.Empty, title, [GuiWords.StandStill], GuiWords.StandStillWhy);
        }

        // The known card has room for twelve words, so three facts give place to others: the way to "again", how far the
        // step is felt to "needs two people", and a missing tool to a price. The last two stand among the words of Alt.
        var work = step.In(silo.Way);
        var waitsForTwo = silo is { NeedsTwo: true, Working: false };
        var price = step.OreLost(silo.Way) is > 0 and var ore ? GuiWords.Price(ore) : silo.BreaksLock ? GuiWords.BreaksLock : null;
        var missing = where == ToolWhere.NotPacked && silo.ToolNeeded is { } absent ? GuiWords.No(absent) : null;
        var unsaid = price is null ? null : missing;
        string?[] facts =
        [
            silo.BegunByOther ? GuiWords.Again : WorkWays.Name(silo.Way),
            GuiWords.Seconds(silo.BegunByOther ? work.Seconds : Math.Max(0, work.Seconds - silo.SecondsDone)),
            GuiWords.Heard(work),
            waitsForTwo ? GuiWords.NeedsTwo : GuiWords.Felt(work),
            price,
            unsaid is null ? missing : null,
        ];
        var why = silo.Working ? GuiWords.WorkingWhy(unsaid)
            : waitsForTwo ? GuiWords.NeedsTwoWhy(work)
            : silo.BegunByOther ? GuiWords.AgainWhy(unsaid)
            : GuiWords.StepWhy(silo.StepsDone, happens, unsaid);
        return Card(
            $"silo step {silo.StepsDone + 1}{(waitsForTwo ? " for two" : string.Empty)}", DoKey, title, [.. facts.OfType<string>()], why, ProgressOf(silo));
    }

    private static GuiItem OfNotice(GuiState state, Notice notice) => new(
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
        [],
        GuiWords.NoticesWhy(notice.By, state.Silo is { Working: true } silo ? silo.Way : null),
        null)
    {
        Learns = "notice " + SensorText.Verb(notice.By),
    };

    private static GuiItem OfTarget(Target target) => new(
        GuiKind.Target,
        GuiPlace.AtTarget,
        string.Empty,
        GuiWords.Percent(target.LockPercent),
        [],
        GuiWords.TargetWhy(target.Place),
        Math.Clamp(target.LockPercent / 100f, 0f, 1f))
    {
        Learns = "target",
    };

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
                ability.ReadyInSeconds > 0 ? [GuiWords.Seconds(ability.ReadyInSeconds)] : more ? [GuiWords.Ready] : [],
                more ? ability.Does : null) with
            {
                Learns = learns,
                HasMore = !more,
            };
        }

        if (more)
        {
            foreach (var (key, title, why) in GuiWords.EmptyPlaces)
            {
                yield return Ability(key, title, [], why);
            }
        }
    }

    private static GuiItem OfDots(IReadOnlyList<AbilityNow> abilities) => new(
        GuiKind.Dots,
        GuiPlace.BottomRight,
        "Alt",
        string.Empty,
        [.. Enumerable.Range(1, abilities.Count).Select(n => n.ToString(CultureInfo.InvariantCulture))],
        null,
        null)
    {
        HasMore = true,
    };

    // E does one thing at a time: while a countdown asks for it, the bag does not.
    private static IEnumerable<GuiItem> OfBag(GuiState state, bool eIsFree)
    {
        yield return new(GuiKind.Bag, GuiPlace.Bag, "B", GuiWords.Bag, [GuiWords.Load(state.Carried)], GuiWords.BagWhy, null) { Learns = "bag" };
        foreach (var thing in state.Carried.Where(c => c.Place == GearPlace.None))
        {
            var kind = CellThings.KindOf(thing.Recipe);
            var goes = GearPlaces.PlacesFor(kind) is [var first, ..] ? first : GearPlace.None;
            List<string> facts = [];
            if (GuiWords.Charge(thing) is { } charge)
            {
                facts.Add(charge);
            }

            if (thing.Chosen && eIsFree)
            {
                facts.Add(GuiWords.BagAction(goes, goes == GearPlace.None ? 0 : SecondsTo(state, goes)));
            }

            yield return new(GuiKind.Bag, GuiPlace.Bag, thing.Chosen && eIsFree ? DoKey : string.Empty, GuiWords.Thing(kind), facts, null, null);
        }
    }

    private static GuiItem Card(
        string learns, string key, string title, IReadOnlyList<string> facts, string? why, float? progress = null) =>
        new(GuiKind.Card, GuiPlace.BottomMiddle, key, title, facts, why, progress) { Learns = learns };

    private static GuiItem Ability(string key, string title, IReadOnlyList<string> facts, string? why) =>
        new(GuiKind.Ability, GuiPlace.BottomRight, key, title, facts, why, null);

    private static float? ProgressOf(SiloHere? silo) =>
        silo is null || silo.BegunByOther || silo.StepsDone >= Silo.Steps.Count || (silo.SecondsDone == 0 && !silo.Working)
            ? null
            : Math.Clamp((float)silo.SecondsDone / Silo.Steps[silo.StepsDone].In(silo.Way).Seconds, 0f, 1f);

    private static ToolWhere WhereIs(GuiState state, ThingKind tool) => ToolPacking.Where(
        tool, [.. state.Carried.Select(c => (CellThings.KindOf(c.Recipe), c.Place))], state.Coming?.Tool);

    // A hand that holds something makes it a swap.
    private static int SecondsTo(GuiState state, GearPlace place) =>
        GearPlaces.GroupOf(place) == GearGroup.Hands && state.Carried.Any(c => c.Place == place) ? GearPlaces.SwapSeconds : GearPlaces.MoveSeconds(GearPlace.None, place);
}
