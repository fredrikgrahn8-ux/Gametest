using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>A carried thing as the client has it.</summary>
/// <param name="Id">Its id.</param>
/// <param name="Recipe">Its recipe.</param>
/// <param name="Place">Where it is; none for in the bag.</param>
/// <param name="ChargeWh">Its charge in watt-hours.</param>
public sealed record ThingCarried(int Id, CrateRecipe Recipe, GearPlace Place, int ChargeWh = 0);

/// <summary>Another player as the client has them.</summary>
/// <param name="Id">The player's id.</param>
/// <param name="Place">The preset's place, 0 when it is not known.</param>
/// <param name="XCm">East position in centimetres.</param>
/// <param name="ZCm">South position in centimetres.</param>
/// <param name="Notices">How the player is shown to take in the own player, or null.</param>
/// <param name="AimPercent">The player's aim at the own player as the helmet warns of it, 0 for no warning.</param>
public sealed record OtherSeen(int Id, byte Place, int XCm, int ZCm, Perception? Notices = null, int AimPercent = 0)
{
    /// <summary>
    /// The seconds until the heavy shot goes that the player takes aim for, at the own player; null while they take none
    /// (<see cref="Fights.AimTold.SecondsLeft"/>).
    /// </summary>
    public double? TakesAimSeconds { get; init; }

    /// <summary>The silo's step that the player is seen at, counted from 0, or null.</summary>
    public int? AtStep { get; init; }

    /// <summary>What the player is seen to have in the hands.</summary>
    public HandsHold Hands { get; init; }

    /// <summary>Whether the player lies there.</summary>
    public bool LiesDown { get; init; }

    /// <summary>Whether the player's body stands there to go: their window is gone, or they log out.</summary>
    public bool Leaves { get; init; }
}

/// <summary>
/// Everything the client knows that bears on the quiet screen, as the server's messages and the keys have left it:
/// <see cref="GuiMatch"/> makes the <see cref="GuiState"/> of it. Nothing of the engine is in it.
/// </summary>
public sealed record ClientSees
{
    /// <summary>The time now, in milliseconds, on the clock of the other times here.</summary>
    public long NowMs { get; init; }

    /// <summary>
    /// When the server last told of the world, or null when that is not known. Nothing is counted further than that: how
    /// work and countdowns go on in a server that is silent, no one knows. It must be told, and the client knows it.
    /// </summary>
    public required long? WorldAtMs { get; init; }

    /// <summary>The time to count the server's own things to.</summary>
    public long KnownToMs => Math.Min(NowMs, WorldAtMs ?? NowMs);

    /// <summary>The own east position in centimetres.</summary>
    public int XCm { get; init; }

    /// <summary>The own south position in centimetres.</summary>
    public int ZCm { get; init; }

    /// <summary>Which way the player looks, in degrees: 0 toward negative z, clockwise.</summary>
    public double LooksDegrees { get; init; }

    /// <summary>Whether the world has a silo.</summary>
    public bool HasSilo { get; init; }

    /// <summary>The newest job the server told, or null.</summary>
    public JobNow? Job { get; init; }

    /// <summary>When it came.</summary>
    public long JobAtMs { get; init; }

    /// <summary>How the key E is held. It must be told: without it a hold that is over looks as if it goes on.</summary>
    public required EHeld E { get; init; }

    /// <summary>The way the player wants.</summary>
    public WorkWay WayWanted { get; init; }

    /// <summary>Whether the window holds the work for the player who went to the other one.</summary>
    public bool HoldsOn { get; init; }

    /// <summary>Whether a key hands the keys over between the two windows.</summary>
    public bool CanHandOver { get; init; } = true;

    /// <summary>Whether another window has the keys.</summary>
    public bool KeysElsewhere { get; init; }

    /// <summary>Whether this window is the one that is heard, although the other has the keys (<see cref="HeardWindow"/>).</summary>
    public bool IsHeard { get; init; }

    /// <summary>Everything carried, in the server's order.</summary>
    public IReadOnlyList<ThingCarried> Carried { get; init; } = [];

    /// <summary>The thing on its way to another place, 0 for none.</summary>
    public int MovingId { get; init; }

    /// <summary>Where it goes; none for into the bag.</summary>
    public GearPlace MovingTo { get; init; }

    /// <summary>The turns it had left when that was told.</summary>
    public int MovingTurnsLeft { get; init; }

    /// <summary>When that was told.</summary>
    public long MovingAtMs { get; init; }

    /// <summary>When what is in hand changed last.</summary>
    public long InHandChangedAtMs { get; init; } = long.MinValue / 2;

    /// <summary>The own player's id, as the outpost's order names it.</summary>
    public int PlayerId { get; init; }

    /// <summary>Whether the world has the outpost.</summary>
    public bool HasOutpost { get; init; }

    /// <summary>The newest of the outpost, or null: it is told in town.</summary>
    public OutpostNow? Outpost { get; init; }

    /// <summary>The order as it was last told, also outside town, or null.</summary>
    public OrderNow? Order { get; init; }

    /// <summary>The newest of the order that there is.</summary>
    public OrderNow? OrderTold => Order ?? Outpost?.Order;

    /// <summary>What lies in the player's locker and what goes along (<see cref="OutpostText.LockerRows"/>).</summary>
    public IReadOnlyList<LockerRow> LockerRows { get; init; } = [];

    /// <summary>Whether the locker or the bank in reach is open.</summary>
    public bool RowsOpen { get; init; }

    /// <summary>The loose ore carried.</summary>
    public int Ore { get; init; }

    /// <summary>The cells on the account in watt-hours.</summary>
    public long CellsWh { get; init; }

    /// <summary>The zone, or null.</summary>
    public byte? Zone { get; init; }

    /// <summary>What the evening has given, or null before anything was sold.</summary>
    public EveningSum? Evening { get; init; }

    /// <summary>The time of day, or null.</summary>
    public string? Clock { get; init; }

    /// <summary>What is said of the comrade who comes along, or null.</summary>
    public ComradeSays? ComradeSays { get; init; }

    /// <summary>Whether the bag is open.</summary>
    public bool BagOpen { get; init; }

    /// <summary>What lies in which of its slots (<see cref="BagSlots"/>). Left out it is as they put what is carried, in its order.</summary>
    public IReadOnlyList<BagSlot> Slots { get; init; } = [];

    /// <summary>What the server last told of what stands open beside the bag, or that it is shut; null before anything is told. It counts for <see cref="GuiMatch.BesideSilentMs"/>, and with the bag open.</summary>
    public BesideNow? Beside { get; init; }

    /// <summary>When that was told.</summary>
    public long BesideAtMs { get; init; }

    /// <summary>What lies in which of the things' own squares there, counted from 0 (<see cref="BagSlots"/>, of <see cref="GuiMatch.ThingsBeside"/>). Left out it is as they put it, in the server's order.</summary>
    public IReadOnlyList<BagSlot> BesideSlots { get; init; } = [];

    /// <summary>Whether something of the player's own is on its way between the bag and what stands beside it (<see cref="CrossingLine.IsBusy"/>).</summary>
    public bool IsCrossing { get; init; }

    /// <summary>The things of it that are to come into the bag (<see cref="CrossingLine.ComesOver"/>).</summary>
    public IReadOnlyList<CrateRecipe> ComesOver { get; init; } = [];

    /// <summary>The ids of those that are to go out of the bag (<see cref="CrossingLine.GoesOut"/>).</summary>
    public IReadOnlyList<int> GoesOut { get; init; } = [];

    /// <summary>The square that is held (<see cref="BagHand.Held"/>), or null.</summary>
    public int? HeldSpot { get; init; }

    /// <summary>The square that is asked about, whether it is to be thrown away (<see cref="BagHand.Asked"/>), or null.</summary>
    public int? AskedSpot { get; init; }

    /// <summary>What is asked of a square, how many of it are to go over (<see cref="StackHand.Asks"/>), or null.</summary>
    public StackAsk? Asks { get; init; }

    /// <summary>What hangs at the pointer, of which square and how much (<see cref="StackHand.Hangs"/>), or null.</summary>
    public (int Spot, int Count)? Hangs { get; init; }

    /// <summary>The square chosen in the bag or beside it, by <see cref="Spots"/>; one where nothing lies is as the first where something does.</summary>
    public int ChosenSlot { get; init; }

    /// <summary>The things seen on the ground.</summary>
    public IReadOnlyList<ThingSeen> Things { get; init; } = [];

    /// <summary>The other players seen.</summary>
    public IReadOnlyList<OtherSeen> Others { get; init; } = [];

    /// <summary>The places of the players told of so far, seen now or not; null when nothing is kept of them.</summary>
    public PlacesTold? Places { get; init; }

    /// <summary>What the buoys notice of the own player.</summary>
    public IReadOnlyList<SensorNotice>? Buoys { get; init; }

    /// <summary>The alarm of others that is heard now, or null.</summary>
    public HeardSound? AlarmHeard { get; init; }

    /// <summary>The shot that was heard a moment ago, or null.</summary>
    public HeardSound? ShotHeard { get; init; }

    /// <summary>Whether it is still said that somebody aims (<see cref="AimWarnings"/>), when somebody does.</summary>
    public bool AimWarningStands { get; init; } = true;

    /// <summary>The marked player's id, 0 for none.</summary>
    public int TargetId { get; init; }

    /// <summary>What a click has marked that is no person (<see cref="ThingMark.Held"/>).</summary>
    public Pointed Marked { get; init; }

    /// <summary>The own aim at that player in whole percent.</summary>
    public int AimPercent { get; init; }

    /// <summary>When the own player last fired a shot that the rules allow.</summary>
    public long ShotAtMs { get; init; } = long.MinValue / 2;

    /// <summary>Whether the own hands are at work or in something, so that they fire nothing (<see cref="BusyHands"/>).</summary>
    public bool HandsBusy { get; init; }

    /// <summary>The own presses in a world with a fight, or null in every other.</summary>
    public FightKeys? Fight { get; init; }

    /// <summary>When 1 was last pressed for a countdown (<see cref="NumberKeys.SpentAtMs"/>): just after it fires no shot.</summary>
    public long OneSpentAtMs { get; init; } = long.MinValue / 2;

    /// <summary>Whether it is night.</summary>
    public bool Night { get; init; }

    /// <summary>The weather.</summary>
    public Weather Weather { get; init; }

    /// <summary>The own helmet.</summary>
    public HelmetKind Helmet { get; init; }

    /// <summary>The own suit and body, or null before they are told.</summary>
    public SuitNow? Suit { get; init; }

    /// <summary>Whether the lamp is wanted on.</summary>
    public bool LampWanted { get; init; }

    /// <summary>The cell the lamp draws from, 0 for none.</summary>
    public int LampThingId { get; init; }

    /// <summary>Whether the walk or the jog is chosen and since when, or null when it is not known.</summary>
    public PaceShown? Pace { get; init; }

    /// <summary>What is known of the call for help and of the backpacks, or null.</summary>
    public DistressFacts? Distress { get; init; }

    /// <summary>How the player lay there, while it is on its way up and the waking is not said yet; null otherwise (<see cref="GameSays.WakesFrom"/>).</summary>
    public DistressState? WakesFrom { get; init; }

    /// <summary>What is known of a fall where one practises, or null.</summary>
    public TrialFacts? Trial { get; init; }

    /// <summary>The way out and how it goes, or null (<see cref="LeavingFacts.State"/>).</summary>
    public GuiLeaving? Leaving { get; init; }

    /// <summary>Why there is no connection any more, as the gateway says it (<see cref="AgainText"/>) or as the line does; null while there is one.</summary>
    public string? LostBecause { get; init; }

    /// <summary>What the game says for a moment, or null.</summary>
    public Word? Word { get; init; }
}
