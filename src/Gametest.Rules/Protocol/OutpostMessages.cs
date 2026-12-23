using MessagePack;

namespace Gametest.Rules.Protocol;

/// <summary>
/// Client to server, reliable: sell ore at the buyer's counter, which must be in reach. As much is sold as one weighing
/// takes and the buyer can pay for. The answer is a <see cref="Told"/>.
/// </summary>
[MessagePackObject]
public sealed record SellOre : IMessage;

/// <summary>
/// Server to client, reliable, to each player in town when it changes, and when the player comes into town: the buyer's
/// price for one ore in Wh, her cells in Wh and the ore in her store, as the ledger has them.
/// </summary>
[MessagePackObject]
public sealed record OutpostNow(
    [property: Key(0)] int PriceWh,
    [property: Key(1)] long TreasuryWh,
    [property: Key(2)] long StoreOre) : IMessage;

/// <summary>
/// Server to client, reliable, to the presser only: what came of a press that the outpost has a rule for.
/// <paramref name="What"/> is a <see cref="ToldWhat"/> as a byte; <paramref name="Ore"/> and <paramref name="Wh"/> are the
/// ore that went and the cells that came, 0 when nothing did. <c>Gametest.Rules.OutpostText</c> has the words.
/// </summary>
[MessagePackObject]
public sealed record Told(
    [property: Key(0)] byte What,
    [property: Key(1)] int Ore = 0,
    [property: Key(2)] int Wh = 0) : IMessage;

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
}
