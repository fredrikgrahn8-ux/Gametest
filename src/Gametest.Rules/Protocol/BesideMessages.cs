using MessagePack;

namespace Gametest.Rules.Protocol;

/// <summary>
/// Client to server, reliable: open or close what stands beside the bag, or move one thing or ore between the two. The place
/// must be in reach. An open is answered by a <see cref="BesideNow"/>. A thing is answered by a <see cref="BackpackNow"/>, once
/// the ledger has booked it or when it is refused. Ore that goes out is answered by an <see cref="Emptied"/>; ore that goes in by
/// a <see cref="BackpackNow"/> with less ore in it, or by an <see cref="Emptied"/> when nothing comes of it.
/// </summary>
/// <param name="Do">A <see cref="BesideDo"/> as a byte.</param>
/// <param name="Kind">A <see cref="BesideKind"/> as a byte.</param>
/// <param name="Holder">Which of that kind; not asked about for the silo, of which there is one.</param>
/// <param name="Thing">The thing, or 0 for ore.</param>
/// <param name="Ore">The most ore that is to go over. In goes at most a slot's of the bag, and nothing for 0. Out goes at most this, and what there is room for; 0 or less asks for all there is.</param>
[MessagePackObject]
public sealed record BesidePress(
    [property: Key(0)] byte Do,
    [property: Key(1)] byte Kind,
    [property: Key(2)] int Holder = 0,
    [property: Key(3)] int Thing = 0,
    [property: Key(4)] int Ore = 0) : IMessage;

/// <summary>
/// Server to client, reliable, to a player that has opened something beside its bag and to nobody else: what lies there, when it
/// opens, when that changes and once a second while it is open; and with <paramref name="Kind"/> 0, once, that it is shut.
/// </summary>
/// <param name="Kind">A <see cref="BesideKind"/> as a byte, 0 when it is shut.</param>
/// <param name="Holder">Which of that kind, 0 for the silo.</param>
/// <param name="Things">The things there, by id, each with its place 0, 0.</param>
/// <param name="Ore">The ore there.</param>
/// <param name="ChargesWh">The charge in Wh of each of <paramref name="Things"/>, in the same order, 0 for one that holds none.</param>
[MessagePackObject]
public sealed record BesideNow(
    [property: Key(0)] byte Kind,
    [property: Key(1)] int Holder,
    [property: Key(2)] ThingSeen[] Things,
    [property: Key(3)] int Ore,
    [property: Key(4)] int[] ChargesWh) : IMessage;

/// <summary>
/// Client to server, reliable: one thing out of the bag, or ore out of it, is thrown away for good, wherever the player stands.
/// The client has asked before it sends this. It is answered by a <see cref="BackpackNow"/>, once the ledger has booked it or when
/// it is refused; when nothing comes of ore, by an <see cref="Emptied"/>.
/// </summary>
/// <param name="Thing">The thing, or 0 for ore.</param>
/// <param name="Ore">The ore, at most a slot's of the bag.</param>
[MessagePackObject]
public sealed record ThrowAway(
    [property: Key(0)] int Thing,
    [property: Key(1)] int Ore = 0) : IMessage;

/// <summary>What can stand open beside the bag. The values are fixed; 1 to 3 are kept for the locker, a backpack that lies there and a trader's shelf.</summary>
public enum BesideKind : byte
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>The silo, once it stands open.</summary>
    Silo = 4,
}

/// <summary>What is asked of what stands beside the bag. The values are fixed; 4 to 9 are kept.</summary>
public enum BesideDo : byte
{
    /// <summary>Shut it.</summary>
    Close = 0,

    /// <summary>Open it.</summary>
    Open = 1,

    /// <summary>One thing, or as much ore as is asked for and there is room for, out of it and into the bag.</summary>
    Out = 2,

    /// <summary>One thing, or ore, out of the bag and into it.</summary>
    In = 3,
}
