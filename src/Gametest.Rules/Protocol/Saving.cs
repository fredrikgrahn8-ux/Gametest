using Gametest.Logic.Work;
using MessagePack;

namespace Gametest.Rules.Protocol;

// The saving service's messages. Like the other internal messages, these never reach a client.

/// <summary>One saved player: the hand-over that carries all of them, and the cell they stood in (level -1 for none). Turn and Fence are filled in a load answer only.</summary>
[MessagePackObject]
public sealed record SavedPlayer(
    [property: Key(0)] HandOver Player,
    [property: Key(1)] int CellLevel,
    [property: Key(2)] int CellX,
    [property: Key(3)] int CellZ,
    [property: Key(4)] uint Turn = 0,
    [property: Key(5)] long Fence = 0) : IInternalMessage
{
    public bool IsValid() => Player is not null && Player.IsValid() && CellLevel is >= -1 and <= CellKey.DeepestLevel;
}

/// <summary>
/// The silo as a cell server saves it, so that a server that takes over its cells loads it as it was at the last
/// checkpoint. These are the AI's first figures of 21 December 2026, not the owner's:
/// <list type="table">
/// <listheader><term>Figure</term><description>value; where</description></listheader>
/// <item><term>What is saved</term><description>the silo's steps done (by index), the ore left, the lock now / at most / lowered / broken, the repair's steps done; <c>SavedSilo</c></description></item>
/// <item><term>What is not saved</term><description>the hands and keepers, a half step's turns, each step's way, the disturbance watches and alarms, the safe run, the members' wanted ways; Ruling 1</description></item>
/// <item><term>When it is sent</term><description>on every save turn (every 5 s) and at once on a turn whose work finished a step or in which ore was booked out of it or into it; <c>CellHost.SaveAsync</c></description></item>
/// <item><term>Who sends it</term><description>only the cell server that owns the silo's place (<c>Silo.XCm</c>, <c>Silo.ZCm</c>) in its partition; <c>Saves.OwnsSilo</c></description></item>
/// <item><term>When a save is taken</term><description>the cell's silo has no step and no repair step done; otherwise it is refused and logged; <c>Cell.TakeSiloSave</c></description></item>
/// <item><term>Which row wins</term><description>as a player's: the same turn or a newer one; an old fencing number is refused before; <c>SaveBook.SaveThing</c>, <c>saved_things</c></description></item>
/// <item><term>The preset</term><description><c>silo-kill</c>: <c>silo-repair</c> with the border of <c>kill-carry</c> (x 0, west 1, east 2); <c>cluster/presets/silo-kill.json</c></description></item>
/// </list>
/// <c>Done</c> holds the indexes of the silo's finished steps; <c>RepairDone</c> is how many of the repair's steps are
/// finished; <c>Holders</c>, <c>HeldOre</c> and <c>OneAnchor</c> are, side by side, each hand's id, the ore it took and
/// whether the lift it took it from was on one anchor point: so it was written until 30 December 2026, when the lift gave out the
/// ore. They are always written empty now, and are read for the older saves and not used: what each has is the ledger's to say.
/// </summary>
[MessagePackObject]
public sealed record SavedSilo(
    [property: Key(0)] byte[] Done,
    [property: Key(1)] int Ore,
    [property: Key(2)] int LockNow,
    [property: Key(3)] int LockMax,
    [property: Key(4)] int LockLowered,
    [property: Key(5)] bool LockBroke,
    [property: Key(6)] byte RepairDone,
    [property: Key(7)] int[] Holders,
    [property: Key(8)] int[] HeldOre,
    [property: Key(9)] bool[] OneAnchor) : IInternalMessage
{
    public bool IsValid() =>
        Done is not null && Holders is not null && HeldOre is not null && OneAnchor is not null
        && new SiloJob(Silo.Steps, Silo.Before, twoHands: false).CanRestore([.. Done.Select(d => (int)d)])
        && Ore is >= 0 and <= Silo.Ore
        && LockNow >= 0 && LockMax >= 1 && LockNow <= LockMax && LockMax <= 100
        && LockLowered >= 0
        && RepairDone <= LockRepair.Steps.Count
        && (RepairDone == 0 || (LockBroke && Done.Length == Silo.Steps.Count))
        && HeldOre.Length == Holders.Length && OneAnchor.Length == Holders.Length
        && Holders.All(h => h >= 1) && Holders.Distinct().Count() == Holders.Length
        && HeldOre.All(o => o >= 1);
}

/// <summary>A cell server to the saving service, request: keep these players as of this turn.</summary>
[MessagePackObject]
public sealed record SaveRequest(
    [property: Key(0)] int Server,
    [property: Key(1)] long Fence,
    [property: Key(2)] uint Turn,
    [property: Key(3)] SavedPlayer[] Players,
    [property: Key(4)] SavedSilo? Silo = null) : IInternalMessage
{
    /// <summary>Valid when its players are; a silo that does not fit is the saving service's to leave out, not a reason to drop the players.</summary>
    public bool IsValid() =>
        Server >= 1 && Fence >= 0 && Players is not null && Players.All(p => p is not null && p.IsValid())
        && Players.Select(p => p.Player.PlayerId).Distinct().Count() == Players.Length;
}

/// <summary>The saving service's answer to a save: how many rows it wrote and how many it kept because they were newer.</summary>
[MessagePackObject]
public sealed record SaveReply(
    [property: Key(0)] uint Turn,
    [property: Key(1)] int Saved,
    [property: Key(2)] int Kept,
    [property: Key(3)] bool Fenced = false) : IInternalMessage
{
    public bool IsValid() => Saved >= 0 && Kept >= 0;
}

/// <summary>A cell server to the saving service, request: the players this server last saved.</summary>
[MessagePackObject]
public sealed record LoadRequest(
    [property: Key(0)] int Server) : IInternalMessage
{
    public bool IsValid() => Server >= 1;
}

/// <summary>The saving service's answer to a load: the saved players of the server.</summary>
[MessagePackObject]
public sealed record LoadReply(
    [property: Key(0)] int Server,
    [property: Key(1)] SavedPlayer[] Players,
    [property: Key(2)] SavedSilo? Silo = null) : IInternalMessage
{
    // The silo is not judged here: a bad silo does not fit (Cell.TryTakeSiloSave), and its players are kept.
    public bool IsValid() => Players is not null && Players.All(p => p is not null && p.IsValid());
}

/// <summary>
/// A cell server to the saving service, request: the saved row of this thing, whichever server wrote it. The silo is the
/// only saved thing so far.
/// </summary>
[MessagePackObject]
public sealed record LoadThingRequest(
    [property: Key(0)] int ThingId) : IInternalMessage
{
    public bool IsValid() => ThingId >= 1;
}

/// <summary>
/// The saving service's answer to a thing load: the server that wrote the row (0 when there is none) and the silo it holds.
/// The silo is the only saved thing so far, so a reply's row is read as a <see cref="SavedSilo"/>.
/// </summary>
[MessagePackObject]
public sealed record LoadThingReply(
    [property: Key(0)] int ThingId,
    [property: Key(1)] int Server,
    [property: Key(2)] SavedSilo? Silo = null) : IInternalMessage
{
    // The silo is not judged here: a bad silo does not fit (Cell.TryTakeSiloSave).
    public bool IsValid() => ThingId >= 1 && Server >= 0;
}

/// <summary>
/// Who a window is, as the saving service keeps it from one evening to the next: the SHA-256 of its key, never the key, and the
/// player's number. Also the gateway's request to have it kept (<see cref="Subjects.SavingRemember"/>). Its hash is in no log line.
/// </summary>
[MessagePackObject]
public sealed record KnownPerson(
    [property: Key(0)] byte[] KeyHash,
    [property: Key(1)] int PlayerId) : IInternalMessage
{
    public bool IsValid() => KeyHash is { Length: 32 } && PlayerId >= 1;
}

/// <summary>The gateway to the saving service, request: everyone who has been in this world.</summary>
[MessagePackObject]
public sealed record PersonsRequest : IInternalMessage
{
    public bool IsValid() => true;
}

/// <summary>
/// The saving service's answer to who has been here: the persons, and the highest number of any person or saved player, 0 for
/// none. A window without a key has a saved row and is no person, and its number is not to be given to another.
/// </summary>
[MessagePackObject]
public sealed record PersonsReply(
    [property: Key(0)] KnownPerson[] Persons,
    [property: Key(1)] int HighestPlayer) : IInternalMessage
{
    public bool IsValid() => HighestPlayer >= 0 && Persons is not null && Persons.All(p => p is not null && p.IsValid() && p.PlayerId <= HighestPlayer);
}

/// <summary>The saving service's answer to a <see cref="KnownPerson"/>: whether it is kept, now or since before. It is not when the number or the key is another's.</summary>
[MessagePackObject]
public sealed record RememberReply(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] bool Kept) : IInternalMessage
{
    public bool IsValid() => PlayerId >= 1;
}

/// <summary>To the saving service, request: the saved rows of these players, whichever server wrote them; no numbers for all there are.</summary>
[MessagePackObject]
public sealed record LoadPlayersRequest(
    [property: Key(0)] int[] PlayerIds) : IInternalMessage
{
    public bool IsValid() => PlayerIds is not null && PlayerIds.All(id => id >= 1);
}

/// <summary>The saving service's answer to a load of players: the numbers that were asked for, and those of them that have a row.</summary>
[MessagePackObject]
public sealed record LoadPlayersReply(
    [property: Key(0)] int[] Asked,
    [property: Key(1)] SavedPlayer[] Players) : IInternalMessage
{
    public bool IsValid() => Asked is not null && Players is not null && Players.All(p => p is not null && p.IsValid());
}
