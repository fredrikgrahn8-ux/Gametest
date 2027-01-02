using System.Globalization;
using System.Text.RegularExpressions;
using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>What is on the screen now, from what the client knows and what the player has learned.</summary>
public static partial class GuiNow
{
    /// <summary>The most things at once; the owner's <see cref="GuiLimits.ThingsAtMost"/>.</summary>
    public const int ThingsAtMost = 3;

    /// <summary>The most words on a card that is known; the owner's <see cref="GuiLimits.CardWordsKnownAtMost"/>.</summary>
    public const int CardWordsKnownAtMost = 12;

    /// <summary>The most words on one that explains itself; the owner's <see cref="GuiLimits.CardWordsFirstTimesAtMost"/>.</summary>
    public const int CardWordsNewAtMost = 30;

    /// <summary>Under this the suit is told before what is only useful.</summary>
    public const int LowSuit = 50;

    // How many times the words at the dots are said.
    private const int DotsTimes = 2;

    // The key that does what the card or the bag offers.
    private const string DoKey = "E";

    // The first ability, which answers what counts, and fires at whoever is marked.
    private const string OneKey = "1";

    /// <summary>The key that goes over between the jog and the walk.</summary>
    public const string PaceKey = "X";

    /// <summary>
    /// The items, the most important first. When more is true than there is room for, the last wait: a countdown, the
    /// card, what the game says for a moment and that another window has the keys, the target, who aims, a suit that is nearly
    /// spent, which pace was just chosen, a notice, the job's steps, the row of abilities and the suit. In a fight (<see cref="GuiState.FightIsOn"/>) the suit,
    /// a whole one too, comes right after the target and before who aims, which is told there for a while alone (<see cref="AimWarnings"/>), and while somebody is marked
    /// the row comes before a notice. Whoever takes aim for a heavy shot is told right after a countdown and the card, with the target and the suit next, and before every word but that another window has the keys, for which the target waits. The target always has room, since 1 fires at whoever
    /// is marked, except where one is on the way out beside a countdown and something is said: then it waits, and 1 is no shot. The row rests as dots, which are not counted. An open bag takes the place of all but a countdown, a word
    /// and a notice. The card of the way out takes the bag's place too, and the way back in stands alone with its word. A logout that counts comes before all, a countdown with it. While a countdown is shown, only it and the line that says where the keys are give a reason, the row
    /// rests unless 1 is for the target, and who does which step waits. A countdown that a comrade has left, and that the
    /// player can do nothing about, gives way to the player's own work.
    /// The corners round what is marked are always there, and are a mark like the dots.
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
        var countdown = CountdownOf(state);
        var screen = new Screen(learned, more, countdown is not null);
        var suit = state.BagOpen ? [] : OfSuit(state, more).ToList();
        var suitIsUrgent = state.Suit is { } worn && (worn.Suit < LowSuit || worn.Body != BodyState.Healthy);
        var aims = OfAimedAt(state, more);

        // In a fight whoever is marked is one who notices the player too, nearly always: behind that the key would never be seen.
        var keyIsFirst = state is { InFight: true, Target: not null };
        screen.Tell(OfDoing(state, countdown));
        if (state.AimedAt?.TakesAim is null)
        {
            TellWords();
            screen.Tell(OfTarget(state));
            screen.Tell(suit, state.FightIsOn);
            screen.Tell(aims);
        }
        else if (state.KeysElsewhere)
        {
            // A window without the keys always says so, and nothing is fired from it: there it is the target that waits.
            screen.Tell(aims);
            TellWords();
            screen.Tell(suit, state.FightIsOn);
            screen.Tell(OfTarget(state));
        }
        else
        {
            // Of what comes in a second he must know at once: before all but what counts already. What the game says waits for it, and not the suit.
            screen.Tell(aims);
            screen.Tell(OfTarget(state));
            screen.Tell(suit, state.FightIsOn);
            TellWords();
        }

        screen.Tell(suit, suitIsUrgent && !state.FightIsOn);
        screen.Tell(OfPace(state));
        if (keyIsFirst)
        {
            screen.AddAbilities(state);
        }

        screen.Tell(OfDanger(state), aims.Length == 0);
        screen.Add(OfSteps(state, screen));
        screen.Add([.. OfGoal(state, screen)]);
        if (!keyIsFirst)
        {
            screen.AddAbilities(state);
        }

        screen.Tell(suit, !suitIsUrgent && !state.FightIsOn);
        screen.Shown.AddRange(OfMarks(state));
        LetGoFirst(screen.Shown, state);
        PressNow(screen.Shown, state);
        return screen.Shown;

        void TellWords()
        {
            screen.Tell(OfWord(state));
            screen.Tell(OfKeysElsewhere(state));
        }
    }

    /// <summary>What one has learned who has been shown all that there is to say of a state, enough times.</summary>
    /// <param name="state">What the client knows.</param>
    public static Learned LearnedOf(GuiState state)
    {
        var learned = Learned.Nothing;
        while (Of(state, learned, true).Concat(Of(state, learned, false)).FirstOrDefault(i => i.Learns.Length > 0 && IsNew(i.Learns, learned)) is { } item)
        {
            learned = learned.With(item.Learns);
        }

        return learned;
    }

    // The countdown or the bag, and the card when neither is there. The way out stands in place of the bag and of every card. One
    // that is only asked for waits for a countdown; one that counts is never hidden by it.
    private static IEnumerable<Draft> OfDoing(GuiState state, Countdown? countdown)
    {
        var leaves = countdown is null || state.Leaving?.SecondsLeft is not null ? OfLeaving(state) : null;
        if (leaves is not null)
        {
            yield return leaves;
        }

        if (countdown is not null)
        {
            yield return OfCountdown(state, countdown);
        }

        if (leaves is not null)
        {
            yield break;
        }

        if (state.BagOpen)
        {
            foreach (var line in state.Town is { Open: true } town ? OfRows(state, town) : OfBag(state))
            {
                yield return line;
            }
        }
        else if (countdown is null && OfCard(state) is { } card)
        {
            yield return card;
        }
    }

    // Behind who aims: who hears comes before the alarm, which is heard by all.
    private static Draft[] OfDanger(GuiState state) => state switch
    {
        { Notice: { By: not Channels.None } notice } => [OfNotice(state, notice)],
        { Heard: { } heard } when heard.IsShot || !state.AlarmSounds => [OfHeard(heard)],
        { AlarmSounds: false, Unnoticed: { } passes } => [new(new(
            GuiKind.Notice, GuiPlace.Danger, string.Empty, GuiWords.NoBuoyNotices, [GuiWords.BuoyAt(passes.Id), GuiWords.WhereAndHowFar(passes.Side, passes.Metres)], null, null)
        {
            Side = passes.Side,
        })],
        { AlarmSounds: true } => [new(new(GuiKind.Notice, GuiPlace.Danger, string.Empty, GuiWords.AlarmSounds, [], GuiWords.AlarmWhy(state.Conditions), null))],
        _ => [],
    };

    private static Draft OfHeard(HeardHere heard) => new(new(
        GuiKind.Notice, GuiPlace.Danger, string.Empty, heard.IsShot ? GuiWords.HearsShot : GuiWords.HearsAlarm, [GuiWords.Where(heard.Side), GuiWords.About(heard.Metres)], null, null)
    {
        Side = heard.Side,
    });

    // A key that is down and does nothing looks as if it does what the card says: the card asks for a new press. It does not
    // where the hold begins by itself.
    private static void LetGoFirst(List<GuiItem> shown, GuiState state)
    {
        var at = shown.FindIndex(i => i is { Kind: GuiKind.Card or GuiKind.Countdown, Key: DoKey });
        if (at >= 0 && MustLetGo(state, shown[at].Does))
        {
            shown[at] = InFewWords(shown[at] with { LetGo = true }, shown[at].Why is null ? CardWordsKnownAtMost : CardWordsNewAtMost);
        }
    }

    // The server says it too, whichever key it is that is held (JobPause.PressAgain).
    private static bool MustLetGo(GuiState state, GuiDo does) =>
        does == GuiDo.Call ? state is { E: EHeld.Over or EHeld.Waits, Distress: not { HoldShare: > 0 } }
        : does == GuiDo.LogOut ? state is { E: EHeld.Over or EHeld.Waits, Leaving: not { Held: > 0 } }
        : state.E == EHeld.Over || (state.E == EHeld.Waits && does != GuiDo.Work) || (state.Silo?.Pause == JobPause.PressAgain && does == GuiDo.TakeOver);

    // Orange is for one key: what is done here comes first, and an ability only against a target. A window without the
    // keys has nothing to press, and neither has one whom no server hears, or who is down where nobody can be called.
    private static void PressNow(List<GuiItem> shown, GuiState state)
    {
        if (state.KeysElsewhere || state.Word is { Kind: WordKind.Silent or WordKind.Fault } || state is { Word.Kind: WordKind.Down, Distress: null })
        {
            return;
        }

        var now = shown.FindIndex(i => i is { Kind: GuiKind.Countdown or GuiKind.Card, Key.Length: > 0 } or { Kind: GuiKind.Bag, Key: DoKey });
        now = now >= 0 && IsNotToBePressed(shown[now], state) ? -1 : now;
        now = now < 0 && state.Target is not null ? shown.FindIndex(i => i.Ready) : now;
        if (now >= 0)
        {
            shown[now] = shown[now] with { Now = true };
        }
    }

    // A step whose hand stands beside it and only let go, perhaps for a tool: the key is told, and not asked for. And in the
    // bag a key that is spent.
    private static bool IsNotToBePressed(GuiItem item, GuiState state) => item.Kind == GuiKind.Bag
        ? MustLetGo(state, item.Does)
        : item.Key == DoKey && item.Does == GuiDo.TakeOver && state.Silo?.Party is { InReach: true };

    /// <summary>Whether an item is a countdown that 1 is the way out of.</summary>
    /// <param name="item">The item.</param>
    public static bool IsAnsweredWithOne(GuiItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item is { Kind: GuiKind.Countdown, Key: OneKey };
    }

    /// <summary>Whether something counts that 1 is the way out of: then 1 is no shot.</summary>
    /// <param name="state">What the client knows.</param>
    public static bool OneAnswers(GuiState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return CountdownOf(state) is { } counts && IsAnsweredWithOne(OfCountdown(state, counts).Item);
    }

    /// <summary>
    /// What E does with the items: what the one that names the key says, else what the first does without naming it. With
    /// the bag open only what is named counts, so that a press meant for the bag does not begin to work. Every press says that one
    /// stays, so beside a logout that counts E does what else is offered.
    /// </summary>
    /// <param name="items">The items.</param>
    /// <returns>What it does; none when nothing on the screen is for E.</returns>
    public static GuiDo EDoes(IReadOnlyList<GuiItem> items) =>
        (items.FirstOrDefault(i => i.Key == DoKey) ?? (items.Any(i => i.Kind == GuiKind.Bag) ? null : items.FirstOrDefault(i => i.Does is not (GuiDo.None or GuiDo.Stay)) ?? items.FirstOrDefault(i => i.Does != GuiDo.None)))?.Does
        ?? GuiDo.None;

    /// <summary>What the first ability's key does instead of using it: takes out the tool that has it, or nothing.</summary>
    /// <param name="items">The items.</param>
    public static GuiDo OneDoes(IReadOnlyList<GuiItem> items) => items.FirstOrDefault(i => i.KeyDoes != GuiDo.None)?.KeyDoes ?? GuiDo.None;

    /// <summary>How many things the items are: each kind is one, and the resting dots and the corners round what is marked are none.</summary>
    /// <param name="items">The items.</param>
    /// <returns>The count.</returns>
    public static int Things(IEnumerable<GuiItem> items) =>
        items.Select(i => i.Kind).Where(k => k is not (GuiKind.Dots or GuiKind.Marked)).Distinct().Count();

    // The words for one who is new, or the item without them and a mark that there is more. What is learned is the
    // sentence itself, whatever its numbers, so that words never read are always shown; what waits is not learned.
    private static GuiItem Told(Draft draft, Learned learned, bool more, bool waits)
    {
        if (draft.Item.Why is not { } why || draft.Always)
        {
            // Without a reason to give, a longer form of the same words can still be learned.
            return draft.Whole is { } full && (more || IsNew(draft.Item.Learns, learned)) ? full with { Learns = draft.Item.Learns } : draft.Item;
        }

        if (waits && !more)
        {
            return draft.Item with { Why = null, HasMore = true };
        }

        var item = draft.Item with { Learns = Numbers().Replace(why, "#") };
        return more ? WithAltFact((draft.Whole ?? item) with { Learns = item.Learns }, draft.AltFact)
            : IsNew(item.Learns, learned) ? (draft.Whole ?? item) with { Learns = item.Learns }
            : item with { Why = null, HasMore = true };
    }

    private static GuiItem WithAltFact(GuiItem item, string? fact) => fact is null ? item : item with { Facts = [.. item.Facts, fact] };

    // The words at the dots are said twice at most: they stand long, and with nothing to do about it at once.
    private static bool IsNew(string kind, Learned learned) => learned.Times(kind) < (kind == GuiWords.DotsWhy ? DotsTimes : Learned.FirstTimes);

    // What can be done comes before what cannot, and work under way before all but a swap, which makes it wait.
    private static Draft? OfCard(GuiState state)
    {
        Packed[] inBag = [.. Loose(state).Select(Packed.Of)];
        var workFirst = IsUnderWay(state.Silo) && !IsTheToolItLacks(state);
        var rest = RestThatFits(state);
        var tooMuch = state.Thing is null ? null : GuiWords.TooMuch(inBag, Packed.Of(state.Thing), state.Ore);
        return state switch
        {
            // A server that is silent hears no call.
            { Distress: { } lies } => state.Word?.Kind == WordKind.Down ? OfCall(lies) : null,

            // Who lies there where one practises stands up without any key.
            { Trial: not null } => null,

            // What was clicked comes before what only is near, where something can be done with it here.
            _ when OfMarked(state, tooMuch is null) is { } marked => marked,

            // The place in reach has the key before all else, as it always had.
            { Town: { } town } when OfTown(state, town) is { } card => card,
            { Coming: { Swaps: true } swap } => OfMove(swap),

            // Not told apart from a press of one's own: a hold that the server carries on from the lift into the repair. It ends at
            // the ore that is left and that there is room for. No world has both an outpost and a lock that breaks today.
            { Silo: { Working: true, ByItself: false } silo, E: not EHeld.No } when rest > 0 => OfOpening(state, silo),
            { Silo: { Working: true } silo } => OfSilo(state, silo),
            { Coming: { } move } => OfMove(move),

            // The tools that the work wants may lie in it.
            { Backpack: { Fits: true } lies } => OfBackpack(lies),

            // Before a thing that lies there: only for ore that there is room for, so that what is left in it hides nothing else.
            { Silo: { } silo } when rest > 0 => OfOpening(state, silo),
            { Comrade: { } wants, Silo: { Finished: false } silo } when IsComrades(silo) => OfGiving(wants),
            { Silo: { } silo } when workFirst => OfSilo(state, silo),
            { Thing: { } thing } when tooMuch is null => OfThing(thing),
            { Silo: { } silo, Goal: { } goal } when IsLifted(silo) => OfWayHome(state, silo, goal),
            { Silo: { Finished: false } silo } => OfSilo(state, silo),
            { Backpack: { } lies } => OfBackpack(lies),
            { Comrade: { } comrade } => OfGiving(comrade),
            { Silo: { } silo } => OfSiloDone(state, silo),
            { Thing: { } thing } => Card(string.Empty, GuiWords.DoesNotFit(CellThings.KindOf(thing)), [tooMuch!], GuiWords.DoesNotFitWhy(inBag, Packed.Of(thing), state.Ore)),
            _ => OfEvening(state),
        };
    }

    // The card of what a click has marked, when it is in reach and E can do something with it now; else what is marked changes no card. It breaks off no work, and waits for
    // what is on its way to the hand. The silo's is the card that it has when nothing else lies there.
    private static Draft? OfMarked(GuiState state, bool fits) => state is not { MarkedIsInReach: true, Coming: null, Silo: null or { Working: false } } ? null
        : state.Marked.Kind == PointedKind.Silo
            ? OfCard(state with { Marked = default, MarkedIsInReach = false, Town = null, Thing = null, Backpack = null, Comrade = null }) is { Item.Does: not (GuiDo.None or GuiDo.Wait) } card ? card : null
        : state.Marked.Kind != PointedKind.Thing ? null
        : state.Backpack is { Fits: true } lies && lies.Id == state.Marked.Id ? OfBackpack(lies)
        : state.Thing is { } thing && fits && !Backpacks.Is(state.Marked.Id) ? OfThing(thing)
        : null;

    // Whether there is work in the job, and some here for this player.
    private static bool IsUnderWay(SiloHere? silo) =>
        DoesHeld(silo) is GuiDo.Work or GuiDo.TakeOver
        && silo is { StepsDone: > 0 } or { SecondsDone: > 0 } or { BegunByOther: true } or { Party.DoneSteps: > 0 } or { Party.ComradesSteps: > 0 };

    private static bool IsTheToolItLacks(GuiState state) =>
        state.Thing is { } thing && state.Silo is { } silo && ToolFor(silo) is { } wanted && CellThings.KindOf(thing) == wanted && WhereIs(state, wanted) == ToolWhere.NotPacked;

    private static Draft OfMove(Coming coming) => Card(
        string.Empty, GuiWords.Moving(coming), [GuiWords.Seconds(coming.SecondsLeft)], coming.Swaps ? GuiWords.SwapWhy : GuiWords.MoveWhy);

    private static Draft OfGiving(ComradeHere comrade) => Card(DoKey, GuiWords.Give(comrade.Gives, comrade.Place), [], GuiWords.GiveWhy(comrade.Gives), GuiDo.Give);

    private static Draft OfThing(CrateRecipe thing)
    {
        var kind = CellThings.KindOf(thing);
        return Card(DoKey, GuiWords.PickUp(kind), [GuiWords.Weight(thing)], GuiWords.PickUpWhy(kind), GuiDo.PickUp);
    }

    private static Draft OfNotice(GuiState state, Notice notice) => new(new(
        GuiKind.Notice,
        GuiPlace.Danger,
        string.Empty,
        GuiWords.Notices(notice),
        [GuiWords.Where(notice.Side)],
        GuiWords.NoticesWhy(notice, state.Silo is { Working: true } silo ? silo.Way : null, state.Silo?.Party?.Near ?? false, state.AlarmSounds, state.Conditions),
        null)
    {
        Side = notice.Side,
    });

    private static Draft[] OfTarget(GuiState state)
    {
        if (state is not { BagOpen: false, Target: { } target })
        {
            return [];
        }

        var percent = Math.Clamp(target.LockPercent, 0, 100);
        return [new(new(
            GuiKind.Target, GuiPlace.AtTarget, string.Empty, GuiWords.Percent(percent), [], GuiWords.TargetWhy(target.Place), percent / 100f))];
    }

    // The person's only beside the open bag: else the target has its own, with the lock.
    private static IEnumerable<GuiItem> OfMarks(GuiState state)
    {
        static GuiItem Round(Pointed what) => new(GuiKind.Marked, GuiPlace.AtTarget, string.Empty, string.Empty, [], null, null) { Marks = what };
        if (state is { BagOpen: true, Target: not null })
        {
            yield return Round(new(PointedKind.Player));
        }

        if (state.Marked.Kind != PointedKind.Nothing)
        {
            yield return Round(state.Marked);
        }
    }

    // The name goes once it is known; what an ability does is said only with Alt, and not while the hands are busy: then that is all there is to say.
    private static IEnumerable<GuiItem> OfRow(IReadOnlyList<AbilityNow> abilities, Learned learned, bool more)
    {
        for (var i = 0; i < abilities.Count; i++)
        {
            var ability = abilities[i];
            var learns = "ability " + ability.Name;
            var saysAll = more && !ability.HandsBusy;
            yield return Ability(
                (i + 1).ToString(CultureInfo.InvariantCulture),
                more || IsNew(learns, learned) ? ability.Name : string.Empty,
                Said(StandsWith(ability, more), saysAll ? ability.Harm : null),
                saysAll ? ability.Does : null) with
            {
                Learns = learns,
                HasMore = !more,
                Ready = ability is { ReadyInSeconds: <= 0, HandsBusy: false },
            };
        }
    }

    // How long it is until the ability is ready, always; that it is, or that the hands are at work, only with Alt.
    private static string? StandsWith(AbilityNow ability, bool more)
    {
        if (ability.ReadyInSeconds > 0)
        {
            return GuiWords.ReadyIn(ability.ReadyInSeconds);
        }

        if (!more)
        {
            return null;
        }

        return ability.HandsBusy ? GuiWords.NotFired(FightRefusal.HandsBusy) : GuiWords.Ready;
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

    // The heading, whose line is what the bag weighs and how far it would sink, or rise, by what is chosen; what lies in each slot;
    // what stands beside it; the line that throws away; and last the chosen one's own line, or the question about it with its two buttons, or the window that asks how many of it. A countdown
    // names B and never E while the bag is open, so the chosen thing has it.
    private static IEnumerable<Draft> OfBag(GuiState state)
    {
        var slots = SlotsOf(state);
        var weighs = Backpack.WeightG([.. Loose(state).Select(Packed.Of)], state.Ore);
        var chosen = state.ThrowsAway ?? (state.ChosenSlot is { } at ? LiesAt(state, at) : null);
        var asks = state.ThrowsAway is not null;
        var (last, then) = chosen is null ? ([], null)
            : asks ? (OfQuestion(chosen), weighs - WeighsG(chosen, chosen.Count))
            : state.Asks is { } howMany ? OfAsking(howMany, chosen, weighs)
            : AsLast(state.Hangs is { } hangs ? OfHanging(chosen, hangs.Count, weighs) : OfChosenSlot(state, slots, chosen, weighs));
        yield return new(new(GuiKind.Bag, GuiPlace.Bag, "B", GuiWords.Bag, [GuiWords.Load(Loose(state), state.Ore)], state.Beside is null ? GuiWords.BagWhy : GuiWords.BagBesideWhy, slots.Count > 0 || state.Beside is not null ? OfAll(weighs) : null)
        {
            Rest = then is { } left ? OfAll(left) : null,
        });
        IEnumerable<GuiItem> under = [.. slots.Select(s => OfSquare(s, chosen)), .. state.Beside is { } beside ? OfBox(beside, chosen) : [], .. OfThrowing(state)];
        foreach (var item in under.Concat(last))
        {
            yield return new(item);
        }

        static (IEnumerable<GuiItem> Items, long? ThenG) AsLast((GuiItem Item, long? ThenG) line) => ([line.Item], line.ThenG);
    }

    private static float OfAll(long weightG) => Math.Clamp((float)weightG / Backpack.MaxWeightG, 0f, 1f);

    // The line of what is chosen, and what the bag weighs once E has done what it says. Alone in the bag ore goes nowhere, so its
    // line has all that is carried and no weight without it.
    private static (GuiItem Item, long? ThenG) OfChosenSlot(GuiState state, IReadOnlyList<BagSlotHere> slots, BagSlotHere chosen, long weighsG)
    {
        var isOnItsWay = IsOnItsWay(state, slots, chosen);
        if (state.Beside is { } beside && !isOnItsWay)
        {
            return OfCrossing(state, beside, chosen, weighsG);
        }

        if (chosen.Recipe is null)
        {
            return (new(GuiKind.Bag, GuiPlace.Bag, string.Empty, GuiWords.LooseOre(state.Ore), [GuiWords.OreWeight(state.Ore)], null, null), null);
        }

        var kind = CellThings.KindOf(chosen.Recipe);
        var comesIn = ComesInFor(state, slots, chosen);
        var then = weighsG - Packed.Of(chosen.Recipe).WeightG + (comesIn is null ? 0 : Packed.Of(comesIn).WeightG);
        var (key, fact, does) = isOnItsWay ? (string.Empty, GuiWords.DoneIn(state.Coming!.SecondsLeft), GuiDo.None) : OfChosen(state, kind);
        var says = Said(GuiWords.Charge(chosen.Recipe, chosen.ChargeWh), fact, comesIn is null ? GuiWords.WithoutThis(then) : GuiWords.AfterTheSwap(then));
        return (InFewWords(new(GuiKind.Bag, GuiPlace.Bag, key, GuiWords.Thing(kind), says, null, null) { Does = does }, CardWordsKnownAtMost), then);
    }

    // Whether it is on its way out of the bag. Of two of a kind it is not told which one moves: the first is taken for it.
    private static bool IsOnItsWay(GuiState state, IReadOnlyList<BagSlotHere> slots, BagSlotHere chosen) =>
        state.Coming is { To: not GearPlace.None } coming && slots.FirstOrDefault(s => s.Recipe is { } r && CellThings.KindOf(r) == coming.Tool) == chosen;

    // What comes into the bag when the chosen thing goes out of it: what is in the hand that E puts it in, or that it is on its
    // way to. Null when nothing does.
    private static CrateRecipe? ComesInFor(GuiState state, IReadOnlyList<BagSlotHere> slots, BagSlotHere chosen)
    {
        if (chosen.Recipe is null)
        {
            return null;
        }

        var kind = CellThings.KindOf(chosen.Recipe);
        return IsOnItsWay(state, slots, chosen) || OfChosen(state, kind).Does == GuiDo.PutOn
            ? state.Carried.FirstOrDefault(c => c.Place != GearPlace.None && GearPlaces.Goes(kind, c.Place))?.Recipe
            : null;
    }

    // As the client puts them, or in the order that they are carried in.
    private static IReadOnlyList<BagSlotHere> SlotsOf(GuiState state)
    {
        if (state.Slots.Count > 0)
        {
            return state.Slots;
        }

        ThingCarried[] inBag = [.. state.Carried.Where(c => c.Place == GearPlace.None).Select((c, i) => new ThingCarried(i + 1, c.Recipe, c.Place, c.ChargeWh))];
        return BagSlotHere.Of(new BagSlots().Look(inBag, state.Ore), inBag);
    }

    // What E does with the chosen thing in the bag alone, or why it does nothing. A thing that goes in no place has nothing to be said.
    private static (string Key, string? Fact, GuiDo Does) OfChosen(GuiState state, ThingKind kind)
    {
        if (GearPlaces.PlacesFor(kind) is not [var place, ..])
        {
            return (string.Empty, null, GuiDo.None);
        }

        var hand = GearPlaces.GroupOf(place) == GearGroup.Hands;
        return state.Coming is not null ? (string.Empty, GuiWords.HandsBusy, GuiDo.None)
            : !hand && state.Carried.Any(c => c.Place == place) ? (string.Empty, GuiWords.WornAlready, GuiDo.None)
            : hand && !CanTakeOut(state, kind) ? (string.Empty, GuiWords.CannotSwapFull, GuiDo.None)
            : (DoKey, hand ? GuiWords.TakeInHand(SecondsTo(state, place)) : GuiWords.PutOn(SecondsTo(state, place)), GuiDo.PutOn);
    }

    private static Draft Card(string key, string title, IReadOnlyList<string> facts, string? why, GuiDo does = GuiDo.None) =>
        new(new(GuiKind.Card, GuiPlace.BottomMiddle, key, title, facts, why, null) { Does = does });

    private static GuiItem Ability(string key, string title, IReadOnlyList<string> facts, string? why) =>
        new(GuiKind.Ability, GuiPlace.BottomRight, key, title, facts, why, null);

    private static IReadOnlyList<string> Said(params string?[] facts) => [.. facts.OfType<string>()];

    private static ToolWhere WhereIs(GuiState state, ThingKind tool) => ToolPacking.Where(
        tool,
        [.. state.Carried.Select(c => (CellThings.KindOf(c.Recipe), c.Place))],
        state.Coming is { To: GearPlace.Tool } coming ? coming.Tool : null);

    private static CrateRecipe[] Loose(GuiState state) =>
        [.. state.Carried.Where(c => c.Place == GearPlace.None).Select(c => c.Recipe)];

    // Whether the tool in hand, if there is one, has room in the bag once this one has left it, as the rules ask.
    private static bool CanTakeOut(GuiState state, ThingKind tool)
    {
        if (state.Carried.FirstOrDefault(c => c.Place == GearPlace.Tool) is not { } inHand)
        {
            return true;
        }

        var left = Loose(state).Select(Packed.Of).ToList();
        left.RemoveAt(left.FindIndex(p => p.Kind == tool));
        return Backpack.Fits(left, Packed.Of(inHand.Recipe), state.Ore) == BackpackFit.Fits;
    }

    // A hand that holds something makes it a swap.
    private static int SecondsTo(GuiState state, GearPlace place) =>
        GearPlaces.GroupOf(place) == GearGroup.Hands && state.Carried.Any(c => c.Place == place) ? GearPlaces.SwapSeconds : GearPlaces.MoveSeconds(GearPlace.None, place);

    [GeneratedRegex("[0-9]+")]
    private static partial Regex Numbers();

    // What is shown so far, for one reader: what comes when there is no more room waits, except while Alt is held.
    private sealed class Screen(Learned learned, bool more, bool waits)
    {
        public List<GuiItem> Shown { get; } = [];

        public Learned Learned => learned;

        public bool More => more;

        // Whether a countdown is all that explains itself now.
        public bool Waits => waits;

        public void Tell(IEnumerable<Draft> drafts, bool when = true) =>
            Add(when ? drafts.Select(d => Told(d, learned, more, waits && d.Item.Kind != GuiKind.Countdown)) : []);

        public void Add(IEnumerable<GuiItem> items)
        {
            foreach (var item in items.Where(HasRoom))
            {
                Shown.Add(item);
            }
        }

        // The row while there is a target or something new in hand, and room for it; else the dots, which explain
        // themselves when nothing else does: one lesson at a time.
        public void AddAbilities(GuiState state)
        {
            if (state.InHand.Count == 0 || (state.BagOpen && !more))
            {
                return;
            }

            var wanted = (!waits && state.InHandChanged) || (state.Target is not null && !Shown.Any(IsAnsweredWithOne));
            Shown.AddRange(more || (wanted && Things(Shown) < ThingsAtMost)
                ? OfRow(state.InHand, learned, more)
                : [Told(new(OfDots(state.InHand)), learned, more, waits || Shown.Any(i => i.Why is not null))]);
        }

        private bool HasRoom(GuiItem item) => more || Shown.Any(s => s.Kind == item.Kind) || Things(Shown) < ThingsAtMost;
    }

    // An item before it is known whether its reader is new. The whole one, in more words, is for one who is. What is said
    // always is never learned, and does not wait for a countdown to be over. The item is what is left once the words are
    // known: where they tell the state or the way, it tells it too, as a fact. One fact more can be for Alt alone.
    private sealed record Draft(GuiItem Item, GuiItem? Whole = null, bool Always = false, string? AltFact = null);
}
