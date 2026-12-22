using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>
/// The quiet screen's words, all in one place: the AI's draft of 22 December 2026. Names, times, distances and prices
/// come from the rules. The facts are for everyone; what ends in Why, Away or InWords is for one who is new, and for Alt.
/// </summary>
public static class GuiWords
{
    /// <summary>Someone else holds the step.</summary>
    public const string SomeoneElse = "someone else is working";

    /// <summary>Why the work waits for someone else.</summary>
    public const string SomeoneElseWhy = "Only one can work at a time. Keep watch meanwhile.";

    /// <summary>The step takes two.</summary>
    public const string NeedsTwo = "needs two people";

    /// <summary>How two do it.</summary>
    public static string NeedsTwoWhy(WorkWay way) => "Hold it together with a comrade. " + Wheel(way);

    /// <summary>What the lock's fast way costs.</summary>
    public const string BreaksLock = "breaks the lock";

    /// <summary>The silo's job is done.</summary>
    public const string SiloOpen = "The silo is open";

    /// <summary>The step starts from its beginning, since someone else has work in it.</summary>
    public const string Restarts = "restarts";

    /// <summary>The tool in hand has no room in the bag.</summary>
    public const string CannotSwap = "cannot swap tools";

    /// <summary>Something else is being moved.</summary>
    public const string HandsBusy = "hands are busy";

    /// <summary>There is one in the place already.</summary>
    public const string WornAlready = "you wear one already";

    /// <summary>What a swap does to the work.</summary>
    public const string SwapWhy = "Work waits until then.";

    /// <summary>What any other move does to it.</summary>
    public const string MoveWhy = "You can go on meanwhile.";

    /// <summary>The bag's name.</summary>
    public const string Bag = "Backpack";

    /// <summary>What to pack.</summary>
    public const string BagWhy = "Pack the tools you will need. You can only use what you carry.";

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

    /// <summary>The places nothing fills yet: the first one's key, what they are, and what would fill them.</summary>
    public static IReadOnlyList<(string Key, string Title, string Why)> EmptyPlaces { get; } =
    [
        ("3", "3 and 4 are empty", "Modules are extra gear for your suit. You have none yet."),
        ("5", "5 to 8 are empty", "Chips are skills that you plug in. You have none yet."),
    ];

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

    /// <summary>"30 s", never below 0.</summary>
    public static string Seconds(int seconds) => Text($"{Math.Max(0, seconds)} s");

    /// <summary>"takes 4 s".</summary>
    public static string Takes(int seconds) => "takes " + Seconds(seconds);

    /// <summary>"done in 3 s".</summary>
    public static string DoneIn(int seconds) => "done in " + Seconds(seconds);

    /// <summary>"take in hand, 4 s".</summary>
    public static string TakeInHand(int seconds) => "take in hand, " + Seconds(seconds);

    /// <summary>"put on, 10 s".</summary>
    public static string PutOn(int seconds) => "put on, " + Seconds(seconds);

    /// <summary>"72 %".</summary>
    public static string Percent(int percent) => Text($"{percent} %");

    /// <summary>"heard 150 m".</summary>
    public static string Heard(WorkStep step) => Text($"heard {Metres(step.Sound)} m");

    /// <summary>"heard 150 m away".</summary>
    public static string HeardAway(WorkStep step) => Heard(step) + " away";

    /// <summary>"others can hear you 150 m away".</summary>
    public static string HeardInWords(WorkStep step) => Text($"others can hear you {Metres(step.Sound)} m away");

    /// <summary>"felt 120 m" when the ground carries the step farther than the air, else null.</summary>
    public static string? Felt(WorkStep step) => GroundCarries(step) ? Text($"felt {Metres(step.Vibration)} m") : null;

    /// <summary>"shakes the ground 120 m" when the ground carries the step farther than the air, else null.</summary>
    public static string? FeltInWords(WorkStep step) => GroundCarries(step) ? Text($"shakes the ground {Metres(step.Vibration)} m") : null;

    /// <summary>"loses 100 ore".</summary>
    public static string LosesOre(int ore) => Text($"loses {ore} ore");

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
        JobPause.HandsBusy => (HandsBusy, SwapWhy),
        _ => null,
    };

    /// <summary>What a step is, what can happen in it, and how it is worked.</summary>
    /// <param name="stepIndex">The step's index.</param>
    /// <param name="way">The way chosen.</param>
    /// <param name="happens">What can still happen in it in that way.</param>
    /// <param name="lacks">"no breaching tool" when the card has no room for it, else null.</param>
    public static string StepWhy(int stepIndex, WorkWay way, DisturbanceKind happens, string? lacks) => Join(
        Sentence(lacks),
        (stepIndex, happens) switch
        {
            (0, DisturbanceKind.CasingBinds) => "This shell hides the ore, and can jam.",
            (0, _) => "This shell hides the ore.",
            (1, DisturbanceKind.LockCountdown) => "An alarm can start.",
            (1, _) => "It guards the ore.",
            (2, _) => "It is the ore tank.",
            _ => "This lifts out the ore tank.",
        },
        "Hold to work.",
        Wheel(way));

    /// <summary>What letting go does.</summary>
    public static string WorkingWhy(string? lacks) => Join(Sentence(lacks), "Keep holding. Let go to look around: the work waits.");

    /// <summary>What taking over costs. True while the other works as well as after.</summary>
    public static string RestartsWhy(string? lacks) =>
        Join(Sentence(lacks), "Someone else has begun it. If you take over, it restarts. Hold to work.");

    /// <summary>"Take out the cutting torch".</summary>
    public static string TakeOut(ThingKind tool) => "Take out the " + CrateLook.Name(tool);

    /// <summary>Why the tool is taken out before the work.</summary>
    public static string TakeOutWhy(DisturbanceKind happens) => Join(
        happens == DisturbanceKind.CasingBinds
            ? "The casing can jam, and this tool frees it."
            : "The lock's alarm can start, and this tool stops it.",
        "Quiet work needs no tool: roll the wheel.");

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

    /// <summary>What to do now, what counts and what it costs unanswered.</summary>
    public static string CountdownWhy(DisturbanceKind kind, string key) => Join(
        kind == DisturbanceKind.CasingBinds
            ? $"Press {key} now to free your torch. The casing has jammed it."
            : $"Press {key} now to stop the lock's clock.",
        TooLate(kind));

    /// <summary>The same with the tool in the bag: first out with it.</summary>
    public static string CountdownPackedWhy(DisturbanceKind kind, string takeOut, string key) => Join(
        $"Press {takeOut} now, then {key}.",
        kind == DisturbanceKind.CasingBinds ? "The casing has jammed." : string.Empty,
        TooLate(kind));

    /// <summary>What a countdown does while something is moved: only a swap makes it wait.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="swaps">Whether it is a swap.</param>
    /// <param name="key">The key that answers once the move is done, or null when the move does not bring the answer.</param>
    public static string CountdownMovingWhy(DisturbanceKind kind, bool swaps, string? key) => Join(
        Counts(kind) + (swaps ? ", but waits while you swap." : ", and does not wait."),
        key is null ? string.Empty : $"Then press {key}.");

    /// <summary>What helps when the answer is not to be had: the quiet way has no disturbance.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="others">Whether someone else works the step, and so chooses the way.</param>
    public static string CountdownNoAnswerWhy(DisturbanceKind kind, bool others) =>
        Counts(kind) + (others ? ". Warn the one who works."
            : kind == DisturbanceKind.CasingBinds ? ". Roll the wheel to quiet, and it comes loose."
            : ". Roll the wheel to quiet, and it stops.");

    /// <summary>"Pick up the cell pack".</summary>
    public static string PickUp(ThingKind kind) => "Pick up the " + CrateLook.Name(kind);

    /// <summary>"3.8 kg", from the game's own label.</summary>
    public static string Weight(CrateRecipe recipe) => CrateLook.Label(recipe).Split(", ")[^1];

    /// <summary>What a thing is for.</summary>
    public static string PickUpWhy(ThingKind kind) => Join(
        kind switch
        {
            ThingKind.Pack or ThingKind.Cassette => "It holds power for your lamp.",
            ThingKind.Tool => "It stops the alarm in a silo's lock.",
            ThingKind.Torch => "It frees your cut when a silo's shell jams.",
            ThingKind.Suit => "You can wear it.",
            _ => string.Empty,
        },
        "It goes in your backpack, which B opens.");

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

    /// <summary>"The valley buoy hears you" or "Player 2 sees you".</summary>
    public static string Notices(Notice notice)
    {
        var who = notice.Who == NoticedBy.Buoy ? SensorText.Name(notice.Id) : Text($"Player {notice.Id}");
        return Capital(who) + " " + SensorText.Verb(notice.By);
    }

    /// <summary>What helps against being noticed. A player goes by distance and pace alone; a hill counts for a buoy.</summary>
    /// <param name="notice">Who notices, and by what.</param>
    /// <param name="working">The way one works in, or null when one does not.</param>
    public static string NoticesWhy(Notice notice, WorkWay? working)
    {
        var sees = (notice.By & (Channels.Heat | Channels.Light)) != 0;
        if (notice.Who == NoticedBy.Player)
        {
            return sees
                ? Text($"Move away. Beyond {Signature.CloseRangeCm / CentimetresPerMetre} m you go unnoticed if you stand still.")
                : Text($"Stand still. They notice walking {Noticed(Movement.Walking)} m away and running {Noticed(Movement.Running)} m away.");
        }

        return sees ? "Put a hill between you and the buoy."
            : working == WorkWay.Quiet ? "It is your work. Let go, and it goes silent."
            : working is { } way ? "It is your work. " + Wheel(way)
            : "Slow down, or put a hill between you and the buoy.";
    }

    /// <summary>What the lock on a target is. The game's word is "lock", which is a door's too, so it is explained.</summary>
    public static string TargetWhy(byte place) =>
        Text($"Your lock: how well you aim at Player {place}. Higher hits harder. It grows faster when they move.");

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
        way == WorkWay.Quiet ? "Roll the wheel: faster is louder." : "Roll the wheel: slower is quieter.";

    // Read the Lock and Brace change nothing in the rules yet, and the screen does not promise what they do not do.
    private static string Does(ToolAbility ability) => ability switch
    {
        ToolAbility.FreezeTheCounter => "Stops the lock's clock before its alarm.",
        ToolAbility.CoolTheCut => "Frees your torch when the casing jams it.",
        _ => "Has no use yet.",
    };

    private static string Counts(DisturbanceKind kind) =>
        kind == DisturbanceKind.CasingBinds ? "The casing has jammed" : "The lock counts down to an alarm";

    private static string TooLate(DisturbanceKind kind) => kind == DisturbanceKind.CasingBinds
        ? "Too late, and the step starts over."
        : Text($"Too late, and an alarm is heard {Metres(Disturbances.AlarmSound)} m away for {Disturbances.AlarmSeconds} s.");

    private static bool GroundCarries(WorkStep step) => step.Vibration > step.Sound;

    private static long Metres(int strength) => Sensing.ReachCm(strength, 100) / CentimetresPerMetre;

    private static int Noticed(Movement movement) => Signature.NoticeRangeCm(movement) / CentimetresPerMetre;

    private static int Up(int amount, int unit) => (amount + unit - 1) / unit;

    private static string Capital(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    private static string Sentence(string? words) => words is null ? string.Empty : Capital(words) + ".";

    private static string Join(params string[] sentences) => string.Join(' ', sentences.Where(s => s.Length > 0));

    private static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
