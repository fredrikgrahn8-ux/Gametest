using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>
/// The words for two at the silo, for the lock's repair, and for what the game says for a moment: the AI's draft of 23
/// December 2026. That two do different steps at once is said wherever a second person could expect to help with the same.
/// </summary>
public static partial class GuiWords
{
    /// <summary>A comrade holds the step, and one hand is what it takes.</summary>
    public const string ComradeIsAtIt = "your comrade is at it";

    /// <summary>A comrade holds the lift and waits for the player.</summary>
    public const string ComradeWaits = "your comrade waits";

    /// <summary>The player holds the lift alone.</summary>
    public const string WaitsForComrade = "waits for your comrade";

    /// <summary>Why it waits.</summary>
    public const string WaitsForComradeWhy = "Only the lift takes two: you both hold [E] here at the silo.";

    /// <summary>What holding together asks.</summary>
    public const string TogetherWhy = "Both hold [E] to the end. If one lets go, it waits.";

    /// <summary>The window holds on for the player who left it.</summary>
    public const string HeldForYou = "goes on for you";

    /// <summary>How it is let go.</summary>
    public const string HeldForYouWhy = "You go on working here while you play in the other window. Click here to stop.";

    /// <summary>The way of a safe run.</summary>
    public const string ByItself = "by itself";

    /// <summary>What a safe run does and what stops it.</summary>
    public const string ByItselfWhy = "Look around: it goes on alone, the safe way, until something happens. [K] stops it.";

    /// <summary>What K does before a safe run.</summary>
    public const string AllByItself = "Do it all safely, by itself";

    /// <summary>What K does during one.</summary>
    public const string StopByItself = "Stop it";

    /// <summary>A step that is done.</summary>
    public const string StepDone = "done";

    /// <summary>The player's own step.</summary>
    public const string StepYours = "you";

    /// <summary>A comrade's step.</summary>
    public const string StepComrades = "your comrade";

    /// <summary>The lift with both at it.</summary>
    public const string StepBoth = "both of you";

    /// <summary>A step that a comrade at the silo can begin now.</summary>
    public const string StepForComrade = "your comrade can";

    /// <summary>A step that can be begun now, with no one there for it.</summary>
    public const string StepFree = "free for a comrade";

    /// <summary>A step for two.</summary>
    public const string StepTakesTwo = "needs you both";

    /// <summary>A step that waits for others.</summary>
    public const string StepLater = "later";

    /// <summary>What the lock's repair costs it in the fast way, once it is known.</summary>
    public const string WeakensLock = "weaker";

    /// <summary>The lock is mended.</summary>
    public const string LockMended = "The lock is mended";

    /// <summary>What mending leaves.</summary>
    public static string LockMendedWhy { get; } = Text($"It was {LockRepair.Whole.Max} at most when it was new. Fast work leaves less.");

    /// <summary>The other lifted the ore.</summary>
    public const string ComradeHolds = "your comrade holds the ore";

    /// <summary>Someone's lock on the player: their aim.</summary>
    public const string AimsAtYou = "Someone aims at you";

    /// <summary>What helps against it: no one can mark, or hit, from farther away.</summary>
    public static string AimsAtYouWhy { get; } =
        Text($"The better their aim, the more a hit hurts. Get more than {Gametest.Logic.AimedShot.RangeCm / CentimetresPerMetre} m away.");

    /// <summary>The keys go elsewhere: to the other window, or to another program.</summary>
    public const string KeysElsewhere = "This window has no keys";

    /// <summary>How they come here.</summary>
    /// <param name="handsOver">Whether the windows can hand them over with a key.</param>
    /// <param name="isHeard">Whether this window is the one that is heard all the same, which is turned off where the keys are.</param>
    public static string KeysElsewhereWhy(bool handsOver, bool isHeard = false) =>
        (handsOver ? "Press [F1] in the other window, or click." : "Click here.") + (isHeard ? " This window is heard. [N] in the other window turns that off." : string.Empty);

    /// <summary>The same in few words, for one who knows them, while this window is the one that is heard: where the keys are, and where the sound. In one line, for two cover too much of a small window.</summary>
    public const string KeysThereSoundHere = "Keys there: [F1], sound here: [N] there.";

    /// <summary>The number of a <see cref="WordKind.Lost"/> when there never was a connection.</summary>
    public const int NeverAnswered = 1;

    /// <summary>From how many seconds of silence a server's fall takes longer than it should.</summary>
    public const int LongSilenceSeconds = 30;

    /// <summary>"lock 10 weaker".</summary>
    public static string WeakensLockFull(int by) => Text($"lock {by} weaker");

    /// <summary>"70 of at most 80".</summary>
    public static string LockNow(Durability now) => Text($"{now.Now} of at most {now.Max}");

    /// <summary>"you hold 450 ore".</summary>
    public static string YouHold(int ore) => Text($"you hold {ore} ore");

    /// <summary>A step in a word or two: "the lock", "the ore tank".</summary>
    public static string StepShort(JobKind job, int step) => (job, step) switch
    {
        (JobKind.Breaching, 0) => "The casing",
        (JobKind.Breaching, 1) => "The lock",
        (JobKind.Breaching, 2) => "The ore tank",
        (JobKind.Breaching, _) => "The lift",
        (_, 0) => "The cover",
        (_, 1) => "The springs",
        _ => "The test",
    };

    /// <summary>"Your comrade: the lock".</summary>
    public static string ComradeDoes(JobKind job, int step) => "Your comrade: " + Lower(StepShort(job, step));

    /// <summary>"Your comrade can do the ore tank".</summary>
    public static string ComradeCanDo(JobKind job, int step) => "Your comrade can do " + Lower(StepShort(job, step));

    /// <summary>How two share the job.</summary>
    public static string StepsWhy(JobKind job) => job == JobKind.Repair
        ? "One person mends it, a step at a time. The other keeps watch."
        : "The ore tank can be freed while the lock is opened: one person each.";

    /// <summary>What to do while a comrade is at the only step there is.</summary>
    public static string ComradeIsAtItWhy(SiloHere silo) => (silo.Job, silo.StepsDone) switch
    {
        (JobKind.Repair, _) => "One person mends at a time. Keep watch meanwhile.",
        (_, 0) => "One person does this. Then you do different steps at once: one the lock, one the ore tank.",
        _ => "One person does this. Then you lift together.",
    };

    /// <summary>What a step of the lock's repair is, what can happen in it, and what the wheel does.</summary>
    public static string RepairWhy(int step, WorkWay way, DisturbanceKind happens, string? lacks) => Join(
        (step, happens) switch
        {
            (_, DisturbanceKind.LockCountdown) => Join("Halfway, its alarm countdown starts.", lacks is null ? string.Empty : Capital(lacks) + " packed."),
            (0, _) => "The lock is broken. Three steps mend it.",
            (1, _) => "Mended, it is never as good as new.",
            _ => "The last step.",
        },
        Wheel(way));

    /// <summary>"Suit 74".</summary>
    public static string Suit(int left) => Text($"Suit {Math.Clamp(left, 0, Condition.Fresh.Suit)} %");

    /// <summary>The body when it is not whole, or null.</summary>
    /// <param name="body">The body.</param>
    /// <param name="inFight">Whether the world has a fight.</param>
    public static string? Body(BodyState body, bool inFight = false) => body switch
    {
        BodyState.Damaged when inFight => "damaged",
        BodyState.Downed when inFight => "downed",
        BodyState.Damaged => "you are hurt",
        BodyState.Downed => "you are down",
        _ => null,
    };

    /// <summary>A heavy hit holds the player to the walk.</summary>
    public const string OnlyWalks = "you can only walk";

    /// <summary>"Player 1 takes aim": for a heavy shot at the player, which goes in a second or so.</summary>
    /// <param name="place">Whose, 0 when it is not known.</param>
    public static string TakesAim(byte place) => NameFirst(place) + " takes aim";

    /// <summary>"1.0 s", for what is over in a moment.</summary>
    /// <param name="seconds">The seconds left.</param>
    public static string Tenths(double seconds) => Text($"{seconds:0.0} s");

    /// <summary>The danger that one who is hurt is still told of.</summary>
    public const string OneMoreHit = "one more hit downs you";

    /// <summary>The same once the suit is spent and the body is whole.</summary>
    public const string TwoMoreHits = "two more hits down you";

    /// <summary>A hit on the player; in a fight there is no more to it.</summary>
    public const string YouAreHit = "You are hit";

    /// <summary>What a hit with an ability takes, and in words what chance does to it: "21, a third more or less by chance".</summary>
    /// <param name="ability">The ability's figures.</param>
    /// <param name="fight">The fight's.</param>
    public static string HarmOf(FightAbilityFigures ability, FightFigures fight)
    {
        ArgumentNullException.ThrowIfNull(ability);
        ArgumentNullException.ThrowIfNull(fight);
        return HarmOf(ability.HarmTenths, fight.HarmVariesPerMille);
    }

    /// <summary>The same, of the two figures that it is made of.</summary>
    /// <param name="harmTenths">What an ordinary hit takes, in tenths of a point.</param>
    /// <param name="variesPerMille">How much more or less it may do, in thousandths of that.</param>
    internal static string HarmOf(int harmTenths, int variesPerMille)
    {
        var harm = Text($"{harmTenths / 10m:0.#}");
        return variesPerMille switch
        {
            0 => harm,
            >= 300 and <= 360 => harm + ", a third more or less by chance",
            _ => harm + Text($", {variesPerMille / 10m:0.#} % more or less by chance"),
        };
    }

    /// <summary>Why a shot did not go, where the player can do something about it; null for the rest, which the dark key tells.</summary>
    /// <param name="why">Why.</param>
    public static string? NotFired(FightRefusal why) => why switch
    {
        FightRefusal.Runs => "Not while you run",
        FightRefusal.NobodyMarked => "Nobody is marked",
        FightRefusal.HandsBusy => "Not while you work",
        FightRefusal.Moves => "Stand still to aim",
        FightRefusal.Broke => "You moved",
        FightRefusal.Stopped => "No clear shot",
        _ => null,
    };

    /// <summary>What the suit does. A hit that finds it spent takes the body one step down; in a fight the body takes what the suit cannot.</summary>
    /// <param name="suit">The suit and the body.</param>
    /// <param name="inFight">Whether the world has a fight.</param>
    public static string SuitWhy(SuitNow suit, bool inFight = false) => suit switch
    {
        { Body: BodyState.Downed } => "You cannot move or work.",

        // After what is said of the cover "it" would be the cover.
        { Suit: <= 0, Cover: not Covered.Open } when inFight => CoverWhy(suit.Cover, isYours: true) + " The suit is spent. The body takes the hits.",
        { Cover: not Covered.Open } when inFight => CoverWhy(suit.Cover, isYours: true) + " The suit takes the hits, then the body does.",
        { Suit: <= 0 } when inFight => "It is spent. The body takes the hits.",
        _ when inFight => "It takes the hits. When it is spent, the body takes them.",
        { Body: BodyState.Damaged } => "One more hit and you are down.",
        { Suit: <= 0 } => "It is spent. Two more hits take you down.",
        _ => "It takes the hits. When it is spent, two more take you down.",
    };

    /// <summary>What a touch of X chose.</summary>
    public static string Pace(bool walks) => walks ? "Walk" : "Jog";

    /// <summary>What is chosen, beside the key.</summary>
    public static string PaceNow(bool walks) => walks ? "you walk" : "you jog";

    /// <summary>The lamp, by whether it shines.</summary>
    public static string Lamp(LampNow lamp) => lamp.Is is LampIs.On or LampIs.Lighting ? "Lamp on" : "Lamp out";

    /// <summary>What it draws from, or why it does not shine.</summary>
    public static string LampFact(LampNow lamp) => lamp.Is switch
    {
        LampIs.On => Text($"{lamp.LeftWh} Wh left"),
        LampIs.Lighting => "lighting",
        LampIs.Empty => "the cells are empty",
        _ => "no cell in your backpack",
    };

    /// <summary>"on your left, 60 m".</summary>
    public static string WhereAndHowFar(GuiSide side, int metres) => Text($"{Where(side)}, {metres} m");

    /// <summary>A shot of another's, far off.</summary>
    public const string HearsShot = "You hear a shot";

    /// <summary>An alarm that is not of the silo where the player stands.</summary>
    public const string HearsAlarm = "You hear an alarm";

    /// <summary>"about 500 m away", or "less than 400 m away" for the nearest that the server tells apart (<see cref="Hearing.HeardSounds"/>).</summary>
    public static string About(int metres) => metres <= Hearing.HeardSounds.NearestMetres ? "less than 400 m away" : Text($"about {metres} m away");

    /// <summary>What the game says for a moment, or null when it has no words for it.</summary>
    /// <param name="word">The word.</param>
    /// <param name="noMore">Why no more ore goes into the backpack, for what is left at the lift.</param>
    public static (string Title, IReadOnlyList<string> Facts, string? Why)? Said(Word word, BackpackFit noMore = BackpackFit.Fits) => word.Kind switch
    {
        WordKind.Refused => Refusal((ThingRefusal)word.Number) is { } no ? (no, RefusalFacts((ThingRefusal)word.Number), null) : null,
        WordKind.BagAtWork => ("The backpack stays closed while you work", [], null),
        WordKind.NotByItself => WhyNotByItself(word) is { } reason ? ("It does not go by itself", [reason], word.Number == (int)SafelyReason.PressAgain ? "Press [K] again to take it over: it starts over." : "Press [K] to try again later.") : null,
        WordKind.OreTaken when word.Left > 0 => TookAtTheLift(word, TooMuchOre(noMore)),
        WordKind.OreTaken => (Capital(YouHold(word.Number)), [], "Those who lift share the ore."),
        WordKind.Deal => Deal(word.Told, word.Place),
        WordKind.BuoyCalls => Calls(word.Calls),
        WordKind.BuoysAhead => BuoysAhead,
        WordKind.NotFired => NotFired((FightRefusal)word.Number) is { } why ? (why, [], null) : null,
        WordKind.Hit => (YouAreHit, [Text($"suit −{word.Number} %")], Text($"No shot reaches farther than {Gametest.Logic.AimedShot.RangeCm / CentimetresPerMetre} m: get away.")),
        WordKind.Emptied => Came(word.Emptied),
        WordKind.Woke => Woke(word.Number),
        WordKind.WholeAgain => (WholeAgain, [], null),
        WordKind.BackHere => (BackHere, [], null),
        WordKind.BackpackGone => ("Somebody has emptied the backpack you left", [], null),
        WordKind.Down => (YouAreDown, [], "You cannot move or work. You stay down."),
        WordKind.Plainer => ("The land is drawn plainer now", [], "The picture was slow. Press [F4] to have it as it was."),
        WordKind.Look => Drawn((LandLook)word.Number) is { } drawn ? (drawn, [Text($"look {word.Number + 1} of {LandLooks.Round.Count}")], null) : null,
        WordKind.Trouble => ("Something went wrong", [], "Press [F3] to read what."),
        WordKind.Fault => ("The game cannot go on", [], "Press [F3] to read why."),
        WordKind.MakingGround => ("Making the ground", [], null),
        WordKind.Connecting => ("Looking for the server", [], null),
        WordKind.Silent => ("The server is silent", [Seconds(word.Number)], word.Number < LongSilenceSeconds
            ? Text($"{(word.OverOneWhoLies ? "Another" : "Stay: another")} takes over, most often within {LongSilenceSeconds} s.{(word.OverOneWhoLies ? string.Empty : " You keep what you carry.")}")
            : "This is long. It can take ten minutes: wait, or start again."),
        _ when word.Number == NeverAnswered => ("No server answers", [], "The game has stopped trying. See that the server is on, then start the game again."),
        _ when word.Number == InAnotherWindow => (Capital(AgainText.OlderWindow), [], null),
        _ => ("The connection is lost", [], "The game does not try again by itself. Press [F3] to read why."),
    };

    private static (string Title, IReadOnlyList<string> Facts, string? Why) TookAtTheLift(Word word, string? why) => (
        Text($"You took {word.Number} ore"),
        [Text($"{word.Left} {(word.Left == 1 ? "is" : "are")} left{(why is null ? string.Empty : ": " + why)}")],
        why is null ? null : "Make room and take it, or come back.");

    // The key never goes to the old look: that is only what is left when the highland cannot be drawn, and the log says why.
    private static string? Drawn(LandLook look) => look switch
    {
        LandLook.Rich => "The land is drawn in full",
        LandLook.Middle => "The land is drawn plainer",
        LandLook.Cheap => "The land is drawn plainest",
        _ => null,
    };

    /// <summary>The facts of a word for one who has read its explanation. Where there is not room for all, the cost and the reason go before what one sees.</summary>
    public static IReadOnlyList<string> FactsOnceKnown(Word word, IReadOnlyList<string> facts) =>
        StillSaid(word) is not { } still ? facts
        : word.Kind is WordKind.Emptied || (word.Kind == WordKind.NotByItself && word.Number == (int)SafelyReason.PressAgain) ? [still]
        : [.. facts, still];

    /// <summary>What a word still says to one who has read its explanation: the way out, the way on, or what that costs. Null where the title says it, and where the explanation is how things work.</summary>
    public static string? StillSaid(Word word) => word.Kind switch
    {
        WordKind.Deal => (ToldWhat?)word.Told?.What switch
        {
            ToldWhat.OrderIsYours => "silo " + ToTheSilo,
            ToldWhat.OrderIsTaken => "anyone can deliver",
            ToldWhat.OrderIsFilled => SellThere,
            _ => null,
        },
        WordKind.Silent => word.Number < LongSilenceSeconds ? (word.OverOneWhoLies ? "another takes over" : "stay: another takes over") : "wait, or start again",
        WordKind.Lost when word.Number == NeverAnswered => "start the game again",

        // Said only where nobody can call for help or stands up by themselves, and there one who comes back is still down.
        WordKind.Down => "you stay down",
        WordKind.NotByItself when word.Number == (int)SafelyReason.PressAgain => "a new press starts it over",
        WordKind.Emptied => WhyNotAll(word.Emptied),
        WordKind.Trouble => "F3 says what",
        WordKind.Fault => "F3 says why",
        _ => null,
    };

    private static string? Refusal(ThingRefusal refusal) => refusal switch
    {
        ThingRefusal.OutOfReach => "Nothing within reach",
        ThingRefusal.TooHeavy => "Too heavy for the backpack",
        ThingRefusal.NoSlot => "No free slot in the backpack",
        ThingRefusal.NotYours => "You do not carry that",
        ThingRefusal.NotFree => "It is not free now",
        ThingRefusal.NoOneToGive => "No one near to give it to",
        ThingRefusal.DoesNotGoThere => "It does not go there",
        ThingRefusal.PlaceTaken => "That place is taken",
        ThingRefusal.Busy => "Your hands are busy",
        ThingRefusal.NothingGoesThere => "You carry nothing for that",
        ThingRefusal.NotInHand => "It is not in your hand",
        ThingRefusal.NoSuchAbility => "It cannot do that",
        ThingRefusal.EnoughAlong => "Only two things go with you",
        ThingRefusal.NothingSealed => "Only a full, sealed cell is taken",
        ThingRefusal.TooFewCells => "Too few cells on your account",
        ThingRefusal.NoCasing => "The vault has no such cell left",
        ThingRefusal.NoSlotBeside => "No free slot in the silo",
        _ => null,
    };

    // What to do about it, where the title does not say it.
    private static IReadOnlyList<string> RefusalFacts(ThingRefusal refusal) =>
        refusal is ThingRefusal.TooHeavy or ThingRefusal.NoSlot ? ["make room first"] : [];

    // The player who stopped it, or took over by hand, is told nothing new.
    private static string? WhyNotByItself(Word word) => (SafelyReason)word.Number switch
    {
        SafelyReason.NotAtSilo => "step closer",
        SafelyReason.OtherHand => ComradeIsAtIt,
        SafelyReason.Clock => "an alarm or a countdown runs",
        SafelyReason.Heard => word.Step is { } step ? Text($"someone can hear, within {Safely.HearingCm(step) / CentimetresPerMetre} m") : "someone can hear",
        SafelyReason.Disturbance => "a countdown began",
        SafelyReason.NeedsTwo => "the lift takes two",
        SafelyReason.PressAgain => "your comrade has begun this step",
        _ => null,
    };

    private static string Lower(string text) => char.ToLowerInvariant(text[0]) + text[1..];
}
