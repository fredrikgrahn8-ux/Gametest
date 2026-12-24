using MessagePack;

namespace Gametest.Rules.Protocol;

/// <summary>
/// Client to server, reliable: sell ore at the buyer's counter, which must be in reach. As much is sold as one weighing
/// takes and the buyer can pay for. The answer is a <see cref="Told"/>.
/// </summary>
[MessagePackObject]
public sealed record SellOre : IMessage;

/// <summary>
/// Client to server, reliable: take the foundry's order on the board, which must be in reach. The answer is a
/// <see cref="Told"/>.
/// </summary>
[MessagePackObject]
public sealed record TakeOrder : IMessage;

/// <summary>
/// Client to server, reliable: deliver ore on the order at the board, which must be in reach. As much is delivered as one
/// weighing takes and the order still wants, and its taker is paid, whoever delivers. <paramref name="Taker"/> is the
/// player the card said has the order (<see cref="OrderNow.Taker"/>), so that no one gives its ore to an order it has not
/// read of; 0 delivers to the player's own order only. The answer is a <see cref="Told"/>.
/// </summary>
[MessagePackObject]
public sealed record DeliverOre([property: Key(0)] int Taker = 0) : IMessage;

/// <summary>
/// Client to server, reliable: move the thing <paramref name="ThingId"/> out of the player's own locker
/// (<paramref name="Out"/>), or one it carries into it. The locker must be in reach. The answer is a
/// <see cref="BackpackNow"/>, once the ledger has booked it or when it is refused.
/// </summary>
[MessagePackObject]
public sealed record MoveLocker(
    [property: Key(0)] int ThingId,
    [property: Key(1)] bool Out) : IMessage;

/// <summary>
/// Server to client, reliable, to each player in town when it changes, and when the player comes into town: what lies in
/// the player's own locker, by id; each thing's place is 0, 0.
/// </summary>
[MessagePackObject]
public sealed record LockerNow([property: Key(0)] ThingSeen[] Things) : IMessage;

/// <summary>
/// Client to server, reliable: a <see cref="BankAsk"/> as a byte at the bank's desk, which must be in reach. The answer is a
/// <see cref="BackpackNow"/>, once the ledger has booked it or when it is refused.
/// </summary>
[MessagePackObject]
public sealed record AtBank([property: Key(0)] byte Ask) : IMessage;

/// <summary>What is asked of the bank. The values are fixed.</summary>
public enum BankAsk : byte
{
    /// <summary>Hand in the first sealed cell carried.</summary>
    Deposit = 1,

    /// <summary>Take out a cassette: ten cells.</summary>
    Cassette = 2,

    /// <summary>Take out a pack: one cell.</summary>
    Pack = 3,
}

/// <summary>
/// The foundry's order as the ledger has it: <paramref name="Taker"/> is the player who has it, 0 while no one has and -1
/// once it is filled; <paramref name="Delivered"/> the ore delivered and paid; <paramref name="StoreOre"/> the ore in the
/// foundry's store. In town it comes inside <see cref="OutpostNow"/>. Alone it goes to a player who comes into the world
/// outside town, reliable and once: what it could have read off the board before it went out. It leads to the harvester's
/// silo (<see cref="Gametest.Logic.Work.Silo"/>); <c>Gametest.Rules.OutpostText.WayLine</c> has the words.
/// </summary>
[MessagePackObject]
public sealed record OrderNow(
    [property: Key(0)] int Taker,
    [property: Key(1)] int Delivered,
    [property: Key(2)] long StoreOre) : IMessage
{
    /// <summary>The <see cref="Taker"/> of an order no one has.</summary>
    public const int NoOne = 0;

    /// <summary>The <see cref="Taker"/> of a filled order.</summary>
    public const int Filled = -1;
}

/// <summary>
/// Server to client, reliable, to each player in town when it changes, and when the player comes into town: the buyer's
/// price for one ore in Wh, her cells in Wh and the ore in her store, the foundry's order, and the ore that lies in the silo,
/// as the ledger has them; the order is null until the ledger has told of it.
/// </summary>
[MessagePackObject]
public sealed record OutpostNow(
    [property: Key(0)] int PriceWh,
    [property: Key(1)] long TreasuryWh,
    [property: Key(2)] long StoreOre,
    [property: Key(3)] OrderNow? Order = null,
    [property: Key(4)] long SiloOre = 0) : IMessage;

/// <summary>
/// Server to client, reliable, to the presser, and to the order's taker when another delivers to its order: what came of a
/// press that the outpost has a rule for.
/// <paramref name="What"/> is a <see cref="ToldWhat"/> as a byte; <paramref name="Ore"/> and <paramref name="Wh"/> are the
/// ore that went and the cells that came, 0 when nothing did; <paramref name="StillShort"/> is what the order still wants after a
/// delivery; <paramref name="Player"/> is the other player it is about, 0 for none. <c>Gametest.Rules.OutpostText</c> has the words.
/// </summary>
[MessagePackObject]
public sealed record Told(
    [property: Key(0)] byte What,
    [property: Key(1)] int Ore = 0,
    [property: Key(2)] int Wh = 0,
    [property: Key(3)] int StillShort = 0,
    [property: Key(4)] int Player = 0) : IMessage;

/// <summary>What a <see cref="Told"/> tells. The values are fixed.</summary>
public enum ToldWhat : byte
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>A shot was not fired: the shooter or the target stands in town.</summary>
    NoShotsInTown = 1,

    /// <summary>The place the press was for is out of reach.</summary>
    OutOfReach = 2,

    /// <summary>An earlier deal is on its way to the ledger: nothing was done.</summary>
    OneAtATime = 3,

    /// <summary>The player carries no ore.</summary>
    NoOre = 4,

    /// <summary>The buyer cannot pay for one ore: she does not buy.</summary>
    BuyerIsOut = 5,

    /// <summary>The ore was sold and paid.</summary>
    Sold = 6,

    /// <summary>The ledger refused the deal: nothing changed hands.</summary>
    LedgerSaidNo = 7,

    /// <summary>The order is the player's.</summary>
    OrderIsYours = 8,

    /// <summary>Another player has the order.</summary>
    OrderIsTaken = 9,

    /// <summary>The order is filled: nothing more is wanted.</summary>
    OrderIsFilled = 10,

    /// <summary>The order has not been taken by the player who would deliver on it.</summary>
    TakeItFirst = 11,

    /// <summary>The ore was delivered on the order and paid.</summary>
    Delivered = 12,

    /// <summary>The order's taker has been gone for a while: the order hangs on the board again.</summary>
    OrderIsBack = 13,

    /// <summary>The ore was delivered on the order that <see cref="Told.Player"/> has, who was paid.</summary>
    DeliveredFor = 14,

    /// <summary><see cref="Told.Player"/> delivered ore on this player's order, and this player was paid.</summary>
    DeliveredForYou = 15,

    /// <summary>The order is <see cref="Told.Player"/>'s, and was not when the presser read the board: nothing was delivered.</summary>
    OrderIsNow = 16,
}

/// <summary>
/// Server to client, reliable: the buoy <paramref name="SensorId"/> has begun to notice another player,
/// <paramref name="PlayerId"/>, and calls so that everyone near it hears. The noticed player itself is told by its own
/// notices (<see cref="You.Sensors"/>).
/// </summary>
[MessagePackObject]
public sealed record BuoyCalls(
    [property: Key(0)] byte SensorId,
    [property: Key(1)] int PlayerId) : IMessage;
