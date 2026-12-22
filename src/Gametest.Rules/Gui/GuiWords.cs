using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;

namespace Gametest.Rules.Gui;

/// <summary>
/// The quiet screen's words, all in one place: the AI's first draft of 22 December 2026. Names, times, distances and
/// prices come from the rules and from the words the game has.
/// </summary>
public static class GuiWords
{
    private const int CentimetresPerMetre = 100;
    private const string HoldAndWheel = "Hold to work. Roll the wheel for another way.";

    /// <summary>What someone holds the work up with.</summary>
    public const string SomeoneElse = "someone else is working";

    /// <summary>Why the work waits for someone else.</summary>
    public const string SomeoneElseWhy = "Only one can work at a time. Keep watch meanwhile.";

    /// <summary>The work needs a still body.</summary>
    public const string StandStill = "stand still";

    /// <summary>Why one stands still.</summary>
    public const string StandStillWhy = "The work waits while you move.";

    /// <summary>The step takes two.</summary>
    public const string NeedsTwo = "needs two people";

    /// <summary>What the lock's fast way costs.</summary>
    public const string BreaksLock = "breaks the lock";

    /// <summary>The silo's job is done.</summary>
    public const string SiloOpen = "The silo is open";

    /// <summary>The step starts from its beginning, since someone else left it half done.</summary>
    public const string Again = "again";

    /// <summary>Why the hands are busy.</summary>
    public const string ComingWhy = "Your hands are busy until then.";

    /// <summary>The bag's name.</summary>
    public const string Bag = "Backpack";

    /// <summary>Why one opens the bag.</summary>
    public const string BagWhy = "What you pack is what you can answer with.";

    /// <summary>A bag with nothing in it.</summary>
    public const string BagEmpty = "empty";

    /// <summary>An ability that can be used now.</summary>
    public const string Ready = "ready";

    /// <summary>The abilities of a tool in hand, always ready.</summary>
    /// <param name="tool">The kind.</param>
    /// <returns>Its abilities in key order; none for a kind without.</returns>
    public static IReadOnlyList<AbilityNow> AbilitiesOf(ThingKind tool) =>
        [.. ToolAbilities.Of(tool).Select(a => new AbilityNow(AbilityText.Name(a), Does(a)))];

    /// <summary>The carbine's two abilities, named in the concept (7.4) and not yet in the game.</summary>
    /// <param name="burstReadyIn">The seconds until the first is ready.</param>
    /// <param name="coverReadyIn">The seconds until the second is ready.</param>
    /// <returns>The two.</returns>
    public static IReadOnlyList<AbilityNow> Carbine(int burstReadyIn, int coverReadyIn) =>
    [
        new("Controlled Burst", "Hits hard once your lock is full.", burstReadyIn),
        new("Covering Fire", "Keeps heads down and lowers their lock.", coverReadyIn),
    ];

    /// <summary>The places nothing fills yet: the first one's key, what they are, and why they are empty.</summary>
    public static IReadOnlyList<(string Key, string Title, string Why)> EmptyPlaces { get; } =
    [
        ("3", "3 and 4 are empty", "They come with modules for your suit."),
        ("5", "5 to 8 are empty", "They come with chips."),
    ];

    /// <summary>"30 s".</summary>
    public static string Seconds(int seconds) => Text($"{seconds} s");

    /// <summary>"takes 4 s".</summary>
    public static string Takes(int seconds) => Text($"takes {seconds} s");

    /// <summary>"72 %".</summary>
    public static string Percent(int percent) => Text($"{percent} %");

    /// <summary>"heard 150 m".</summary>
    public static string Heard(WorkStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return Text($"heard {Metres(step.Sound)} m");
    }

    /// <summary>"felt 120 m" when the ground carries the step farther than the air, else null.</summary>
    public static string? Felt(WorkStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return step.Vibration > step.Sound ? Text($"felt {Metres(step.Vibration)} m") : null;
    }

    /// <summary>"loses 100 ore": the start of the game's own price, without its share.</summary>
    public static string Price(int ore) => JobText.Price(ore).Split(',')[0];

    /// <summary>"no cutting torch".</summary>
    public static string No(ThingKind tool) => "no " + CrateLook.Name(tool);

    /// <summary>"900 ore inside".</summary>
    public static string OreInside(int ore) => Text($"{ore} ore inside");

    /// <summary>A step's name with a capital: "Bypass the lock".</summary>
    public static string Step(string name) => Capital(name);

    /// <summary>What a new player is told at a step.</summary>
    /// <param name="stepIndex">The step's index.</param>
    /// <param name="happens">What can happen in it in the chosen way.</param>
    /// <param name="noTool">"no breaching tool" when the card has no room for it, else null; it takes the place of what the step is for.</param>
    public static string StepWhy(int stepIndex, DisturbanceKind happens, string? noTool)
    {
        if (noTool is not null)
        {
            return Join(Sentence(noTool), CanHappen(happens, "The lock's"), HoldAndWheel);
        }

        var why = stepIndex switch
        {
            0 => "The ore is inside.",
            1 => "It guards the ore.",
            2 => "The ore is in it.",
            _ => "This is the last step.",
        };
        return Join(why, CanHappen(happens, "Its"), HoldAndWheel);
    }

    /// <summary>What a new player is told at a step for two; how far it is felt has its room here and not on the card.</summary>
    public static string NeedsTwoWhy(WorkStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return Join(
            step.Vibration > step.Sound ? Text($"Felt {Metres(step.Vibration)} m away.") : string.Empty,
            "Hold while a comrade holds the other side. Roll the wheel for another way.");
    }

    /// <summary>What a new player is told while working.</summary>
    public static string WorkingWhy(string? noTool) => Join(Sentence(noTool), "Keep holding. Let go to look around: nothing is lost.");

    /// <summary>What a new player is told about a step someone else left half done.</summary>
    public static string AgainWhy(string? noTool) => Join(Sentence(noTool), "Someone else left it half done, so it starts over. Hold to work.");

    /// <summary>"Take out the cutting torch".</summary>
    public static string TakeOut(ThingKind tool) => "Take out the " + CrateLook.Name(tool);

    /// <summary>Why the tool is taken out before the work.</summary>
    public static string TakeOutWhy(DisturbanceKind happens) =>
        Join(CanHappen(happens, "The lock's"), "This tool deals with it. Quiet work needs no tool: roll the wheel.");

    /// <summary>"Taking out the cutting torch".</summary>
    public static string TakingOut(ThingKind tool) => "Taking out the " + CrateLook.Name(tool);

    /// <summary>"The cutting torch is not packed".</summary>
    public static string NotPacked(ThingKind tool) => Text($"The {CrateLook.Name(tool)} is not packed");

    /// <summary>What counts and what it costs unanswered.</summary>
    public static string CountdownWhy(DisturbanceKind kind) =>
        $"{Counts(kind)} Too late, and {CountdownPrice(kind)}.";

    /// <summary>What a countdown does while a tool is on its way.</summary>
    public static string CountdownComingWhy(DisturbanceKind kind) => Counts(kind) + " It waits while your hands are busy.";

    /// <summary>What to do with a countdown whose tool is not there: the quiet way has no disturbance.</summary>
    public static string CountdownNoToolWhy(DisturbanceKind kind) =>
        $"{Counts(kind)} Roll the wheel to quiet, and it stops.";

    /// <summary>"Pick up the cell pack".</summary>
    public static string PickUp(ThingKind kind) => "Pick up the " + CrateLook.Name(kind);

    /// <summary>"3.8 kg", from the game's own label.</summary>
    public static string Weight(CrateRecipe recipe) => CrateLook.Label(recipe).Split(", ")[^1];

    /// <summary>What a thing is for.</summary>
    public static string PickUpWhy(ThingKind kind) => Join(
        kind switch
        {
            ThingKind.Pack or ThingKind.Cassette => "It holds power for your lamp.",
            ThingKind.Tool => "It stops a lock's alarm.",
            ThingKind.Torch => "It frees a cut that jams.",
            ThingKind.Suit => "You can wear it.",
            _ => string.Empty,
        },
        "It goes in your backpack.");

    /// <summary>"Give the cassette to Player 2".</summary>
    public static string Give(ThingKind kind, byte place) => Text($"Give the {CrateLook.Name(kind)} to Player {place}");

    /// <summary>What giving means.</summary>
    public const string GiveWhy = "Then they carry it, not you.";

    /// <summary>"The valley buoy hears you" or "Player 2 sees you".</summary>
    public static string Notices(Notice notice)
    {
        ArgumentNullException.ThrowIfNull(notice);
        var who = notice.Who == NoticedBy.Buoy ? SensorText.Name(notice.Id) : Text($"Player {notice.Id}");
        return Capital(who) + " " + SensorText.Verb(notice.By);
    }

    /// <summary>What helps against being noticed.</summary>
    /// <param name="by">By what one is noticed.</param>
    /// <param name="working">The way one works in, or null when one does not.</param>
    public static string NoticesWhy(Channels by, WorkWay? working) =>
        (by & (Channels.Heat | Channels.Light)) != 0 ? "Get behind something solid."
        : working == WorkWay.Quiet ? "It is your work. Let go, and it goes silent."
        : working is not null ? "It is your work. Roll the wheel to quiet."
        : "Slow down, or get something solid between you.";

    /// <summary>What the lock is.</summary>
    public static string TargetWhy(byte place) => Text($"Your lock on Player {place}. The fuller it is, the harder you hit.");

    /// <summary>The weight and volume carried: "5.8 of 30 kg, 53 of 65 l".</summary>
    public static string Load(IReadOnlyList<Carried> carried)
    {
        var line = BackpackText.Line([.. carried.Select(c => CrateMeasures.Of(c.Recipe))]);
        return line.Length == 0 ? BagEmpty : line["backpack ".Length..];
    }

    /// <summary>A thing's name with a capital: "Cutting torch".</summary>
    public static string Thing(ThingKind kind) => Capital(CrateLook.Name(kind));

    /// <summary>"7.25 of 10 kWh", or null for a thing that holds no charge.</summary>
    public static string? Charge(Carried thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        var line = BackpackText.Charges([thing.Recipe], [thing.ChargeWh]);
        return line.Length == 0 ? null : line[$"cells: {CrateLook.Name(CellThings.KindOf(thing.Recipe))} ".Length..];
    }

    /// <summary>What E does with a thing in the bag: "take in hand, 4 s", "put on, 10 s" or "put down".</summary>
    /// <param name="place">Where it goes, or none.</param>
    /// <param name="seconds">The seconds that takes.</param>
    public static string BagAction(GearPlace place, int seconds) =>
        place == GearPlace.None ? "put down"
        : GearPlaces.GroupOf(place) == GearGroup.Hands ? Text($"take in hand, {seconds} s")
        : Text($"put on, {seconds} s");

    // Read the Lock and Brace change nothing in the rules yet, and the screen does not promise what they do not do.
    private static string Does(ToolAbility ability) => ability switch
    {
        ToolAbility.FreezeTheCounter => "Stops a lock that counts toward an alarm.",
        ToolAbility.CoolTheCut => "Frees a cut that jams.",
        _ => "Has no use yet.",
    };

    private static string CanHappen(DisturbanceKind kind, string whose) => kind switch
    {
        DisturbanceKind.LockCountdown => whose + " alarm can start.",
        DisturbanceKind.CasingBinds => "The casing can jam.",
        _ => string.Empty,
    };

    private static string Counts(DisturbanceKind kind) => kind == DisturbanceKind.CasingBinds
        ? "The casing jams the cut."
        : Capital(DisturbanceText.Comes(kind)) + ".";

    // The lock's price is the game's own, with how far and how long; it does not depend on the step.
    private static string CountdownPrice(DisturbanceKind kind) => kind == DisturbanceKind.CasingBinds
        ? "the step starts over"
        : DisturbanceText.Consequence(kind, 1);

    private static long Metres(int strength) => Sensing.ReachCm(strength, 100) / CentimetresPerMetre;

    private static string Capital(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    private static string Sentence(string? words) => words is null ? string.Empty : Capital(words) + ".";

    private static string Join(params string[] sentences) => string.Join(' ', sentences.Where(s => s.Length > 0));

    private static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
