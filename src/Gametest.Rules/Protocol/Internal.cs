using Gametest.Logic;
using MessagePack;

namespace Gametest.Rules.Protocol;

// Messages between the servers over NATS. None of them ever reaches a client, so they are not in IMessage.
// Player ids and server ids start at 1, so 0 or less is never valid.

/// <summary>A message between the servers, which can say whether its decoded values make sense.</summary>
public interface IInternalMessage
{
    bool IsValid();
}

/// <summary>Gateway to world module, request: where does this new player start?</summary>
[MessagePackObject]
public sealed record JoinRequest(
    [property: Key(0)] int PlayerId) : IInternalMessage
{
    public bool IsValid() => PlayerId > 0;
}

/// <summary>
/// World module to gateway: the cell server that owns the player's place, the place, the place's number in the
/// preset, counted from 1 (0 when it is not known, such as past place 255), and the player's helmet (a
/// <see cref="HelmetKind"/> as a byte). For a player who has been here before the place is where it was last judged to
/// be, and <paramref name="Suit"/>, <paramref name="Body"/> and <paramref name="CalledAt"/> what it was then (<see cref="LastSeen"/>);
/// <paramref name="Returns"/> says that it is such a one. <paramref name="BodyTenths"/> is the <see cref="LastSeen.BodyTenths"/> of then.
/// </summary>
[MessagePackObject]
public sealed record JoinReply(
    [property: Key(0)] int Server,
    [property: Key(1)] State Place,
    [property: Key(2)] byte PlaceNumber = 0,
    [property: Key(3)] byte Helmet = 0,
    [property: Key(4)] byte Suit = 100,
    [property: Key(5)] byte Body = 0,
    [property: Key(6)] uint CalledAt = 0,
    [property: Key(7)] bool Returns = false,
    [property: Key(8)] int? BodyTenths = null) : IInternalMessage
{
    public bool IsValid() => Server > 0 && HelmetByte.IsValid(Helmet) && LastSeen.IsCondition(Suit, Body) && SavedFight.IsBody(BodyTenths);
}

/// <summary>
/// Gateway to cell server, in the envelope of <c>cell.&lt;n&gt;.taken</c>, when nobody sits at the window of the player whose
/// cells came there from a server that fell: no state will come, and the cell server takes it up by itself. The envelope is empty
/// when somebody does.
/// </summary>
/// <param name="Away">Whether the player has no window, or one that is not welcomed yet.</param>
[MessagePackObject]
public sealed record Taken([property: Key(0)] bool Away) : IInternalMessage
{
    public bool IsValid() => true;
}

/// <summary>
/// Cell server to world module, in the envelope of <c>world.left</c>: where a player that has left was last judged to be, and
/// what was left of its suit and body (a <c>Gametest.Logic.BodyState</c> as a byte), so that it comes back there and as it
/// was. It is what the server judged, never what the client claimed. <paramref name="CalledAt"/> is the server turn in which one
/// who left lying down called for help, 0 for none (<c>Gametest.Rules.Cell.Distress</c>). In a fight
/// <paramref name="BodyTenths"/> is what the body had left, in tenths of a point; null outside one, and from an older server.
/// </summary>
[MessagePackObject]
public sealed record LastSeen(
    [property: Key(0)] State Place,
    [property: Key(1)] byte Suit = 100,
    [property: Key(2)] byte Body = 0,
    [property: Key(3)] uint CalledAt = 0,
    [property: Key(4)] int? BodyTenths = null) : IInternalMessage
{
    public bool IsValid() => IsCondition(Suit, Body) && SavedFight.IsBody(BodyTenths);

    /// <summary>Whether the two bytes are a suit and a body.</summary>
    public static bool IsCondition(byte suit, byte body) => suit <= 100 && Enum.IsDefined((Gametest.Logic.BodyState)body);
}

/// <summary>A <see cref="HelmetKind"/> as it travels: a byte.</summary>
public static class HelmetByte
{
    /// <summary>Whether the byte names a helmet.</summary>
    public static bool IsValid(byte helmet) => Enum.IsDefined((HelmetKind)helmet);
}

/// <summary>Cell server to world module, request: which preset is the world running?</summary>
[MessagePackObject]
public sealed record AssignmentRequest(
    [property: Key(0)] int Server) : IInternalMessage
{
    public bool IsValid() => Server > 0;
}

/// <summary>
/// World module to cell server: the preset as JSON, so every server parses the same one, the server's fencing number,
/// the map, and the world's <see cref="WorldClock"/>: the origin the world module picked at its start, and the preset's
/// start time and pin. A reply from before the clock decodes with the default clock, origin 0 at midnight, running.
/// <paramref name="FightJson"/> is the text of cluster/fight.json, null where the preset has no fight, and
/// <paramref name="FightSeed"/> what every throw of the fight is made from, 0 without one: for the servers only, and never said.
/// </summary>
[MessagePackObject]
public sealed record AssignmentReply(
    [property: Key(0)] string PresetJson,
    [property: Key(1)] long Fence,
    [property: Key(2)] PartitionMap Map,
    [property: Key(3)] WorldClock Clock = default,
    [property: Key(4)] string? FightJson = null,
    [property: Key(5)] ulong FightSeed = 0) : IInternalMessage
{
    /// <summary>Whether it can be used: a fight has both its file and a seed, and a world without one has neither.</summary>
    public bool IsValid() => PresetJson is not null && Map is not null && Map.IsValid() && Clock.IsValid && (FightJson is null) == (FightSeed == 0);

    /// <summary>What it says of itself, without the seed: whoever writes this down gives nothing away.</summary>
    public override string ToString() => $"{nameof(AssignmentReply)} {{ Fence = {Fence}, Map = {Map}, Clock = {Clock}, Fight = {FightJson is not null} }}";
}

/// <summary>
/// Old owner to new owner: a player's whole state, including the last turn taken from its client, its preset
/// place number (0 when it is not known), its helmet (a <see cref="HelmetKind"/> as a byte), its suit and body
/// (a <see cref="BodyState"/> as a byte), fresh from before the suit, and the server turn of its last aimed shot,
/// 0 for none, the ids of the crates it carries, its last press of the work key and whether it has worked under it, for one
/// who is down the turns it fell and called for help in, whether it strolls, whom it had in sight, how it is with its leaving,
/// whether its lamp is wanted on, and in a fight all of the fighter and what it has been told of the last shots.
/// </summary>
[MessagePackObject]
public sealed record HandOver(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] State State,
    [property: Key(2)] uint? LastTurn,
    [property: Key(3)] long Fence = 0,
    [property: Key(4)] byte Place = 0,
    [property: Key(5)] byte Helmet = 0,
    [property: Key(6)] byte Suit = 100,
    [property: Key(7)] byte Body = 0,
    [property: Key(8)] uint ShotTurn = 0,
    int[]? Carried = null,
    int[]? ChargesWh = null,
    int[]? DrawnWh = null,
    byte[]? Places = null,
    int Ore = 0,
    long CellsWh = 0,
    byte Press = 0,
    bool PressSpent = false,
    uint DownedAt = 0,
    uint CalledAt = 0,
    bool Strolls = false,
    Sighting[]? Sees = null,
    uint LeavesAt = 0,
    bool Away = false,
    uint ReadyAt = 0,
    bool Lamp = false,
    SavedFight? Fight = null,
    ShotsBrought? Shots = null) : IInternalMessage
{
    /// <summary>The ids of the crates the player carries; none from a server from before the things.</summary>
    [Key(9)]
    public int[] Carried { get; init; } = Carried ?? [];

    /// <summary>The charge in Wh of each carried thing, in the order of <see cref="Carried"/>, 0 for a crate; none from an older server.</summary>
    [Key(10)]
    public int[] ChargesWh { get; init; } = ChargesWh ?? [];

    /// <summary>The Wh each carried thing has drawn and not yet sent to the ledger, in the order of <see cref="Carried"/>; none from an older server.</summary>
    [Key(11)]
    public int[] DrawnWh { get; init; } = DrawnWh ?? [];

    /// <summary>The place of each carried thing, in the order of <see cref="Carried"/> (0 is the backpack); none from an older server.</summary>
    [Key(12)]
    public byte[] Places { get; init; } = Places ?? [];

    /// <summary>The ore the player carries, as this server last knew the ledger; 0 from an older server.</summary>
    [Key(13)]
    public int Ore { get; init; } = Ore;

    /// <summary>The player's cells in Wh, as this server last knew the ledger; 0 from an older server.</summary>
    [Key(14)]
    public long CellsWh { get; init; } = CellsWh;

    /// <summary>The player's last press of the work key (<see cref="PlayerState.Press"/>); 0 from an older server.</summary>
    [Key(15)]
    public byte Press { get; init; } = Press;

    /// <summary>Whether the player has worked a step under that press, so that it takes no other's half step over.</summary>
    [Key(16)]
    public bool PressSpent { get; init; } = PressSpent;

    /// <summary>The server turn a player who is down fell in; 0 when it is up, from an older server and in a world without the distress signal.</summary>
    [Key(17)]
    public uint DownedAt { get; init; } = DownedAt;

    /// <summary>The server turn it called for help in; 0 when it has not.</summary>
    [Key(18)]
    public uint CalledAt { get; init; } = CalledAt;

    /// <summary>Whether the player strolls (<see cref="PlayerState.Strolls"/>), so that nobody seems to creep for a moment at a border; false from an older server.</summary>
    [Key(19)]
    public bool Strolls { get; init; } = Strolls;

    /// <summary>
    /// Whom the player had in sight in the last turn, and whom it saw go down a moment ago, so that it sees them on over a border;
    /// none in a save, from an older server and in a world without the distress signal.
    /// </summary>
    [Key(20)]
    public Sighting[] Sees { get; init; } = Sees ?? [];

    /// <summary>The server turn the player's body goes in; 0 while it stays, and from an older server.</summary>
    [Key(21)]
    public uint LeavesAt { get; init; } = LeavesAt;

    /// <summary>Whether the player's window was gone; false from an older server.</summary>
    [Key(22)]
    public bool Away { get; init; } = Away;

    /// <summary>The server turn from which one who came back works and shoots again; 0 for one who did not, and from an older server.</summary>
    [Key(23)]
    public uint ReadyAt { get; init; } = ReadyAt;

    /// <summary>Whether the player's last state wanted the lamp on, so that the lamp of one whose window is gone stays as it was; false from an older server.</summary>
    [Key(24)]
    public bool Lamp { get; init; } = Lamp;

    /// <summary>
    /// All of the player's fighter in a world with a fight, in a save too; null in every other world, from an older server and in a row
    /// from before the fight. <see cref="Suit"/> and <see cref="Body"/> say the same of it in percent and in a word.
    /// </summary>
    [Key(25)]
    public SavedFight? Fight { get; init; } = Fight;

    /// <summary>
    /// What the player has been told of the last turns' shots, and what not yet, in a world with a fight; null in every other world, in a
    /// save and from an older server.
    /// </summary>
    [Key(26)]
    public ShotsBrought? Shots { get; init; } = Shots;

    public bool IsValid() =>
        PlayerId > 0 && HelmetByte.IsValid(Helmet) && ConditionBytes.IsValid(Suit, Body) && Carried is not null
        && ChargesWh is not null && DrawnWh is not null
        && (ChargesWh.Length == 0 || ChargesWh.Length == Carried.Length)
        && (DrawnWh.Length == 0 || DrawnWh.Length == Carried.Length)
        && ChargesWh.All(w => w >= 0) && DrawnWh.All(w => w >= 0)
        && Places is not null && (Places.Length == 0 || Places.Length == Carried.Length)
        && Places.All(p => p <= Gametest.Logic.Things.GearPlaces.Count) && Places.Where(p => p != 0).Distinct().Count() == Places.Count(p => p != 0)
        && Ore is >= 0 and <= Gametest.Logic.Outposts.Ore.MostCarried && CellsWh >= 0
        && Sees is not null && Sees.All(s => s.PlayerId > 0)
        && (Fight is null || Fight.IsValid())
        && (Shots is null || Shots.IsValid());

    /// <summary>Equal when every field is, the carried ids in the same order.</summary>
    public bool Equals(HandOver? other) =>
        other is not null
        && PlayerId == other.PlayerId
        && State == other.State
        && LastTurn == other.LastTurn
        && Fence == other.Fence
        && Place == other.Place
        && Helmet == other.Helmet
        && Suit == other.Suit
        && Body == other.Body
        && ShotTurn == other.ShotTurn
        && Carried.SequenceEqual(other.Carried)
        && ChargesWh.SequenceEqual(other.ChargesWh)
        && DrawnWh.SequenceEqual(other.DrawnWh)
        && Places.SequenceEqual(other.Places)
        && Ore == other.Ore
        && CellsWh == other.CellsWh
        && Press == other.Press
        && PressSpent == other.PressSpent
        && DownedAt == other.DownedAt
        && CalledAt == other.CalledAt
        && Strolls == other.Strolls
        && Sees.SequenceEqual(other.Sees)
        && LeavesAt == other.LeavesAt
        && Away == other.Away
        && ReadyAt == other.ReadyAt
        && Lamp == other.Lamp
        && Fight == other.Fight
        && Shots == other.Shots;

    public override int GetHashCode() => HashCode.Combine(PlayerId, State, LastTurn, Fence, Place, Helmet, (Suit, Body, ShotTurn), (Carried.Length, ChargesWh.Length, DrawnWh.Length, Places.Length, Ore, CellsWh, (Press, PressSpent, DownedAt, CalledAt, Strolls, LeavesAt, Away, (ReadyAt, Lamp, Fight, Shots))));
}

/// <summary>
/// One that a player had in sight, as it goes with the player to another server (<see cref="HandOver.Sees"/>): up in the last turn
/// it was told of, or down since a turn it saw, and where it lies.
/// </summary>
/// <param name="PlayerId">The one that was seen.</param>
/// <param name="FellAt">The server turn it was first seen down in; 0 while it is up.</param>
/// <param name="At">Where it lies; nothing said while it is up.</param>
[MessagePackObject]
public readonly record struct Sighting(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] uint FellAt = 0,
    [property: Key(2)] State At = default);

/// <summary>A <see cref="Condition"/> as it travels: the suit and the body as bytes.</summary>
public static class ConditionBytes
{
    /// <summary>Whether the suit is 0 to 100 and the byte names a body state.</summary>
    public static bool IsValid(byte suit, byte body) => suit <= Condition.Fresh.Suit && Enum.IsDefined((BodyState)body);
}

/// <summary>Cell server to gateway: from now on, this player's messages go to this cell server.</summary>
[MessagePackObject]
public sealed record Route(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] int Server,
    [property: Key(2)] long Fence = 0) : IInternalMessage
{
    public bool IsValid() => PlayerId > 0 && Server > 0;
}

/// <summary>
/// Cell server to its neighbour: read copies of its players near the border, each with its helmet, the lock it
/// holds, its condition, its last shot, and its pace and ground (<see cref="Other"/>), what is loud there, and in a world with a
/// fight the shots of the last turns that hit the neighbour's players or that its players may see; null for none, and from an older
/// server. Not named Shadows, a reserved word in Visual Basic (CA1716).
/// </summary>
[MessagePackObject]
public sealed record ShadowCopies(
    [property: Key(0)] int FromServer,
    [property: Key(1)] Other[] Players,
    [property: Key(2)] long Fence = 0,
    [property: Key(3)] LoudSound[]? Loud = null,
    [property: Key(4)] FightShot[]? Shots = null) : IInternalMessage
{
    // More than a server's players can fire in the turns a shot goes along.
    private const int MostShots = 2_000;

    public bool IsValid() =>
        FromServer > 0 && Players is not null
        && (Loud is null || Loud.All(l => l is { Kind: (byte)LoudKind.Alarm or (byte)LoudKind.Shot, PlayerId: >= 0 }))
        && (Shots is null || (Shots.Length <= MostShots && Shots.All(s => s.IsValid())))
        && Players.All(p =>
            p is { PlayerId: > 0, LockTarget: >= 0, LockQuality: >= 0 and <= SensorLock.Full, ShotTarget: >= 0, ShotDamage: >= 0 and <= AimedShot.MaxDamage, Pace: <= (byte)Logic.Pace.Stroll, Ground: <= (byte)GroundKind.Water }
            && HelmetByte.IsValid(p.Helmet)
            && ConditionBytes.IsValid(p.Suit, p.Body));
}

/// <summary>
/// Something loud at a cell server, for its neighbour's players to hear (<c>Cell.HearFrom</c>): what makes it (a
/// <see cref="LoudKind"/> as a byte), where, the turn it began, and who shot; 0 for an alarm.
/// </summary>
[MessagePackObject]
public readonly record struct LoudSound(
    [property: Key(0)] byte Kind,
    [property: Key(1)] int XCm,
    [property: Key(2)] int ZCm,
    [property: Key(3)] uint Turn,
    [property: Key(4)] int PlayerId = 0);

/// <summary>One leaf of the partition and the server that owns it; a map from before the levels decodes as level 0.</summary>
[MessagePackObject]
public sealed record CellOwner(
    [property: Key(0)] int X,
    [property: Key(1)] int Z,
    [property: Key(2)] int Server,
    [property: Key(3)] int Level = 0) : IInternalMessage
{
    public bool IsValid() => Server > 0 && Level is >= 0 and <= CellKey.DeepestLevel;
}

/// <summary>
/// A cell server's fencing numbers: <paramref name="Registered"/> is the number its running instance got at registration,
/// <paramref name="Current"/> its number now (equal, or higher after its cells changed).
/// </summary>
[MessagePackObject]
public sealed record ServerFence(
    [property: Key(0)] int Server,
    [property: Key(1)] long Registered,
    [property: Key(2)] long Current,
    [property: Key(3)] bool Replaced) : IInternalMessage
{
    public bool IsValid() => Server > 0;
}

/// <summary>The partition as it travels in messages: the listed cells, the owner of every other cell, and each server's fencing numbers.</summary>
[MessagePackObject]
public sealed record PartitionMap(
    [property: Key(0)] long Version,
    [property: Key(1)] CellOwner[] Cells,
    [property: Key(2)] int DefaultOwner,
    [property: Key(3)] ServerFence[] Servers) : IInternalMessage
{
    public bool IsValid() =>
        Cells is not null && Cells.All(c => c is not null && c.IsValid())
        && Servers is not null && Servers.All(s => s is not null && s.IsValid())
        && DefaultOwner > 0
        && LeavesApart(Cells);

    /// <summary>No leaf is listed twice, and none lies inside another, so the map can become a <see cref="Partition"/>.</summary>
    private static bool LeavesApart(CellOwner[] cells)
    {
        var keys = new HashSet<CellKey>();
        if (!cells.All(c => keys.Add(new CellKey(c.Level, c.X, c.Z))))
        {
            return false;
        }

        foreach (var key in keys)
        {
            for (var above = key; above.Level > 0;)
            {
                above = above.Parent;
                if (keys.Contains(above))
                {
                    return false;
                }
            }
        }

        return true;
    }
}

/// <summary>Every cell of <paramref name="From"/> went to <paramref name="To"/>; From equal to To is a server that started again.</summary>
[MessagePackObject]
public sealed record Move(
    [property: Key(0)] int From,
    [property: Key(1)] int To) : IInternalMessage
{
    public bool IsValid() => From > 0 && To > 0;
}

/// <summary>World module to everyone: the partition changed, and what moved.</summary>
[MessagePackObject]
public sealed record PartitionChanged(
    [property: Key(0)] PartitionMap Map,
    [property: Key(1)] Move[] Moves) : IInternalMessage
{
    public bool IsValid() => Map is not null && Map.IsValid() && Moves is not null;
}

/// <summary>The number of a cell server's own players in one leaf of the partition.</summary>
[MessagePackObject]
public sealed record CellLoad(
    [property: Key(0)] int Level,
    [property: Key(1)] int X,
    [property: Key(2)] int Z,
    [property: Key(3)] int Players) : IInternalMessage
{
    public bool IsValid() => Level is >= 0 and <= CellKey.DeepestLevel && Players >= 0;
}

/// <summary>A player a cell server has handed over, or is about to, and the server it goes to.</summary>
[MessagePackObject]
public sealed record InTransit(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] int Target) : IInternalMessage
{
    public bool IsValid() => PlayerId > 0 && Target > 0;
}

/// <summary>
/// Cell server to world module, request: the players this server owns, under its fencing number, its load per leaf,
/// its players in transit, and whether one of its players is out of town (<see cref="Cell.SomeoneIsOut"/>); a report from
/// before the loads or the transit decodes with none.
/// </summary>
[MessagePackObject]
public sealed record OwnedReport(
    [property: Key(0)] int Server,
    [property: Key(1)] long Fence,
    [property: Key(2)] int[] Players,
    CellLoad[]? Loads = null,
    long Number = 0,
    InTransit[]? Transit = null,
    bool Out = false) : IInternalMessage
{
    [Key(3)]
    public CellLoad[] Loads { get; init; } = Loads ?? [];

    /// <summary>The report's number, counted from 1 by the cell server and echoed in the reply; 0 when it has none.</summary>
    [Key(4)]
    public long Number { get; init; } = Number;

    /// <summary>The players handed over and not yet known to be taken, each with its target; none of them is in <see cref="Players"/>.</summary>
    [Key(5)]
    public InTransit[] Transit { get; init; } = Transit ?? [];

    /// <summary>Whether one of the players has left town, in a world that has one.</summary>
    [Key(6)]
    public bool Out { get; init; } = Out;

    public bool IsValid() =>
        Server > 0
        && Players is not null
        && Loads is not null
        && Loads.All(l => l is not null && l.IsValid())
        && Transit is not null
        && Transit.All(t => t is not null && t.IsValid())
        && !Transit.Any(t => Players.Contains(t.PlayerId));
}

/// <summary>What the registry made of a report.</summary>
public enum Verdict
{
    Accepted = 0,
    Stale = 1,
    Replaced = 2,
}

/// <summary>
/// World module to cell server: the verdict on a report, the server's current number and map, and the players of the
/// report's transit that their targets have taken; a reply from before the transit decodes with none taken. In a world with
/// an outpost also the world's clock as it goes now, and every player in the world (<see cref="PlayersHere"/>); else null.
/// </summary>
[MessagePackObject]
public sealed record OwnedReply(
    [property: Key(0)] Verdict Verdict,
    [property: Key(1)] long Fence,
    [property: Key(2)] PartitionMap Map,
    [property: Key(3)] long Number = 0,
    int[]? Taken = null,
    WorldClock? Clock = null,
    int[]? Here = null) : IInternalMessage
{
    /// <summary>The players in the report's transit that their targets have claimed, in order.</summary>
    [Key(4)]
    public int[] Taken { get; init; } = Taken ?? [];

    /// <summary>The world's clock, or null in a world whose clock never changes.</summary>
    [Key(5)]
    public WorldClock? Clock { get; init; } = Clock;

    /// <summary>Every player in the world, or null where no one asks.</summary>
    [Key(6)]
    public int[]? Here { get; init; } = Here;

    public bool IsValid() => Enum.IsDefined(Verdict) && Map is not null && Map.IsValid() && Taken is not null && Clock is null or { IsValid: true };
}

/// <summary>
/// Cell server to economy service, request: book this transfer once, whatever the key has seen before. The asset is
/// cells unless a thing is named; a thing booked to the ground lies at XCm, ZCm. <paramref name="And"/> is what else moves
/// under the same key, all of it or none; none from an older sender. <paramref name="Expects"/> is what the sender reckoned on:
/// the transfer is booked only when those accounts hold just that; none from an older sender.
/// </summary>
[MessagePackObject]
public sealed record BookRequest(
    [property: Key(0)] string Key,
    [property: Key(1)] string From,
    [property: Key(2)] string To,
    [property: Key(3)] long Amount,
    [property: Key(4)] string Reason,
    [property: Key(5)] string Asset = Gametest.Logic.Ledger.LedgerAssets.Cells,
    [property: Key(6)] int XCm = 0,
    [property: Key(7)] int ZCm = 0,
    [property: Key(8)] int Server = 0,
    [property: Key(9)] long Fence = 0,
    BookLeg[]? And = null,
    BookExpect[]? Expects = null) : IInternalMessage
{
    /// <summary>The further legs of the booking.</summary>
    [Key(10)]
    public BookLeg[] And { get; init; } = And ?? [];

    /// <summary>What the sender reckoned on.</summary>
    [Key(11)]
    public BookExpect[] Expects { get; init; } = Expects ?? [];

    // The ledger's own rules (key length, amount, names, asset) answer Invalid; here only a request that cannot be read is refused.
    // Server is the sending cell server (0 for none) and Fence its number, which the ledger checks against the fence book.
    public bool IsValid() => !string.IsNullOrEmpty(Key) && From is not null && To is not null && Reason is not null && Asset is not null && Server >= 0
        && And is not null && And.All(l => l is { From: not null, To: not null, Asset: not null })
        && Expects is not null && Expects.All(x => x is { Account: not null, Asset: not null });
}

/// <summary>One further movement under a booking's key.</summary>
[MessagePackObject]
public sealed record BookLeg(
    [property: Key(0)] string From,
    [property: Key(1)] string To,
    [property: Key(2)] long Amount,
    [property: Key(3)] string Asset);

/// <summary>One account and what it must hold for a booking to be booked.</summary>
[MessagePackObject]
public sealed record BookExpect(
    [property: Key(0)] string Account,
    [property: Key(1)] string Asset,
    [property: Key(2)] long Balance);

/// <summary>Economy service to cell server: what came of the transfer with this key, a <see cref="Gametest.Logic.Ledger.BookOutcome"/> as a byte.</summary>
[MessagePackObject]
public sealed record BookReply(
    [property: Key(0)] string Key,
    [property: Key(1)] byte Outcome) : IInternalMessage
{
    public bool IsValid() => !string.IsNullOrEmpty(Key) && Enum.IsDefined((Gametest.Logic.Ledger.BookOutcome)Outcome);
}

/// <summary>Bot check to economy service, request: the totals of the ledger.</summary>
[MessagePackObject]
public sealed record LedgerSumRequest : IInternalMessage
{
    public bool IsValid() => true;
}

/// <summary>Economy service to bot check: the totals of the ledger.</summary>
[MessagePackObject]
public sealed record LedgerSumReply(
    [property: Key(0)] long Exists,
    [property: Key(1)] long Sourced,
    [property: Key(2)] long Sunk,
    [property: Key(3)] long Transfers) : IInternalMessage
{
    public bool IsValid() => Sourced >= 0 && Sunk >= 0 && Transfers >= 0;
}

/// <summary>
/// Cell server or bot check to economy service, request: who holds each thing, and where those on the ground lie; with
/// <paramref name="Holdings"/> also what each player, actor and order holds of cells, ore and papers, and the ore in each thing.
/// </summary>
[MessagePackObject]
public sealed record ThingsRequest([property: Key(0)] bool Holdings = false) : IInternalMessage
{
    public bool IsValid() => true;
}

/// <summary>
/// One thing and its holder: the ground (with its place), a player, a player's locker, a backpack, the silo, the bank's vault or, for one thrown away, its sink (XCm and ZCm 0); and for a
/// backpack on the ground the order it was left in (<see cref="Gametest.Logic.Ledger.ThingHolding.Placed"/>).
/// </summary>
[MessagePackObject]
public sealed record ThingOwner(
    [property: Key(0)] string Asset,
    [property: Key(1)] string Owner,
    [property: Key(2)] int XCm,
    [property: Key(3)] int ZCm,
    [property: Key(4)] long? ChargeWh = null,
    [property: Key(5)] long Placed = 0);

/// <summary>What an account holds of an asset that is no thing.</summary>
[MessagePackObject]
public sealed record HoldingNow(
    [property: Key(0)] string Account,
    [property: Key(1)] string Asset,
    [property: Key(2)] long Amount);

/// <summary>
/// Economy service to the asker: every thing a player, a locker, a backpack, the silo, the vault or the ground holds now and those thrown away, in asset order, and when asked for what
/// each player, actor and order holds of cells, ore and papers, and the ore in each thing (an account not listed holds none); null when not asked for.
/// </summary>
[MessagePackObject]
public sealed record ThingsReply(
    [property: Key(0)] ThingOwner[] Things,
    [property: Key(1)] HoldingNow[]? Holdings = null) : IInternalMessage
{
    public bool IsValid() => Things is not null && Things.All(t => t is { Asset: not null, Owner: not null })
        && (Holdings is null || Holdings.All(h => h is { Account: not null, Asset: not null, Amount: >= 0 }));
}
