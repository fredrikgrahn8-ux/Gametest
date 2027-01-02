using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>What the client knows that bears on the screen. Everything left out is not there.</summary>
public sealed record GuiState
{
    /// <summary>The two abilities of what is in hand, keys 1 and 2; empty for empty hands.</summary>
    public IReadOnlyList<AbilityNow> InHand { get; init; } = [];

    /// <summary>Whether 1 is <i>Controlled Burst</i> now, somebody marked or not: in a world with a fight, where it is nothing else's.</summary>
    public bool OneIsBurst { get; init; }

    /// <summary>Whether the world has a fight: how much a hit took is shown by the suit's line there and not said, nor how many more there is room for.</summary>
    public bool InFight { get; init; }

    /// <summary>Whether the abilities in hand changed in the last two seconds.</summary>
    public bool InHandChanged { get; init; }

    /// <summary>Everything carried, in hand and worn too, with the place of each.</summary>
    public IReadOnlyList<Carried> Carried { get; init; } = [];

    /// <summary>What lies in which slot of the bag, in the slots' order. Left out it is as <see cref="BagSlots"/> puts what is carried, in its order.</summary>
    public IReadOnlyList<BagSlotHere> Slots { get; init; } = [];

    /// <summary>The square chosen in the open bag or beside it, by <see cref="Spots"/>, or null for none.</summary>
    public int? ChosenSlot { get; init; }

    /// <summary>What stands open beside the bag, or null when it is shut.</summary>
    public BesideHere? Beside { get; init; }

    /// <summary>The things on their way into the bag out of what stands beside it, which the server counts as in it.</summary>
    public IReadOnlyList<CrateRecipe> ComesOver { get; init; } = [];

    /// <summary>The square of the bag or beside it that is held, or null.</summary>
    public int? HeldSlot { get; init; }

    /// <summary>What the question is about, whether it is to be thrown away for good, or null when nothing is asked.</summary>
    public BagSlotHere? ThrowsAway { get; init; }

    /// <summary>What is asked of a square, how many of it are to go over, or null; its square is the chosen one then.</summary>
    public StackAsk? Asks { get; init; }

    /// <summary>The square that what hangs at the pointer is of, and how much of it hangs; or null. That square is the chosen one then.</summary>
    public (int Spot, int Count)? Hangs { get; init; }

    /// <summary>The thing on its way to another place, or null.</summary>
    public Coming? Coming { get; init; }

    /// <summary>Whether the bag is open, or in its place the locker or the bank (<see cref="TownHere.Open"/>).</summary>
    public bool BagOpen { get; init; }

    /// <summary>The thing within reach to pick up, or null.</summary>
    public CrateRecipe? Thing { get; init; }

    /// <summary>The silo, when it is within reach, or null.</summary>
    public SiloHere? Silo { get; init; }

    /// <summary>The comrade within reach who can need what E gives them, or null.</summary>
    public ComradeHere? Comrade { get; init; }

    /// <summary>How it is with the call for help while the player is down; null for one who is up, and where nobody can call.</summary>
    public DistressHere? Distress { get; init; }

    /// <summary>What the player fell by and when it stands up, while it is down where one practises; null for one who is up, and in any other world.</summary>
    public TrialHere? Trial { get; init; }

    /// <summary>The way out and how it goes, and how long one who has just come back must wait; null when there is nothing of it to say.</summary>
    public GuiLeaving? Leaving { get; init; }

    /// <summary>Whether the window has no connection and offers the way back in, and how it came to be; null when it does not.</summary>
    public GuiOut? Out { get; init; }

    /// <summary>The backpack that somebody left within reach, or null.</summary>
    public BackpackHere? Backpack { get; init; }

    /// <summary>Where the player's own backpack lies, or null.</summary>
    public BackpackLies? OwnBackpack { get; init; }

    /// <summary>The place at the outpost within reach, or null.</summary>
    public TownHere? Town { get; init; }

    /// <summary>The loose ore that is carried.</summary>
    public int Ore { get; init; }

    /// <summary>The cells on the player's account, in watt-hours.</summary>
    public long CellsWh { get; init; }

    /// <summary>The zone the player is in, or null in a world without zones.</summary>
    public byte? Zone { get; init; }

    /// <summary>What there is to do next, or null.</summary>
    public Goal? Goal { get; init; }

    /// <summary>Whether the outpost has said that nobody there takes ore any more: the buyer has no cells, and the order is filled.</summary>
    public bool NobodyBuys { get; init; }

    /// <summary>What the evening has given, or null before anything was sold.</summary>
    public EveningSum? Evening { get; init; }

    /// <summary>The time of day, "18:04", or null.</summary>
    public string? Clock { get; init; }

    /// <summary>What is said of the comrade who is asked to come along, or null.</summary>
    public ComradeSays? ComradeSays { get; init; }

    /// <summary>How the key E is held.</summary>
    public EHeld E { get; init; }

    /// <summary>The countdown, or null.</summary>
    public Countdown? Countdown { get; init; }

    /// <summary>Whether the player's own alarm sounds, set off at the lock.</summary>
    public bool AlarmSounds { get; init; }

    /// <summary>How the night and the weather change how far one is heard and felt.</summary>
    public ChannelPercents Conditions { get; init; } = ChannelPercents.Neutral;

    /// <summary>Who notices the player, or null.</summary>
    public Notice? Notice { get; init; }

    /// <summary>A shot or an alarm of others that the player hears, or null.</summary>
    public HeardHere? Heard { get; init; }

    /// <summary>The buoy of the line that the player passes and that does not notice them, as the server tells, or null.</summary>
    public Unnoticed? Unnoticed { get; init; }

    /// <summary>Who aims at the player, as the helmet warns, or null.</summary>
    public AimedAt? AimedAt { get; init; }

    /// <summary>The marked target, or null.</summary>
    public Target? Target { get; init; }

    /// <summary>What a click has marked that is no person, wherever it is; nothing for none.</summary>
    public Pointed Marked { get; init; }

    /// <summary>Whether it is so near that E can be for it (<see cref="GuiMatch.IsInReach"/>).</summary>
    public bool MarkedIsInReach { get; init; }

    /// <summary>
    /// Whether the player is in a fight now: one is marked, one aims at the player, whether that is still said or not, or the suit or the body is not
    /// whole. It is so only where the world has a fight.
    /// </summary>
    public bool FightIsOn => InFight && (Target is not null || AimedAt is not null || (Suit is { } suit && (suit.Suit < Condition.Fresh.Suit || suit.Body != BodyState.Healthy)));

    /// <summary>What the game says for a moment, or null.</summary>
    public Word? Word { get; init; }

    /// <summary>Whether that window can hand them over with a key; else a click here is what is left.</summary>
    public bool CanHandOver { get; init; } = true;

    /// <summary>Whether another window has the keys: then nothing on this screen is to be pressed now.</summary>
    public bool KeysElsewhere { get; init; }

    /// <summary>Whether this window is the one that is heard, although the other has the keys (<see cref="HeardWindow"/>).</summary>
    public bool IsHeard { get; init; }

    /// <summary>The suit and the body, or null when they are not known.</summary>
    public SuitNow? Suit { get; init; }

    /// <summary>The lamp when it is wanted on, or null.</summary>
    public LampNow? Lamp { get; init; }

    /// <summary>Whether the calm walk is chosen, and not the jog; null when it is not known.</summary>
    public bool? Walks { get; init; }

    /// <summary>Whether it was chosen in the last two seconds.</summary>
    public bool PaceChanged { get; init; }

    /// <summary>The keys that no card names, for Alt.</summary>
    public IReadOnlyList<(string Key, string Does)> OtherKeys { get; init; } = [];
}

/// <summary>An ability of what is in hand.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Does">What it does, in one sentence.</param>
/// <param name="ReadyInSeconds">The seconds until it is ready, 0 when it is.</param>
public sealed record AbilityNow(string Name, string Does, int ReadyInSeconds = 0)
{
    /// <summary>What a hit with it takes, in a world with a fight, or null; said with Alt.</summary>
    public string? Harm { get; init; }

    /// <summary>Whether it waits for the hands, which are at work: it is dark then, and nobody knows for how long. Never so for a tool's own.</summary>
    public bool HandsBusy { get; init; }
}

/// <summary>A carried thing.</summary>
/// <param name="Recipe">The thing's recipe.</param>
/// <param name="Place">Where it is; none for in the bag.</param>
/// <param name="ChargeWh">Its charge in watt-hours.</param>
public sealed record Carried(CrateRecipe Recipe, GearPlace Place, int ChargeWh = 0);

/// <summary>A filled slot of the bag as the screen needs it.</summary>
/// <param name="Index">Which slot, counted from 0; of what stands beside the bag by <see cref="Spots"/>.</param>
/// <param name="Recipe">The recipe of the first thing in it, which is the one that a key moves; null for ore.</param>
/// <param name="Count">How many things lie in it, or how much ore.</param>
/// <param name="ChargeWh">The charge of the first thing in watt-hours.</param>
public sealed record BagSlotHere(int Index, CrateRecipe? Recipe, int Count, int ChargeWh)
{
    /// <summary>The charge of all that lies in it in watt-hours.</summary>
    public long AllWh { get; init; } = ChargeWh;

    /// <summary>Whether the cell that the lamp draws from is among them, which cannot be thrown away.</summary>
    public bool FeedsLamp { get; init; }

    /// <summary>How many of the things in it may go along with the player beside those that do (<see cref="Locker.MostAlong"/>); null when that is not asked, as for the bag's own.</summary>
    public int? GoAlong { get; init; }

    /// <summary>The slots with what is known of the things in them.</summary>
    /// <param name="slots">What lies where.</param>
    /// <param name="inBag">The things that lie there.</param>
    /// <param name="lampsCell">The id of the cell that the lamp draws from, 0 for none.</param>
    internal static IReadOnlyList<BagSlotHere> Of(IReadOnlyList<BagSlot> slots, IReadOnlyList<ThingCarried> inBag, int lampsCell = 0) =>
        [.. slots.Select(s => s.Kind is null ? new BagSlotHere(s.Index, null, s.Ore, 0) : OfThings(s, inBag.First(t => t.Id == s.Ids[0]), inBag) with { FeedsLamp = s.Ids.Contains(lampsCell) })];

    private static BagSlotHere OfThings(BagSlot slot, ThingCarried first, IReadOnlyList<ThingCarried> inBag) =>
        new(slot.Index, first.Recipe, slot.Ids.Count, first.ChargeWh) { AllWh = inBag.Where(t => slot.Ids.Contains(t.Id)).Sum(t => (long)t.ChargeWh) };
}

/// <summary>What stands open beside the bag.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Slots">What lies in which of its squares, by <see cref="Spots"/>: all the ore in the first, and the things after it.</param>
public sealed record BesideHere(BesideKind Kind, IReadOnlyList<BagSlotHere> Slots)
{
    /// <summary>Whether a press on <see cref="Spots.TakeAll"/> would move something now, and nothing of the player's own is on its way (<see cref="GuiMatch.ToTakeAll"/>).</summary>
    public bool TakesAll { get; init; }

    /// <summary>Why what lies there stays, when nothing of it may go; none while the button is there, or something of the player's own is on its way.</summary>
    public RestStays Stays { get; init; }
}

/// <summary>Why not all of what lies somewhere goes into the bag.</summary>
[Flags]
public enum RestStays : byte
{
    /// <summary>All of it goes, or it is not said why it does not.</summary>
    None = 0,

    /// <summary>It weighs more than the bag holds.</summary>
    TooHeavy = 1,

    /// <summary>Every slot is taken.</summary>
    NoSlot = 2,

    /// <summary>Enough of the player's own goes along already.</summary>
    Along = 4,
}

/// <summary>A carried thing on its way to another place, most often a tool to the hand.</summary>
/// <param name="Tool">The thing.</param>
/// <param name="SecondsLeft">The seconds left.</param>
public sealed record Coming(ThingKind Tool, int SecondsLeft)
{
    /// <summary>Where it goes; none for into the bag.</summary>
    public GearPlace To { get; init; } = GearPlace.Tool;

    /// <summary>Whether it changes places with what is in the hand. Only then do work and countdown wait.</summary>
    public bool Swaps { get; init; }
}

/// <summary>The silo as one stands at it.</summary>
/// <param name="StepsDone">The step one is at, counted from 0; the number of steps when the silo is open.</param>
/// <param name="Way">The chosen way.</param>
/// <param name="Ore">The ore in it, below 0 when it is not known.</param>
public sealed record SiloHere(int StepsDone, WorkWay Way, int Ore)
{
    /// <summary>The seconds worked into the step, as they count in <see cref="Way"/>.</summary>
    public int SecondsDone { get; init; }

    /// <summary>Whether the player is working it now.</summary>
    public bool Working { get; init; }

    /// <summary>What holds up the work; another hand on the silo is <see cref="JobPause.OtherHand"/>.</summary>
    public JobPause Pause { get; init; }

    /// <summary>
    /// Whether the step has work by someone else in it, so that it starts over for this player. True while the other
    /// works as well as after.
    /// </summary>
    public bool BegunByOther { get; init; }

    /// <summary>Whether the way chosen breaks the lock.</summary>
    public bool BreaksLock { get; init; }

    /// <summary>Whether the step takes two and the second person is not at it yet. Both hold E.</summary>
    public bool NeedsTwo { get; init; }

    /// <summary>Where the step's disturbance stands. Once answered or gone off it does not come again in the step.</summary>
    public DisturbancePhase Phase { get; init; }

    /// <summary>The job: opening the silo, or mending its lock.</summary>
    public JobKind Job { get; init; }

    /// <summary>The silo's own figures, which decide what can happen: a lock worn far enough has no alarm left.</summary>
    public SiloNumbers Numbers { get; init; } = Silo.Numbers;

    /// <summary>Who does what, or null when it is not told.</summary>
    public Party? Party { get; init; }

    /// <summary>Whether the work goes on by itself, safely (K).</summary>
    public bool ByItself { get; init; }

    /// <summary>Whether someone is seen so near that they would hear the step's safe way: no safe run begins then.</summary>
    public bool SomeoneHears { get; init; }

    /// <summary>Whether the window goes on holding for the player who went to the other one.</summary>
    public bool HeldForYou { get; init; }

    /// <summary>How many things lie in it.</summary>
    public int Inside { get; init; }

    /// <summary>The ore the player holds: 0 for none, null when it is not told.</summary>
    public int? Holds { get; init; }

    /// <summary>The lock as it is now, or null when it is not told.</summary>
    public Durability? Lock { get; init; }

    /// <summary>The steps of the job.</summary>
    public IReadOnlyList<JobStep> Steps => Job == JobKind.Repair ? LockRepair.Steps : Silo.Steps;

    /// <summary>Whether no step is left.</summary>
    public bool Finished => StepsDone >= Steps.Count;

    /// <summary>What can happen in the step in the way chosen, or null.</summary>
    public Disturbance? CanHappen => Job == JobKind.Repair
        ? Disturbances.InLockRepair(StepsDone, Way, Numbers)
        : Disturbances.In(StepsDone, Way, Numbers);

    /// <summary>Whether a comrade is at the player's own step.</summary>
    public bool ComradeIsHere => Party is { } party && (party.ComradesSteps & (1 << StepsDone)) != 0;
}

/// <summary>Who does what at the silo.</summary>
/// <param name="DoneSteps">The steps done, a bit for each.</param>
/// <param name="ComradesSteps">The steps a comrade holds, a bit for each.</param>
/// <param name="Near">Whether a comrade stands at the silo, busy or not.</param>
public sealed record Party(int DoneSteps, int ComradesSteps, bool Near)
{
    /// <summary>Whether another player stands within reach of the silo, with a hand on it or not.</summary>
    public bool InReach { get; init; }
}

/// <summary>A comrade within reach whose step can need what the player has packed.</summary>
/// <param name="Place">The comrade's place, as in "Player 2".</param>
/// <param name="Gives">What is given.</param>
public sealed record ComradeHere(byte Place, ThingKind Gives);

/// <summary>A countdown that must be answered.</summary>
/// <param name="Kind">What counts.</param>
/// <param name="SecondsLeft">The seconds left, or null when they are not known: the server tells no one how far another has come.</param>
public sealed record Countdown(DisturbanceKind Kind, int? SecondsLeft)
{
    /// <summary>Whether it is in a comrade's step. Anyone at the silo can answer it.</summary>
    public bool Comrades { get; init; }
}

/// <summary>Who can notice the player.</summary>
public enum NoticedBy
{
    /// <summary>A buoy.</summary>
    Buoy,

    /// <summary>Another player.</summary>
    Player,
}

/// <summary>The side something comes from, as the player looks.</summary>
public enum GuiSide
{
    /// <summary>The left.</summary>
    Left,

    /// <summary>The right.</summary>
    Right,

    /// <summary>Ahead.</summary>
    Ahead,

    /// <summary>Behind.</summary>
    Behind,
}

/// <summary>Someone notices the player.</summary>
/// <param name="Who">A buoy or a player.</param>
/// <param name="Id">The buoy's id or the player's place.</param>
/// <param name="By">By what; none is no notice.</param>
/// <param name="Side">From which side.</param>
public sealed record Notice(NoticedBy Who, byte Id, Channels By, GuiSide Side);

/// <summary>What the player hears of others, as ears would tell.</summary>
/// <param name="IsShot">Whether it is a shot; else it is an alarm.</param>
/// <param name="Side">From which side it comes.</param>
/// <param name="Metres">About how far off, as the server rounds it.</param>
public sealed record HeardHere(bool IsShot, GuiSide Side, int Metres);

/// <summary>A buoy that the server watches the player with, and that does not notice them.</summary>
/// <param name="Id">The buoy's id.</param>
/// <param name="Side">From which side it is.</param>
/// <param name="Metres">How far off.</param>
public sealed record Unnoticed(byte Id, GuiSide Side, int Metres);

/// <summary>The marked target.</summary>
/// <param name="Place">The target's place, as in "Player 2".</param>
/// <param name="LockPercent">The lock's quality, 0 to 100.</param>
public sealed record Target(byte Place, int LockPercent);

/// <summary>Someone aims at the player.</summary>
/// <param name="Percent">How far the aim has come.</param>
/// <param name="From">From which side and how many metres away, or null for a helmet that does not tell.</param>
public sealed record AimedAt(int Percent, (GuiSide Side, int Metres)? From)
{
    /// <summary>Whether it has been said for as long as it is said in a fight (<see cref="AimWarnings"/>), although they still aim. No other world reads it.</summary>
    public bool Rests { get; init; }

    /// <summary>Who takes aim for a heavy shot at the player, by the place, 0 when it is not known, and the seconds until it goes; null when nobody does. It never rests.</summary>
    public (byte Place, double SecondsLeft)? TakesAim { get; init; }
}

/// <summary>The suit and the body behind it.</summary>
/// <param name="Suit">What is left of the suit, 100 to 0.</param>
/// <param name="Body">The body.</param>
public sealed record SuitNow(int Suit, BodyState Body)
{
    /// <summary>What was left before what has just gone of it (<see cref="SuitLine"/>), or null when nothing has. It is shown in a world with a fight.</summary>
    public int? Stood { get; init; }

    /// <summary>How far the piece that has gone still reaches, between the two; null for all of it.</summary>
    public double? Reaches { get; init; }

    /// <summary>Whether a heavy hit holds the player to the walk for now.</summary>
    public bool OnlyWalks { get; init; }
}

/// <summary>What the lamp does.</summary>
public enum LampIs
{
    /// <summary>It shines.</summary>
    On,

    /// <summary>It is about to.</summary>
    Lighting,

    /// <summary>No cell is carried.</summary>
    NoCell,

    /// <summary>The cells carried are empty.</summary>
    Empty,
}

/// <summary>The lamp when it is wanted on.</summary>
/// <param name="Is">What it does.</param>
/// <param name="LeftWh">What the cell it draws from has left, in watt-hours.</param>
public sealed record LampNow(LampIs Is, int LeftWh = 0);

/// <summary>What the game can say for a moment, the most important last.</summary>
public enum WordKind
{
    /// <summary>The game has gone over to a plainer look by itself (<see cref="LookChoice"/>).</summary>
    Plainer,

    /// <summary>The look that the player has gone over to with the key; the number is the <see cref="LandLook"/>.</summary>
    Look,

    /// <summary>Something beside the game went wrong, such as the second window closing; the old screen says what.</summary>
    Trouble,

    /// <summary>The bag was asked for while the hands work.</summary>
    BagAtWork,

    /// <summary>An action was refused; the number is the <see cref="ThingRefusal"/>.</summary>
    Refused,

    /// <summary>A shot did not go; the number is the <see cref="Logic.Fights.FightRefusal"/>.</summary>
    NotFired,

    /// <summary>The work does not go on by itself; the number is the <see cref="SafelyReason"/>.</summary>
    NotByItself,

    /// <summary>What came of a press at the outpost, in <see cref="Word.Told"/>.</summary>
    Deal,

    /// <summary>A buoy calls that it notices another, in <see cref="Word.Calls"/>.</summary>
    BuoyCalls,

    /// <summary>The line of listening buoys is near (<see cref="LineAhead"/>).</summary>
    BuoysAhead,

    /// <summary>The player's own backpack no longer lies where it lay, and it was somebody else who emptied it.</summary>
    BackpackGone,

    /// <summary>What came of a press at a backpack, in <see cref="Word.Emptied"/>.</summary>
    Emptied,

    /// <summary>The player woke in the outpost; the number is 1 when a backpack lies where they fell.</summary>
    Woke,

    /// <summary>All are whole again after a fall where one practises.</summary>
    WholeAgain,

    /// <summary>The player has come back where they logged out, or where their body was left.</summary>
    BackHere,

    /// <summary>A hit; the number is what it took of the suit.</summary>
    Hit,

    /// <summary>The player is down.</summary>
    Down,

    /// <summary>The game cannot go on, and the old screen says why.</summary>
    Fault,

    /// <summary>The ground is being made.</summary>
    MakingGround,

    /// <summary>The game looks for its server.</summary>
    Connecting,

    /// <summary>The server has said nothing for a while; the number is the seconds.</summary>
    Silent,

    /// <summary>There is no connection, and nothing tries for one; the number is 1 when there never was one, and 2 when a newer window has the player.</summary>
    Lost,
}

/// <summary>What the game says for a moment.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Number">Its number, as the kind says.</param>
/// <param name="Step">The step it is about, for a safe run.</param>
public sealed record Word(WordKind Kind, int Number = 0, JobStep? Step = null)
{
    /// <summary>What came of a press at the outpost.</summary>
    public Told? Told { get; init; }

    /// <summary>The place of the player it is about, as in "Player 2"; 0 when it is about none, or not known.</summary>
    public byte Place { get; init; }

    /// <summary>The buoy's call.</summary>
    public BuoyCalls? Calls { get; init; }

    /// <summary>What came of a press at a backpack.</summary>
    public Emptied? Emptied { get; init; }

    /// <summary>Whether it is read by one who lies there: the word of a silent server is another then.</summary>
    public bool OverOneWhoLies { get; init; }

    /// <summary>What stopped the rest when it was said, for <see cref="WordKind.Emptied"/> (<see cref="DistressFacts.NoMore"/>); null to ask the bag as it is.</summary>
    public BackpackFit? NoMore { get; init; }
}

/// <summary>What is said of the comrade who is asked to come along (<see cref="ComradeTalk"/>).</summary>
/// <param name="Title">What the comrade does.</param>
/// <param name="Fact">How far behind, or why; empty for nothing.</param>
/// <param name="IsNews">Whether it is worth saying now: not while all goes well and the comrade is near.</param>
public sealed record ComradeSays(string Title, string Fact, bool IsNews)
{
    /// <summary>The key that asks for it, or empty.</summary>
    public string Key { get; init; } = string.Empty;
}
