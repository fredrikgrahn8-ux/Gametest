using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>One moment for the bench to show.</summary>
/// <param name="Name">Its name.</param>
/// <param name="State">What the client would know.</param>
/// <param name="More">Whether Alt is held in it.</param>
public sealed record GuiScene(string Name, GuiState State, bool More = false)
{
    /// <summary>For a moment beside the twelve: which of them it stands on the still of, by its index.</summary>
    public int Still { get; init; }
}

/// <summary>
/// The twelve moments that the tests and the bench measure. That the fast way breaks the lock and that the lift takes two
/// are as in #120.
/// </summary>
public static partial class GuiStates
{
    private static readonly Carried TorchInHand = new(GearThings.CuttingTorch, GearPlace.Tool);
    private static readonly Carried ToolInBag = new(GearThings.TestTool, GearPlace.None);
    private static readonly Carried ToolInHand = new(GearThings.TestTool, GearPlace.Tool);
    private static readonly Carried Cassette = new(CellThings.Cassette, GearPlace.None, 7000);

    private static readonly GuiState AtTheLock = new()
    {
        InHand = GuiWords.AbilitiesOf(ThingKind.Tool),
        Carried = [ToolInHand, TorchInHand with { Place = GearPlace.None }],
        Silo = new SiloHere(1, WorkWay.Fast, Silo.Ore) { BreaksLock = true },
    };

    private static readonly GuiState Combat = new() { InHand = GuiWords.Carbine(0, 6), Target = new(2, 72) };

    /// <summary>The twelve, in the plan's order.</summary>
    public static IReadOnlyList<GuiScene> All { get; } =
    [
        new("empty hands", new GuiState()),
        new("carbine at rest", new GuiState { InHand = GuiWords.Carbine(0, 0) }),
        new("heard by the buoy", new GuiState { InHand = GuiWords.Carbine(0, 0), Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Right) }),
        new("a thing to pick up", new GuiState { Thing = GearThings.CuttingTorch }),
        new("the wrong tool in hand", AtTheLock with { InHand = GuiWords.AbilitiesOf(ThingKind.Torch), Carried = [TorchInHand, ToolInBag] }),
        new("the silo's lock", AtTheLock),
        new("working", AtTheLock with { Silo = AtTheLock.Silo! with { Working = true, SecondsDone = 9 } }),
        new("the lock counts", AtTheLock with { Silo = AtTheLock.Silo! with { Working = true, SecondsDone = 17 }, Countdown = new(DisturbanceKind.LockCountdown, 8) }),
        new("the lift needs a second hand", AtTheLock with { Silo = new SiloHere(3, WorkWay.Fast, 900) { NeedsTwo = true } }),
        new("combat", Combat),
        new("the bag", new GuiState { BagOpen = true, Carried = [ToolInHand, TorchInHand with { Place = GearPlace.None }, Cassette], ChosenSlot = 0 }),
        new("Alt held in combat", Combat, true),
    ];

    /// <summary>
    /// The moments that the match brings beside the twelve: two at the silo, the lock's repair, what the game says for a
    /// moment, and the player's own state. They keep the same numbers, and the owner's list of twelve is not theirs.
    /// </summary>
    public static IReadOnlyList<GuiScene> InTheMatch { get; } =
    [
        new("your comrade is at the casing", new GuiState { Silo = Two(0, 0, 1) }) { Still = 4 },
        new("two steps at once", new GuiState { Silo = Two(2, 0b001, 0b010) with { Working = true, SecondsDone = 9 } }) { Still = 4 },
        new("a step is free for your comrade", AtTheLock with { Silo = Two(1, 0b001, 0) }) { Still = 5 },
        new("your comrade's lock counts", AtTheLock with { Silo = Two(2, 0b001, 0b010) with { Working = true, SecondsDone = 9 }, Countdown = TheirLock }) { Still = 7 },
        new("your comrade's lock counts, tool in the bag", new GuiState { Carried = [ToolInBag], Silo = Two(2, 0b001, 0b010) with { Working = true, SecondsDone = 9 }, Countdown = TheirLock }) { Still = 7 },
        new("your comrade has left the casing jammed", new GuiState { Silo = Two(0, 0, 0) with { BegunByOther = true, SecondsDone = 15 }, Countdown = TheirCut, E = EHeld.Waits }) { Still = 7 },
        new("your comrade has left the lock counting, tool in hand", AtTheLock with { Silo = Two(1, 0b001, 0) with { BegunByOther = true, SecondsDone = 17 }, Countdown = TheirLock, E = EHeld.Waits }) { Still = 7 },
        new("the lock counts, and you are too far away", AtTheLock with { Silo = Two(1, 0b001, 0b010) with { Pause = JobPause.OutOfReach }, Countdown = TheirLock }) { Still = 7 },
        new("the lock counts in the window that is left", AtTheLock with { Silo = Two(1, 0b001, 0b100) with { Working = true, SecondsDone = 17, HeldForYou = true }, Countdown = new(DisturbanceKind.LockCountdown, 8), KeysElsewhere = true }) { Still = 7 },
        new("your comrade let go beside you while it counts", new GuiState { Silo = Beside(Two(0, 0, 0) with { BegunByOther = true, SecondsDone = 15 }), Countdown = TheirCut }) { Still = 7 },
        new("your comrade's lock stands still, and you work your own step", new GuiState { Silo = Two(2, 0b001, 0) with { Working = true, SecondsDone = 9 }, Countdown = TheirLock }) { Still = 6 },
        new("your comrade's lock counts, and someone is marked", new GuiState { InHand = [GuiWords.AimedShot(0)], Target = new(9, 72), Silo = Two(1, 0b001, 0b010) with { Pause = JobPause.OutOfReach }, Countdown = TheirLock }) { Still = 5 },
        new("your comrade has begun it, and E is still down", AtTheLock with { Silo = Two(1, 0b001, 0) with { BegunByOther = true, SecondsDone = 9 }, E = EHeld.Waits }) { Still = 5 },
        new("the lift, you wait", new GuiState { Silo = Lift(0) with { Pause = JobPause.SecondHand } }) { Still = 8 },
        new("the lift, your comrade waits", new GuiState { Silo = Lift(0b1000) }) { Still = 8 },
        new("the lift, together", new GuiState { Silo = Lift(0b1000) with { NeedsTwo = false, Working = true, SecondsDone = 5 } }) { Still = 8 },
        new("your comrade is at the lock without its tool", new GuiState { Carried = [ToolInBag], Silo = Two(1, 0b001, 0b010) with { Pause = JobPause.OtherHand }, Comrade = new(2, ThingKind.Tool) }) { Still = 5 },
        new("the server asks for a new press", new GuiState { Silo = Two(2, 0b001, 0) with { BegunByOther = true, SecondsDone = 9, Pause = JobPause.PressAgain } }) { Still = 4 },
        new("the ore is yours", new GuiState { Silo = Two(4, 0b1111, 0) with { Holds = 450, Ore = 0 }, Ore = 450, Word = new(WordKind.OreTaken, 450), Goal = Home }) { Still = 8 },
        new("the ore is yours, and some is left", new GuiState { Silo = Two(4, 0b1111, 0) with { Holds = 475, Ore = 25 }, Ore = 475, Carried = [ToolInBag, TorchInHand with { Place = GearPlace.None }], Word = new(WordKind.OreTaken, 475) { Left = 25 } }) { Still = 8 },
        new("room for what is left", new GuiState { Silo = Two(4, 0b1111, 0) with { Holds = 475, Ore = 25 }, Ore = 475, Carried = [ToolInBag], Thing = GearThings.CuttingTorch, Goal = Home }) { Still = 8 },
        new("the ore is yours, and the lock is broken", new GuiState { Silo = Mend(0, WorkWay.Fast), Ore = 450, Carried = [ToolInHand], Goal = Home }) { Still = 8 },
        new("held for you", new GuiState { Silo = Two(1, 0b001, 0) with { Working = true, SecondsDone = 9, HeldForYou = true }, KeysElsewhere = true }) { Still = 6 },
        new("the other window has the keys, and this one is heard", new GuiState { Silo = Two(0, 0, 0), KeysElsewhere = true, IsHeard = true, Carried = [TorchInHand] }) { Still = 5 },
        new("the lock is broken", new GuiState { Silo = Mend(0, WorkWay.Fast), Carried = [ToolInHand] }) { Still = 5 },
        new("the repair's last step without its tool", new GuiState { Silo = Mend(2, WorkWay.Fast) }) { Still = 5 },
        new("the lock is mended", new GuiState { Silo = Mend(3, WorkWay.Safe) with { Lock = LockRepair.Mended(0) } }) { Still = 5 },
        new("it goes by itself", new GuiState { Silo = Two(0, 0, 0) with { Way = WorkWay.Safe, Working = true, SecondsDone = 20, ByItself = true } }) { Still = 4 },
        new("it does not go by itself", new GuiState { Silo = Two(3, 0b111, 0) with { NeedsTwo = true }, Word = new(WordKind.NotByItself, (int)SafelyReason.NeedsTwo, Silo.Steps[3]) }) { Still = 8 },
        new("refused", new GuiState { Word = new(WordKind.Refused, (int)ThingRefusal.NothingGoesThere) }) { Still = 0 },
        new("hit in combat", Combat with { Word = new(WordKind.Hit, 26), Suit = new(34, BodyState.Healthy), AimedAt = new(100, (GuiSide.Left, 60)) }) { Still = 9 },
        new("someone aims, and the suit is worn", new GuiState { AimedAt = new(50, null), Suit = new(74, BodyState.Healthy) }) { Still = 2 },
        new("the suit is spent", new GuiState { Suit = new(0, BodyState.Healthy) }) { Still = 2 },
        new("the casing, torch in hand", new GuiState { Silo = Two(0, 0, 0), Carried = [TorchInHand] }) { Still = 4 },
        new("the casing without its torch", new GuiState { Silo = Two(0, 0, 0) }) { Still = 4 },
        new("the lamp and the keys", new GuiState { InHand = GuiWords.AbilitiesOf(ThingKind.Tool), Lamp = new(LampIs.On, 28), Suit = new(100, BodyState.Healthy), Walks = false, OtherKeys = GuiMatch.OtherKeys }) { Still = 2 },
        new("the server is silent", new GuiState { Word = new(WordKind.Silent, 12) }) { Still = 0 },
        new("the server is silent for long", new GuiState { Word = new(WordKind.Silent, 95) }) { Still = 0 },
        .. BesideTheBag,
        .. InTown,
        .. WhereOneFell,
        .. OfLeaving,
        .. InAFight,
        .. AfterAClick,
    ];

    /// <summary>The moments with the silo open beside the bag, and with something that is thrown away.</summary>
    public static IReadOnlyList<GuiScene> BesideTheBag =>
    [
        new("the silo open", BesideTheSilo) { Still = 10 },
        new("the silo open, a thing in the bag chosen", BesideTheSilo with { ChosenSlot = 1 }) { Still = 10 },
        new("the silo open, and nothing in it", BesideTheSilo with { Beside = new(BesideKind.Silo, []), ChosenSlot = 0 }) { Still = 10 },
        new("a thing held", BesideTheSilo with { ChosenSlot = 1, HeldSlot = 1 }) { Still = 10 },
        new("asks, with Confirm and Decline", BesideTheSilo with { ChosenSlot = 1, ThrowsAway = new(1, CellThings.Cassette, 1, 7_000) }) { Still = 10 },
    ];

    // After the lift: 25 ore left, a torch that somebody put there, and a pile of cell packs.
    private static GuiState BesideTheSilo => new()
    {
        BagOpen = true,
        Silo = Two(4, 0b1111, 0) with { Holds = 100, Ore = 25, Inside = 4 },
        Carried = [ToolInHand, TorchInHand with { Place = GearPlace.None }, Cassette],
        Ore = 100,
        Beside = new(BesideKind.Silo, [new(Spots.BoxFirst, null, 25, 0), new(Spots.BoxFirst - 1, GearThings.CuttingTorch, 1, 0), new(Spots.BoxFirst - 2, CellThings.Pack, 3, 500) { AllWh = 1_500 }]),
        ChosenSlot = Spots.BoxFirst,
    };

    /// <summary>The moments of a world with a fight, in their own order.</summary>
    public static IReadOnlyList<GuiScene> InAFight =>
    [
        new("in a fight, ready", Fight) { Still = 9 },
        new("in a fight, in the pause", Fight with { InHand = [GuiWords.ControlledBurst(2, Harm), GuiWords.CoveringFire(2, 2, HeavyHarm)] }) { Still = 9 },
        new("in a fight, the suit is spent", Fight with { Suit = new(0, BodyState.Damaged) }) { Still = 9 },
        new("in a fight, refused at a run", Fight with { Suit = new(74, BodyState.Healthy), Word = new(WordKind.NotFired, (int)FightRefusal.Runs) }) { Still = 9 },
        new("in a fight, a hit has just taken of the suit", Fight with { Suit = new(66, BodyState.Healthy) { Stood = 74 } }) { Still = 9 },
        new("in a fight, someone begins to aim", Fight with { AimedAt = new(50, null) }) { Still = 9 },
        new("in a fight, they still aim", Fight with { AimedAt = new(100, null) { Rests = true } }) { Still = 9 },
        new("in a fight, someone takes aim", Fight with { AimedAt = TakesAim }) { Still = 9 },
        new("in a fight, someone takes aim, and nobody is marked", Fight with { AimedAt = TakesAim with { From = (GuiSide.Left, 20) }, Target = null, Word = new(WordKind.NotFired, (int)FightRefusal.NobodyMarked) }) { Still = 9 },
        new("in a fight, you can only walk", Fight with { Suit = new(42, BodyState.Healthy) { OnlyWalks = true }, InHand = [GuiWords.ControlledBurst(2, Harm), GuiWords.CoveringFire(6, 2, HeavyHarm)] }) { Still = 9 },
        new("in a fight, an aim that was refused", Fight with { Word = new(WordKind.NotFired, (int)FightRefusal.Moves) }) { Still = 9 },
        new("in a fight, the salvager has raised the weapon", Fight with { Target = new(Watch.Place, 72), AimedAt = new(50, null), Notice = new(NoticedBy.Player, Watch.Place, Channels.Light, GuiSide.Ahead) }) { Still = 9 },
        new("in a fight, he is behind something thin", Fight with { Target = new(2, 72) { Cover = Covered.Thin } }) { Still = 9 },
        new("in a fight, both have good cover", Fight with { Target = new(2, 72) { Cover = Covered.Solid }, Suit = new(74, BodyState.Healthy) { Cover = Covered.Solid }, AimedAt = new(50, null) }) { Still = 9 },
        new("in a fight, he is hidden", Fight with { Target = new(2, 72) { Cover = Covered.Hidden }, Suit = new(100, BodyState.Healthy) { Cover = Covered.Hidden } }) { Still = 9 },
        new("in a fight, both in cover, and you can only walk", Fight with { Target = new(2, 72) { Cover = Covered.Thin }, Suit = new(42, BodyState.Healthy) { OnlyWalks = true, Cover = Covered.Solid } }) { Still = 9 },
        new("in a fight, refused at work", Fight with
        {
            InHand = [GuiWords.ControlledBurst(0, Harm) with { HandsBusy = true }, GuiWords.CoveringFire(0, 2, HeavyHarm) with { HandsBusy = true }],
            Silo = Two(0, 0, 0) with { Working = true, SecondsDone = 9 },
            Word = new(WordKind.NotFired, (int)FightRefusal.HandsBusy),
        }) { Still = 4 },
    ];

    /// <summary>The moments with something that a click has marked: far off and in reach, and with the bag and the silo open, a person beside it.</summary>
    public static IReadOnlyList<GuiScene> AfterAClick =>
    [
        new("a thing is marked, out of reach", new GuiState { Marked = AThing }) { Still = 3 },
        new("a thing is marked, in reach beside the work", AtTheLock with { Thing = GearThings.CuttingTorch, Marked = AThing, MarkedIsInReach = true }) { Still = 3 },
        new("the silo is marked, beside a thing", new GuiState { Silo = new(0, WorkWay.Fast, Silo.Ore), Thing = GearThings.CuttingTorch, Marked = new(PointedKind.Silo), MarkedIsInReach = true }) { Still = 4 },
        new("a person and a thing are marked, and the bag is open", All[10].State with { Marked = AThing, Target = new(2, 72) }) { Still = 9 },
        new("a person and a thing are marked, and the silo is open", BesideTheSilo with { Marked = AThing, Target = new(2, 72) }) { Still = 9 },
    ];

    private static Pointed AThing => new(PointedKind.Thing, 1);

    // Figures of the picture's own, unlike those of cluster/fight.json, which the match has.
    private static string Harm => GuiWords.HarmOf(harmTenths: 210, variesPerMille: 330);

    private static string HeavyHarm => GuiWords.HarmOf(harmTenths: 900, variesPerMille: 330);

    private static GuiState Fight => new() { InFight = true, OneIsBurst = true, InHand = [GuiWords.ControlledBurst(0, Harm), GuiWords.CoveringFire(0, 2, HeavyHarm)], Target = new(2, 72), Suit = new(100, BodyState.Healthy) };

    private static AimedAt TakesAim => new(100, null) { TakesAim = (1, 1.0) };

    private static Goal Home => new(GoalIs.Deliver, GuiSide.Behind, 1_480);

    private static Countdown TheirCut => new(DisturbanceKind.CasingBinds, null) { Comrades = true };

    private static Countdown TheirLock => new(DisturbanceKind.LockCountdown, null) { Comrades = true };

    private static SiloHere Two(int step, int done, int comrades) => new(step, WorkWay.Fast, Silo.Ore) { Party = new(done, comrades, true) };

    private static SiloHere Beside(SiloHere silo) => silo with { Party = silo.Party! with { InReach = true } };

    private static SiloHere Lift(int comrades) => Two(3, 0b111, comrades) with { NeedsTwo = true };

    private static SiloHere Mend(int step, WorkWay way) =>
        new(step, way, 0) { Job = JobKind.Repair, Lock = new(0, 100), Party = new((1 << step) - 1, 0, true) };
}
