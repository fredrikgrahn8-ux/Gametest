using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Places;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules.Gui;

/// <summary>
/// The quiet screen's words, all in one place: the AI's draft of 22 December 2026. Names, times, distances and prices
/// come from the rules. The facts are for everyone; what ends in Why or Full is for one who is new, and for Alt. A key in
/// a sentence stands in brackets, and the view draws it as a key.
/// </summary>
public static partial class GuiWords
{
    /// <summary>How two do it.</summary>
    public static string NeedsTwoWhy(WorkWay way) => "Lifts the ore tank. You both hold [E]. " + Wheel(way);

    /// <summary>What the lock's fast way costs, of the lock that the card names.</summary>
    public const string BreaksLock = "breaks it";

    /// <summary>The same in whole words.</summary>
    public const string BreaksLockFull = "breaks the lock";

    /// <summary>The silo's job is done.</summary>
    public const string SiloOpen = "The silo is open";

    /// <summary>The step starts from its beginning, since someone else has work in it.</summary>
    public const string StartsOver = "starts over";

    /// <summary>What E does with a step that the comrade has left.</summary>
    public const string TakeOver = "Take over";

    /// <summary>The same beside another key: "or hold [E]: starts over".</summary>
    /// <param name="letGo">Whether E is down, and must be let go first.</param>
    public static string OrTakeOver(bool letGo) => (letGo ? "or let go, hold [E]: " : "or hold [E]: ") + StartsOver;

    /// <summary>The player is too far away to do it.</summary>
    public const string StepCloser = "step closer";

    /// <summary>Why that is asked.</summary>
    public const string StepCloserWhy = "You cannot reach it from here.";

    /// <summary>The tool in hand has no room in the bag.</summary>
    public const string CannotSwap = "cannot swap";

    /// <summary>The same in whole words.</summary>
    public const string CannotSwapFull = "cannot swap tools";

    /// <summary>Something else is being moved.</summary>
    public const string HandsBusy = "hands are busy";

    /// <summary>There is one in the place already.</summary>
    public const string WornAlready = "you wear one already";

    /// <summary>What a swap does to the work.</summary>
    public const string SwapWhy = "Work waits meanwhile.";

    /// <summary>What any other move does to it.</summary>
    public const string MoveWhy = "You can go on meanwhile.";

    /// <summary>The bag's name.</summary>
    public const string Bag = "Backpack";

    /// <summary>How one chooses and puts in order there, and what it is to pack.</summary>
    public const string BagWhy = "Mouse: point, or drag to move. You can only use what you carry.";

    /// <summary>An ability that can be used now.</summary>
    public const string Ready = "ready";

    /// <summary>Why it is given, and what giving means.</summary>
    /// <param name="kind">What is given.</param>
    public static string GiveWhy(ThingKind kind) => Join(
        kind switch
        {
            ThingKind.Tool => "It stops the countdown in their lock.",
            ThingKind.Torch => "It frees their cut if the shell jams it.",
            _ => string.Empty,
        },
        "Then they carry it, not you.");

    private const int CentimetresPerMetre = 100;
    private const int GramsPerKilogram = 1000;
    private const int GramsPerTenthKilogram = 100;
    private const int TenthsPerKilogram = 10;

    /// <summary>
    /// The abilities of a tool in hand that do something today, always ready. The rules name a second for each tool that has
    /// no use yet; it comes here on the day that it has one.
    /// </summary>
    /// <param name="tool">The kind.</param>
    /// <returns>Its abilities in key order; none for a kind without.</returns>
    public static IReadOnlyList<AbilityNow> AbilitiesOf(ThingKind tool) =>
        [.. ToolAbilities.Of(tool).Select(a => (Ability: a, Does: Does(a))).TakeWhile(a => a.Does is not null).Select(a => new AbilityNow(AbilityName(a.Ability), a.Does!))];

    // Of the bench alone, and unlike the one of cluster/fight.json, which the match has.
    private const double BenchWalkSeconds = 2;

    private const string StandStill = "Stand still to aim.";

    /// <summary>The carbine's two abilities, named in the concept (7.3), as the bench has them.</summary>
    /// <param name="burstReadyIn">The seconds until the first is ready.</param>
    /// <param name="coverReadyIn">The seconds until the second is ready.</param>
    /// <returns>The two.</returns>
    public static IReadOnlyList<AbilityNow> Carbine(int burstReadyIn, int coverReadyIn) =>
    [
        ControlledBurst(burstReadyIn),
        CoveringFire(coverReadyIn, BenchWalkSeconds),
    ];

    /// <summary>What 1 is in a world with a fight, which today needs no weapon in hand.</summary>
    /// <param name="readyIn">The seconds until it is ready.</param>
    /// <param name="harm">What a hit takes (<see cref="HarmOf(FightAbilityFigures, FightFigures)"/>), or null where there is nothing to say of it.</param>
    /// <returns>It.</returns>
    public static AbilityNow ControlledBurst(int readyIn, string? harm = null) => new("Controlled Burst", "Hits hardest when your aim is at 100 %.", readyIn) { Harm = harm };

    /// <summary>What 2 is in a world with a fight.</summary>
    /// <param name="readyIn">The seconds until it is ready.</param>
    /// <param name="onlyWalksSeconds">For how long whoever it hits can only walk; 0 for not at all.</param>
    /// <param name="harm">As for <see cref="ControlledBurst"/>.</param>
    /// <returns>It.</returns>
    public static AbilityNow CoveringFire(int readyIn, double onlyWalksSeconds, string? harm = null) => new("Covering Fire", onlyWalksSeconds <= 0 ? StandStill : $"{StandStill} Whoever it hits can only walk for {Counted(Text($"{onlyWalksSeconds:0.#}"))}.", readyIn) { Harm = harm };

    /// <summary>The shot at the one who is marked, which today needs no weapon in hand.</summary>
    /// <param name="readyIn">The seconds until it is ready.</param>
    /// <returns>It.</returns>
    public static AbilityNow AimedShot(int readyIn) => new("Aimed shot", "Hits hardest when your aim is at 100 %.", readyIn);

    /// <summary>"30 s", never below 0.</summary>
    public static string Seconds(int seconds) => Text($"{Math.Max(0, seconds)} s");

    /// <summary>"takes 4 s".</summary>
    public static string Takes(int seconds) => "takes " + Seconds(seconds);

    /// <summary>"done in 3 s".</summary>
    public static string DoneIn(int seconds) => "done in " + Seconds(seconds);

    /// <summary>"ready in 6 s".</summary>
    public static string ReadyIn(int seconds) => "ready in " + Seconds(seconds);

    /// <summary>"take in hand, 4 s".</summary>
    public static string TakeInHand(int seconds) => "take in hand, " + Seconds(seconds);

    /// <summary>"put on, 10 s".</summary>
    public static string PutOn(int seconds) => "put on, " + Seconds(seconds);

    /// <summary>"72 %".</summary>
    public static string Percent(int percent) => Text($"{percent} %");

    /// <summary>
    /// How far people notice the step: "heard 450 m", or "felt 120 m" when the ground carries it farther. A buoy hears
    /// less far than people do.
    /// </summary>
    /// <param name="step">The step in its way.</param>
    /// <param name="conditions">The night and the weather.</param>
    public static string Noticed(WorkStep step, ChannelPercents conditions)
    {
        var (heard, felt) = (Metres(step.Sound, Channels.Sound, conditions), Metres(step.Vibration, Channels.Vibration, conditions));
        return felt > heard ? Text($"felt {felt} m") : Text($"heard {heard} m");
    }

    /// <summary>The same in whole words: "heard 450 m away".</summary>
    public static string NoticedFull(WorkStep step, ChannelPercents conditions) => Noticed(step, conditions) + " away";

    /// <summary>The same while the player's alarm sounds, which drowns the work: "alarm 1000 m".</summary>
    public static string AlarmNoticed(ChannelPercents conditions) => Text($"alarm {AlarmMetres(conditions)} m");

    /// <summary>In whole words: "alarm heard 1000 m".</summary>
    public static string AlarmNoticedFull(ChannelPercents conditions) => Text($"alarm heard {AlarmMetres(conditions)} m");

    /// <summary>"-100 ore".</summary>
    public static string LosesOre(int ore) => Text($"−{ore} ore");

    /// <summary>"loses 100 ore".</summary>
    public static string LosesOreFull(int ore) => Text($"loses {ore} ore");

    /// <summary>"fast way".</summary>
    public static string WayFull(WorkWay way) => WorkWays.Name(way) + " way";

    /// <summary>"no torch" or "no tool".</summary>
    public static string Without(ThingKind tool) => tool == ThingKind.Torch ? "no torch" : "no tool";

    /// <summary>What can happen in the step, for one who knows how: "alarm halfway", or "alarm" where there is no room; null for nothing.</summary>
    public static (string Known, string Short)? CanHappen(DisturbanceKind happens) => happens switch
    {
        DisturbanceKind.LockCountdown => ("alarm halfway", "alarm"),
        DisturbanceKind.CasingBinds => ("can jam", "jam"),
        _ => null,
    };

    /// <summary>"900 ore inside".</summary>
    public static string OreInside(int ore) => Text($"{ore} ore inside");

    private static string? TooMuchOre(BackpackFit why) => why switch
    {
        BackpackFit.TooHeavy => "too heavy",
        BackpackFit.NoSlot => "no slot",
        _ => null,
    };

    /// <summary>"no cutting torch".</summary>
    public static string No(ThingKind tool) => "no " + CrateLook.Name(tool);

    /// <summary>A step's name with a capital: "Bypass the lock".</summary>
    public static string Step(string name) => Capital(name);

    /// <summary>"Lift aboard together".</summary>
    public static string StepTogether(string title) => title + " together";

    /// <summary>
    /// An ability in plain words: "Stop the countdown". The names in the rules, "Freeze the Counter", were taken for a
    /// thing one does not know.
    /// </summary>
    public static string AbilityName(ToolAbility ability) => ability switch
    {
        ToolAbility.FreezeTheCounter => "Stop the countdown",
        ToolAbility.CoolTheCut => "Free the cut",
        ToolAbility.ReadTheLock => "Read the lock",
        _ => AbilityText.Name(ability),
    };

    /// <summary>What holds up work with the key held, and why; null when nothing does.</summary>
    public static (string Fact, string Why)? Hindrance(JobPause pause) => pause switch
    {
        JobPause.NotStill => ("stand still", "Work waits while you move."),
        JobPause.OutOfReach => (StepCloser, StepCloserWhy),
        JobPause.HandsBusy => (HandsBusy, "Work waits while you move your things."),
        _ => null,
    };

    /// <summary>What a step is, what can happen in it, and what the wheel does.</summary>
    /// <param name="stepIndex">The step's index.</param>
    /// <param name="way">The way chosen.</param>
    /// <param name="happens">What can still happen in it in that way.</param>
    /// <param name="breaks">Whether the way breaks the lock.</param>
    /// <param name="lacks">"no breaching tool" when the card has no room for it, else null.</param>
    public static string StepWhy(int stepIndex, WorkWay way, DisturbanceKind happens, bool breaks, string? lacks) => Join(
        (stepIndex, happens) switch
        {
            (0, DisturbanceKind.CasingBinds) => "This shell hides the ore. It can jam your cut.",
            (0, _) => "This shell hides the ore.",
            (1, DisturbanceKind.LockCountdown) => Join("Halfway, you start its alarm countdown.", lacks is null ? string.Empty : Capital(lacks) + " packed."),
            (1, _) => "It guards the ore.",
            (2, _) => "It is the tank with the ore.",
            _ => "Lifts the ore tank.",
        },
        breaks && lacks is null ? "Broken locks need repair." : string.Empty,
        Wheel(way));

    /// <summary>What letting go does. With a comrade at the silo the server gives them the step if they hold for it.</summary>
    /// <param name="lacks">What is missing, or null.</param>
    /// <param name="near">Whether a comrade is there who could take it.</param>
    public static string WorkingWhy(string? lacks, bool near) => Join(
        Sentence(lacks), near ? "If you let go, your comrade can start it over." : "You can let go: the work waits.");

    /// <summary>What taking over costs. True while the other works as well as after.</summary>
    public static string RestartsWhy(string? lacks) =>
        Join("Someone else has begun it. If you take over, it starts over.", Sentence(lacks));

    /// <summary>"Take out the torch, 3 s", in few words.</summary>
    public static string TakeOutIn(ThingKind tool, int? seconds) =>
        (tool == ThingKind.Torch ? "Take out the torch" : "Take out the tool") + (seconds is { } s ? ", " + Seconds(s) : string.Empty);

    /// <summary>"Take out the cutting torch".</summary>
    public static string TakeOut(ThingKind tool) => "Take out the " + CrateLook.Name(tool);

    /// <summary>Why the tool is taken out before the work.</summary>
    public static string TakeOutWhy(DisturbanceKind happens, JobKind job) => Join(
        happens == DisturbanceKind.CasingBinds
            ? "The shell can jam your cut, and this tool frees it."
            : job == JobKind.Repair ? "Halfway, the lock's alarm countdown starts. This tool stops it."
            : "Halfway, you start the lock's alarm countdown. This tool stops it.",
        "Quiet work needs no tool: mouse wheel.");

    /// <summary>"Taking out the cutting torch", "Putting on the test suit" or "Putting away the breaching tool".</summary>
    public static string Moving(Coming coming)
    {
        var how = coming.To == GearPlace.None ? "Putting away"
            : GearPlaces.GroupOf(coming.To) == GearGroup.Hands ? "Taking out"
            : "Putting on";
        return $"{how} the {CrateLook.Name(coming.Tool)}";
    }

    /// <summary>"the cutting torch is not packed".</summary>
    public static string NotPacked(ThingKind tool) => $"the {CrateLook.Name(tool)} is not packed";

    /// <summary>"Pick up the cell pack".</summary>
    public static string PickUp(ThingKind kind) => "Pick up the " + CrateLook.Name(kind);

    /// <summary>"3.8 kg", from the game's own label.</summary>
    public static string Weight(CrateRecipe recipe) => CrateLook.Label(recipe).Split(", ")[^1];

    /// <summary>What a thing is for.</summary>
    public static string PickUpWhy(ThingKind kind) => Join(
        kind switch
        {
            ThingKind.Pack or ThingKind.Cassette => "It holds power for your lamp: [L].",
            ThingKind.Tool => "It helps you with a silo's lock.",
            ThingKind.Torch => "It helps you cut open a silo.",
            ThingKind.Suit => "You can wear it.",
            _ => string.Empty,
        },
        "It goes in your backpack: [B].");

    /// <summary>"The cassette does not fit".</summary>
    public static string DoesNotFit(ThingKind kind) => $"The {CrateLook.Name(kind)} does not fit";

    /// <summary>Why it does not fit, and what to do about it where something can be done.</summary>
    /// <param name="inBag">The things in the bag, which can make room.</param>
    /// <param name="thing">The thing that does not fit.</param>
    /// <param name="ore">The ore in the bag, which nobody is asked to give up.</param>
    public static string DoesNotFitWhy(IReadOnlyList<Packed> inBag, Packed thing, int ore = 0) =>
        Backpack.Fits([], thing) != BackpackFit.Fits ? "It is more than your backpack can hold."
        : Join(
            Backpack.Fits(inBag, thing, ore) == BackpackFit.TooHeavy ? "It is too heavy with what you carry." : "It needs more room in your backpack.",
            inBag.Count > 0 ? "[B] make room." : string.Empty);

    /// <summary>"too heavy, 0.9 kg over", rounded up, or "no room, one slot short", by the rule's own order; null when it fits.</summary>
    public static string? TooMuch(IReadOnlyList<Packed> inBag, Packed thing, int ore = 0)
    {
        var tenths = Up(Backpack.WeightG(inBag, ore) + thing.WeightG - Backpack.MaxWeightG, GramsPerTenthKilogram);
        var slots = Backpack.SlotsUsed([.. inBag, thing], ore) - Backpack.Slots;
        return Backpack.Fits(inBag, thing, ore) switch
        {
            BackpackFit.TooHeavy => Text($"too heavy, {tenths * GramsPerTenthKilogram / GramsPerKilogram}.{tenths % 10} kg over"),
            BackpackFit.NoSlot => slots == 1 ? "no room, one slot short" : Text($"no room, {slots} slots short"),
            _ => null,
        };
    }

    /// <summary>"Player 2", "the salvager" for him who keeps watch (<see cref="Watch.Place"/>), or "another player" where the place is not known. All that names one by the place asks here.</summary>
    public static string NameOf(byte place) => place switch
    {
        0 => "another player",
        Watch.Place => "the salvager",
        _ => Text($"Player {place}"),
    };

    /// <summary>The same where a line begins.</summary>
    internal static string NameFirst(byte place) => Capital(NameOf(place));

    /// <summary>"Give the cassette to Player 2".</summary>
    public static string Give(ThingKind kind, byte place) => Text($"Give the {CrateLook.Name(kind)} to {NameOf(place)}");

    /// <summary>From which side, in a word: the arrow beside it is never alone.</summary>
    public static string Where(GuiSide side) => side switch
    {
        GuiSide.Left => "on your left",
        GuiSide.Right => "on your right",
        GuiSide.Ahead => "ahead of you",
        _ => "behind you",
    };

    /// <summary>"The valley buoy hears you" or "Player 2 sees you".</summary>
    public static string Notices(Notice notice)
    {
        var who = notice.Who == NoticedBy.Buoy ? SensorText.Name(notice.Id) : NameOf(notice.Id);
        return Capital(who) + " " + SensorText.Verb(notice.By);
    }

    /// <summary>The alarm sounds and no one is known to notice.</summary>
    public const string AlarmSounds = "The alarm sounds";

    /// <summary>
    /// What the alarm does. Nothing stops it and it goes with the player. A hill halves it, which leaves it louder than
    /// anything else to people, but hides it from a buoy that is far enough away.
    /// </summary>
    /// <param name="conditions">The night and the weather.</param>
    public static string AlarmWhy(ChannelPercents conditions) =>
        Text($"It follows you for up to {Disturbances.AlarmSeconds} s. ") + AlarmHides(conditions);

    // From how far a buoy behind a hill does not hear it: asked of the rules, with the hill's half.
    private static string AlarmHides(ChannelPercents conditions) => Text(
        $"A hill hides it only from buoys farther than {Sensing.ReachCm(Disturbances.AlarmSound / 2, Buoy.Test.Senses.Single(s => s.Channel == Channels.Sound).AcuityPercent, conditions.Sound) / CentimetresPerMetre} m.");

    /// <summary>
    /// What helps against being noticed. A hill between is what hides heat and light and halves sound, from people as
    /// from buoys; nothing smaller counts.
    /// </summary>
    /// <param name="notice">Who notices, and by what.</param>
    /// <param name="working">The way one works in, or null when one does not.</param>
    /// <param name="near">Whether a comrade is at the silo, who can start the step over if the player lets go.</param>
    /// <param name="alarm">Whether the player's alarm sounds.</param>
    /// <param name="conditions">The night and the weather.</param>
    public static string NoticesWhy(Notice notice, WorkWay? working, bool near, bool alarm, ChannelPercents conditions)
    {
        var sees = (notice.By & (Channels.Heat | Channels.Light)) != 0;
        if (alarm && !sees)
        {
            return Text($"Your alarm gives you away, for up to {Disturbances.AlarmSeconds} s. ") + AlarmHides(conditions);
        }

        // One who works stands still, and is heard by the work.
        if (working is { } way && !sees)
        {
            return (way, near) switch
            {
                (WorkWay.Quiet, true) => "Your work gives you away, and quiet is the least it can be.",
                (WorkWay.Quiet, false) => "Your work gives you away. Let go, and it goes silent.",
                _ => "Your work gives you away. " + Wheel(way),
            };
        }

        if (notice.Who == NoticedBy.Player)
        {
            return sees ? "Get away, and put a hill between you." : "Creep with [Ctrl], and put a hill between you.";
        }

        return sees ? "A buoy is a guard post. Put a hill between you."
            : "A buoy is a listening post. Creep with [Ctrl], or get behind a hill.";
    }

    /// <summary>
    /// What the lock on a target is, without the word, since a lock is a door's too: the share of the damage, and no
    /// chance, since every shot that can be fired hits.
    /// </summary>
    /// <param name="place">Whose, 0 when it is not known.</param>
    /// <param name="cover">What the target is behind, in a fight: that comes first, beside its word.</param>
    public static string TargetWhy(byte place, Covered cover = Covered.Open) => CoverWhy(cover, isYours: false) is { } why

        // What gets through is less than the share then, and the two sentences together are no more than one is given to read at a time.
        ? Text($"{why} Your aim at {NameOf(place)}. This is the share of full damage, not the chance to hit.")
        : Text($"Your aim at {NameOf(place)}. This is the share of full damage your shot does, not the chance to hit.");

    /// <summary>What somebody is behind, in a word or two; null for nothing.</summary>
    /// <param name="cover">How well it covers.</param>
    public static string? Cover(Covered cover) => cover switch
    {
        Covered.Thin => "thin cover",
        Covered.Solid => "good cover",
        Covered.Hidden => "hidden",
        _ => null,
    };

    /// <summary>What such cover does; null for none.</summary>
    /// <param name="cover">How well it covers.</param>
    /// <param name="isYours">Whether it is the player who stands behind it, and else the marked one.</param>
    public static string? CoverWhy(Covered cover, bool isYours) => (cover, isYours) switch
    {
        (Covered.Thin, false) => "It takes some of what is fired at him.",
        (Covered.Thin, true) => "It takes some of what is fired at you.",
        (Covered.Solid, false) => "It takes most of what is fired at him.",
        (Covered.Solid, true) => "It takes most of what is fired at you.",
        (Covered.Hidden, false) => "Nothing gets there, and nothing comes from there.",
        (Covered.Hidden, true) => "Nothing gets to you, and nothing comes from you.",
        _ => null,
    };


    /// <summary>What the resting dots are, and what Alt does. It ends with the key, which is the one beside the dots.</summary>
    public const string DotsWhy = "The dots are what you can do: hold [Alt]";

    /// <summary>The weight and the slots taken in the bag, as the game's own line has it: "5.8 of 30 kg, 1 of 16 slots", or "empty".</summary>
    public static string Load(IReadOnlyList<CrateRecipe> inBag, int ore = 0)
    {
        var line = BackpackText.Line(inBag, ore);
        return line.Length == 0 ? "empty" : line["backpack ".Length..];
    }

    /// <summary>A thing's name with a capital: "Cutting torch".</summary>
    public static string Thing(ThingKind kind) => Capital(CrateLook.Name(kind));

    /// <summary>What lies in a slot of the bag: "Cutting torch" or "Ore".</summary>
    public static string InSlot(BagSlotHere slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        return slot.Recipe is null ? "Ore" : Thing(CellThings.KindOf(slot.Recipe));
    }

    /// <summary>How many lie there: "5", or the ore, "50"; null for one thing.</summary>
    public static string? HowMany(BagSlotHere slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        return slot.Recipe is null || slot.Count > 1 ? Text($"{slot.Count}") : null;
    }

    /// <summary>"without this 24.0 kg": what the bag weighs then, rounded as its heading is.</summary>
    /// <param name="grams">The grams.</param>
    public static string WithoutThis(long grams) => "without this " + Rounded(grams);

    /// <summary>"after the swap 23.0 kg": the same when what is in the hand comes into the bag in its place.</summary>
    /// <param name="grams">The grams.</param>
    public static string AfterTheSwap(long grams) => "after the swap " + Rounded(grams);

    private static string Rounded(long grams)
    {
        var tenths = (grams + (GramsPerTenthKilogram / 2)) / GramsPerTenthKilogram;
        return Text($"{tenths / TenthsPerKilogram}.{tenths % TenthsPerKilogram} kg");
    }

    /// <summary>"7.25 of 10 kWh", from the game's own line, or null for a thing that holds no charge.</summary>
    public static string? Charge(CrateRecipe recipe, int chargeWh)
    {
        var line = BackpackText.Charges([recipe], [chargeWh]);
        return line.Length == 0 ? null : line[$"cells: {CrateLook.Name(CellThings.KindOf(recipe))} ".Length..];
    }

    // What the wheel does, from where it stands.
    private static string Wheel(WorkWay way) =>
        way switch
        {
            WorkWay.Quiet => "Mouse wheel: faster and louder.",
            WorkWay.Safe => "Mouse wheel: faster or quieter.",
            _ => "Mouse wheel: slower and quieter.",
        };

    // Read the Lock and Brace change nothing in the rules yet, and the screen does not promise what they do not do.
    private static string? Does(ToolAbility ability) => ability switch
    {
        ToolAbility.FreezeTheCounter => "Stops the lock's countdown to its alarm.",
        ToolAbility.CoolTheCut => "Frees your cut when the shell jams it.",
        _ => null,
    };

    private static long AlarmMetres(ChannelPercents conditions) => Metres(Disturbances.AlarmSound, Channels.Sound, conditions);

    // How far a person notices a strength over a clear line: never nearer than where one is always noticed, and no farther
    // than the server tells anyone.
    private static long Metres(int strength, Channels channel, ChannelPercents conditions) => Math.Clamp(
        Sensing.ReachCm(strength, Perceiving.Person.Single(s => s.Channel == channel).AcuityPercent, conditions.Of(channel)),
        Perceiving.NearCm,
        Outbox.RangeCm) / CentimetresPerMetre;

    private static long Up(long amount, int unit) => (amount + unit - 1) / unit;

    private static string Capital(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    private static string Sentence(string? words) => words is null ? string.Empty : Capital(words) + ".";

    private static string Join(params string[] sentences) => string.Join(' ', sentences.Where(s => s.Length > 0));

    // "1 second", "2.5 seconds": by the number as it is written, and not as it was before it was rounded.
    private static string Counted(string number) => number + (number == "1" ? " second" : " seconds");

    private static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}

/// <summary>Whether a countdown runs: it counts in the step's own time, so it stands still when the step does.</summary>
public enum CountdownRun
{
    /// <summary>The player works, and it runs.</summary>
    YouWork,

    /// <summary>The window works on for the player who has gone to the other one, and it runs.</summary>
    WindowWorks,

    /// <summary>Someone else works, and it runs.</summary>
    OtherWorks,

    /// <summary>It is in a step that someone else has begun and left, and it waits.</summary>
    Left,

    /// <summary>No one works, and it waits.</summary>
    Waits,
}
