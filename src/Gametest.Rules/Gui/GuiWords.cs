using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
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
    /// <summary>The step takes two.</summary>
    public const string NeedsTwo = "needs two people";

    /// <summary>How two do it.</summary>
    public static string NeedsTwoWhy(WorkWay way) => "Lifts out the ore tank. You must both hold [E]. " + Wheel(way);

    /// <summary>What the lock's fast way costs, of the lock that the card names.</summary>
    public const string BreaksLock = "breaks it";

    /// <summary>The same in whole words.</summary>
    public const string BreaksLockFull = "breaks the lock";

    /// <summary>The silo's job is done.</summary>
    public const string SiloOpen = "The silo is open";

    /// <summary>The step starts from its beginning, since someone else has work in it.</summary>
    public const string Restarts = "restarts";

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

    /// <summary>What to pack.</summary>
    public const string BagWhy = "Mouse wheel: choose. You can only use what you carry.";

    /// <summary>What E does with a thing that goes in no place.</summary>
    public const string PutDown = "put down";

    /// <summary>An ability that can be used now.</summary>
    public const string Ready = "ready";

    /// <summary>What giving means.</summary>
    public const string GiveWhy = "Then they carry it, not you.";

    private const int CentimetresPerMetre = 100;
    private const int GramsPerKilogram = 1000;
    private const int GramsPerTenthKilogram = 100;
    private const int MillilitresPerLitre = 1000;

    /// <summary>The places nothing fills yet: the first one's key, and what would fill them.</summary>
    public static IReadOnlyList<(string Key, string Title)> EmptyPlaces { get; } =
        [("3", "3 and 4: suit modules, none yet"), ("5", "5 to 8: skill chips, none yet")];

    /// <summary>The abilities of a tool in hand, always ready.</summary>
    /// <param name="tool">The kind.</param>
    /// <returns>Its abilities in key order; none for a kind without.</returns>
    public static IReadOnlyList<AbilityNow> AbilitiesOf(ThingKind tool) =>
        [.. ToolAbilities.Of(tool).Select(a => new AbilityNow(AbilityText.Name(a), Does(a)))];

    /// <summary>The carbine's two abilities, named in the concept (7.3) and not yet in the game.</summary>
    /// <param name="burstReadyIn">The seconds until the first is ready.</param>
    /// <param name="coverReadyIn">The seconds until the second is ready.</param>
    /// <returns>The two.</returns>
    public static IReadOnlyList<AbilityNow> Carbine(int burstReadyIn, int coverReadyIn) =>
    [
        new("Controlled Burst", "Hits hardest when your aim is at 100 %.", burstReadyIn),
        new("Covering Fire", "Keeps them down and spoils their aim.", coverReadyIn),
    ];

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

    /// <summary>"900 ore inside".</summary>
    public static string OreInside(int ore) => Text($"{ore} ore inside");

    /// <summary>"no cutting torch".</summary>
    public static string No(ThingKind tool) => "no " + CrateLook.Name(tool);

    /// <summary>A step's name with a capital: "Bypass the lock".</summary>
    public static string Step(string name) => Capital(name);

    /// <summary>What holds up work with the key held, and why; null when nothing does.</summary>
    public static (string Fact, string Why)? Hindrance(JobPause pause) => pause switch
    {
        JobPause.NotStill => ("stand still", "Work waits while you move."),
        JobPause.OutOfReach => ("step closer", "You cannot reach it from here."),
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
            _ => "Lifts out the ore tank.",
        },
        breaks && lacks is null ? "Broken locks need repair." : string.Empty,
        Wheel(way));

    /// <summary>What letting go does.</summary>
    public static string WorkingWhy(string? lacks) => Join(Sentence(lacks), "You can let go: the work waits.");

    /// <summary>What taking over costs. True while the other works as well as after.</summary>
    public static string RestartsWhy(string? lacks) =>
        Join(Sentence(lacks), "Someone else has begun it. If you take over, it restarts.");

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

    /// <summary>"The cutting torch is not packed".</summary>
    public static string NotPacked(ThingKind tool) => $"The {CrateLook.Name(tool)} is not packed";

    /// <summary>
    /// What to do now, what letting go does that the answer does not, and what it costs unanswered. The countdown runs in
    /// the work's own time: letting go pauses both, and only the answer keeps it from coming again.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <param name="key">The key that answers.</param>
    /// <param name="run">Whether it runs now, and who works.</param>
    public static string CountdownWhy(DisturbanceKind kind, string key, CountdownRun run) => Join(
        kind == DisturbanceKind.CasingBinds ? $"Press [{key}] to free your cut." : $"Press [{key}] to stop it for good.",
        run != CountdownRun.YouWork ? Pauses(run)
            : (kind == DisturbanceKind.CasingBinds ? "The countdown" : "It") + " runs while you hold [E]. Let go, and it pauses.",
        AtZero(kind));

    /// <summary>
    /// The same with the tool in the bag: first out with it. The key that works must be let go for it, also when it is
    /// a comrade's step that counts and one's own that is worked.
    /// </summary>
    public static string CountdownPackedWhy(DisturbanceKind kind, string takeOut, string key, CountdownRun run, bool holdsAnother = false) =>
        Join(holdsAnother ? $"Let go of [{takeOut}]." : Pauses(run), $"Press [{takeOut}], then [{key}] to stop it.", AtZero(kind));

    /// <summary>What to do about a countdown in a comrade's step: anyone at the silo can answer it.</summary>
    public static string ComradesCountdownWhy(DisturbanceKind kind, string key) => Join(
        kind == DisturbanceKind.CasingBinds
            ? $"The shell has jammed your comrade's cut. You can free it: press [{key}]."
            : $"Your comrade's lock counts down. You can stop it: press [{key}].",
        AtZero(kind));

    /// <summary>What a countdown does while something is moved: a swap pauses it, and so does letting go.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="swaps">Whether it is a swap.</param>
    /// <param name="key">The key that answers once the move is done, or null when the move does not bring the answer.</param>
    /// <param name="run">Whether it runs now, and who works.</param>
    public static string CountdownMovingWhy(DisturbanceKind kind, bool swaps, string? key, CountdownRun run) => Join(
        Counts(kind) + ".",
        swaps ? "It pauses while you swap." : Pauses(run),
        key is null ? string.Empty : $"Then press [{key}].");

    /// <summary>What helps when the answer is not to be had: the quiet way has no disturbance.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="run">Whether it runs now, and who works; only the one who works chooses the way.</param>
    /// <param name="comradeNear">Whether a comrade is at the silo, who can answer if they have the tool.</param>
    public static string CountdownNoAnswerWhy(DisturbanceKind kind, CountdownRun run, bool comradeNear = false) => Join(
        Counts(kind) + ".",
        comradeNear && run != CountdownRun.OtherWorks ? "A comrade with the tool can stop it." : string.Empty,
        run == CountdownRun.OtherWorks ? "Warn the one who works."
            : kind == DisturbanceKind.CasingBinds ? "Mouse wheel to quiet, and it comes loose."
            : "Mouse wheel to quiet, and it stops.",
        run == CountdownRun.OtherWorks || comradeNear ? string.Empty : Pauses(run));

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

    /// <summary>What to do about it.</summary>
    /// <param name="bagIsEmpty">Whether nothing lies in the bag, so that nothing can be put down.</param>
    public static string DoesNotFitWhy(bool bagIsEmpty) => bagIsEmpty
        ? "It is more than your backpack can hold."
        : "It needs more room in your backpack. Put something down first.";

    /// <summary>"0.9 kg too heavy" or "19 l too big", rounded up, by the rule's own order; null when it fits.</summary>
    public static string? TooMuch(IReadOnlyList<CrateMeasures> inBag, CrateMeasures thing)
    {
        var tenths = Up(Backpack.WeightG(inBag) + thing.WeightG - Backpack.MaxWeightG, GramsPerTenthKilogram);
        var litres = Up(inBag.Sum(c => c.VolumeMl) + thing.VolumeMl - Backpack.MaxVolumeMl, MillilitresPerLitre);
        return Backpack.Fits(inBag, thing) switch
        {
            BackpackFit.TooHeavy => Text($"{tenths * GramsPerTenthKilogram / GramsPerKilogram}.{tenths % 10} kg too heavy"),
            BackpackFit.TooBig => Text($"{litres} l too big"),
            _ => null,
        };
    }

    /// <summary>"Give the cassette to Player 2".</summary>
    public static string Give(ThingKind kind, byte place) => Text($"Give the {CrateLook.Name(kind)} to Player {place}");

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
        var who = notice.Who == NoticedBy.Buoy ? SensorText.Name(notice.Id) : Text($"Player {notice.Id}");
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
    /// <param name="alarm">Whether the player's alarm sounds.</param>
    /// <param name="conditions">The night and the weather.</param>
    public static string NoticesWhy(Notice notice, WorkWay? working, bool alarm, ChannelPercents conditions)
    {
        var sees = (notice.By & (Channels.Heat | Channels.Light)) != 0;
        if (alarm && !sees)
        {
            return Text($"It is your alarm, for up to {Disturbances.AlarmSeconds} s. ") + AlarmHides(conditions);
        }

        // One who works stands still, and is heard by the work.
        if (working is { } way && !sees)
        {
            return "It is your work. " + (way == WorkWay.Quiet ? "Let go, and it goes silent." : Wheel(way));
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
    public static string TargetWhy(byte place) =>
        Text($"Your aim at Player {place}. This is the share of full damage your shot does, not the chance to hit.");

    /// <summary>What the resting dots are, and what Alt does. It ends with the key, which is the one beside the dots.</summary>
    public const string DotsWhy = "The dots are what you can do: hold [Alt]";

    /// <summary>The weight and volume in the bag, as the game's own line has it: "5.8 of 30 kg, 53 of 65 l", or "empty".</summary>
    public static string Load(IReadOnlyList<CrateMeasures> inBag)
    {
        var line = BackpackText.Line(inBag);
        return line.Length == 0 ? "empty" : line["backpack ".Length..];
    }

    /// <summary>A thing's name with a capital: "Cutting torch".</summary>
    public static string Thing(ThingKind kind) => Capital(CrateLook.Name(kind));

    /// <summary>"7.25 of 10 kWh", from the game's own line, or null for a thing that holds no charge.</summary>
    public static string? Charge(Carried thing)
    {
        var line = BackpackText.Charges([thing.Recipe], [thing.ChargeWh]);
        return line.Length == 0 ? null : line[$"cells: {CrateLook.Name(CellThings.KindOf(thing.Recipe))} ".Length..];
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
    private static string Does(ToolAbility ability) => ability switch
    {
        ToolAbility.FreezeTheCounter => "Stops the lock's countdown to its alarm.",
        ToolAbility.CoolTheCut => "Frees your cut when the shell jams it.",
        _ => "Has no use yet.",
    };

    private static string Counts(DisturbanceKind kind) =>
        kind == DisturbanceKind.CasingBinds ? "The shell has jammed your cut" : "The lock counts down to an alarm";

    private static string AtZero(DisturbanceKind kind) => kind == DisturbanceKind.CasingBinds
        ? "At 0 the step starts over."
        : Text($"At 0 an alarm sounds, heard {AlarmMetres(ChannelPercents.Neutral)} m away.");

    // Whatever holds up the step holds up its countdown.
    private static string Pauses(CountdownRun run) => run switch
    {
        CountdownRun.YouWork => "Let go of [E], and it pauses.",
        CountdownRun.OtherWorks => string.Empty,
        _ => "It pauses until you work again.",
    };

    private static long AlarmMetres(ChannelPercents conditions) => Metres(Disturbances.AlarmSound, Channels.Sound, conditions);

    // How far a person notices a strength over a clear line: never nearer than where one is always noticed, and no farther
    // than the server tells anyone.
    private static long Metres(int strength, Channels channel, ChannelPercents conditions) => Math.Clamp(
        Sensing.ReachCm(strength, Perceiving.Person.Single(s => s.Channel == channel).AcuityPercent, conditions.Of(channel)),
        Perceiving.NearCm,
        Outbox.RangeCm) / CentimetresPerMetre;

    private static int Up(int amount, int unit) => (amount + unit - 1) / unit;

    private static string Capital(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    private static string Sentence(string? words) => words is null ? string.Empty : Capital(words) + ".";

    private static string Join(params string[] sentences) => string.Join(' ', sentences.Where(s => s.Length > 0));

    private static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}

/// <summary>Whether a countdown runs: it counts in the step's own time, so it stands still when the step does.</summary>
public enum CountdownRun
{
    /// <summary>The player works, and it runs.</summary>
    YouWork,

    /// <summary>Someone else works, and it runs.</summary>
    OtherWorks,

    /// <summary>No one works, and it waits.</summary>
    Waits,
}
