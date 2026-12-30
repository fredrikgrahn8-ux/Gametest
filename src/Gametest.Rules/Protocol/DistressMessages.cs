using MessagePack;

namespace Gametest.Rules.Protocol;

/// <summary>Client to server, reliable: a player who is down calls for help. Again, or from one who is not down, it does nothing.</summary>
[MessagePackObject]
public sealed record CallForHelp : IMessage;

/// <summary>
/// Client to server, reliable: take what one can carry out of the backpack <paramref name="Backpack"/>, which must be in reach;
/// or, when it is the silo (<see cref="Gametest.Logic.Work.Silo.ThingId"/>), of the ore that lies in it, once it is open.
/// The answer is an <see cref="Emptied"/>, once the ledger has booked it or when nothing comes of it.
/// </summary>
[MessagePackObject]
public sealed record EmptyBackpack([property: Key(0)] int Backpack) : IMessage;

/// <summary>
/// Server to client, reliable, to the player itself and never to another: how it is with its distress signal and where the
/// backpack lies that it left last of those that still lie. It comes when a player enters a world that has the signal, and
/// then when anything but the turns changes.
/// </summary>
/// <param name="State">A <see cref="DistressState"/> as a byte.</param>
/// <param name="TurnsLeft">Server turns until it wakes, 0 when it is up, and when it is due and the ledger has not booked it yet.</param>
/// <param name="TurnsWhole">What those turns are of: since the call, or since the fall when it has not called.</param>
/// <param name="Backpack">The backpack, 0 when none of its own lies anywhere.</param>
/// <param name="XCm">Where it lies, in centimetres.</param>
/// <param name="ZCm">See <paramref name="XCm"/>.</param>
[MessagePackObject]
public sealed record DistressNow(
    [property: Key(0)] byte State,
    [property: Key(1)] int TurnsLeft = 0,
    [property: Key(2)] int TurnsWhole = 0,
    [property: Key(3)] int Backpack = 0,
    [property: Key(4)] int XCm = 0,
    [property: Key(5)] int ZCm = 0) : IMessage;

/// <summary>How it is with a player's distress signal. The values are fixed.</summary>
public enum DistressState : byte
{
    /// <summary>It is up.</summary>
    Up = 0,

    /// <summary>It is down and may call.</summary>
    Down = 1,

    /// <summary>It is down and has called: help is on its way.</summary>
    Called = 2,
}

/// <summary>
/// Server to client, reliable: the backpack within reach of the player, whoever left it, and what lies in it; when it changes,
/// and with <paramref name="Backpack"/> 0 when none is in reach any more.
/// </summary>
/// <param name="Backpack">The backpack's id.</param>
/// <param name="Owner">The player who left it.</param>
/// <param name="Ore">The ore in it.</param>
/// <param name="Things">The things in it, each with its place 0, 0.</param>
[MessagePackObject]
public sealed record BackpackNear(
    [property: Key(0)] int Backpack,
    [property: Key(1)] int Owner,
    [property: Key(2)] int Ore,
    [property: Key(3)] ThingSeen[] Things) : IMessage;

/// <summary>Server to client, reliable, to the presser: what came of an <see cref="EmptyBackpack"/>, at a backpack or at the silo, where it is ore alone.</summary>
/// <param name="What">An <see cref="EmptiedWhat"/> as a byte.</param>
/// <param name="Ore">The ore that came over.</param>
/// <param name="Things">How many things came over.</param>
/// <param name="OreLeft">The ore that still lies in it.</param>
/// <param name="ThingsLeft">How many things still lie in it; of the silo's not those that are on their way out of it.</param>
/// <param name="Stays">Why something still lies in it, an <see cref="EmptiedStays"/> as a byte; 0 when nothing does, and when no more was asked for.</param>
[MessagePackObject]
public sealed record Emptied(
    [property: Key(0)] byte What,
    [property: Key(1)] int Ore = 0,
    [property: Key(2)] int Things = 0,
    [property: Key(3)] int OreLeft = 0,
    [property: Key(4)] int ThingsLeft = 0,
    [property: Key(5)] byte Stays = 0) : IMessage;

/// <summary>What an <see cref="Emptied"/> tells. The values are fixed.</summary>
public enum EmptiedWhat : byte
{
    /// <summary>It took what the figures say.</summary>
    Took = 1,

    /// <summary>No such backpack lies within reach; or the silo is out of reach, or nothing is left in it.</summary>
    NotHere = 2,

    /// <summary>Something of the player's, or of that backpack or the silo, is on its way to the ledger: nothing was done.</summary>
    OneAtATime = 3,

    /// <summary>Nothing came over, and room is what was wanting, for some of it or for all.</summary>
    NoRoom = 4,

    /// <summary>Another was there first, or the ledger said no: nothing came over.</summary>
    SomebodyWasFirst = 5,

    /// <summary>Nothing came over, and only for one reason: enough goes with the player already (<c>Locker.MostAlong</c>).</summary>
    EnoughAlong = 6,
}

/// <summary>Why something stays in a backpack that was emptied, or in the silo, one reason or both. The values are fixed.</summary>
[Flags]
public enum EmptiedStays : byte
{
    /// <summary>Nothing stays, or it is not said why.</summary>
    None = 0,

    /// <summary>There is no room for it.</summary>
    Room = 1,

    /// <summary>Enough goes with the player already.</summary>
    Along = 2,
}
