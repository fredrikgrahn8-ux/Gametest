using System.Globalization;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;

namespace Gametest.Logic.Ledger;

/// <summary>The kinds of account.</summary>
public enum AccountKind
{
    /// <summary>A player's holding: never below 0.</summary>
    Holder,

    /// <summary>Where cells come from: no balance limit, only gives.</summary>
    Source,

    /// <summary>Where cells go: only receives.</summary>
    Sink,

    /// <summary>The ground, where things lie: a holder like a player, never below 0, and it holds only things.</summary>
    Ground,

    /// <summary>A thing that holds charge or ore: a holder like a player, never below 0, and it holds only cells or ore; a backpack and the silo things too.</summary>
    Thing,

    /// <summary>Someone in the world who is not a player, with a treasury and a store of its own: a holder of cells and ore, never below 0.</summary>
    Actor,

    /// <summary>An order: the pay set aside for it, and its paper while no one has taken it; a holder of cells and of its paper, never below 0.</summary>
    Order,

    /// <summary>A player's locker at the outpost: a holder of things only, and of as many as are put in it.</summary>
    Locker,

    /// <summary>The bank's vault: a holder of things only, the casings of the cells it keeps.</summary>
    Vault,
}

/// <summary>An account, written as <c>player:&lt;id&gt;</c>, <c>source:&lt;name&gt;</c>, <c>sink:&lt;name&gt;</c>, <c>ground</c>, <c>thing:&lt;id&gt;</c> <c>actor:&lt;name&gt;</c>, <c>order:&lt;id&gt;</c> <c>locker:&lt;player&gt;</c> or <c>vault</c>.</summary>
/// <param name="Kind">What kind of account it is.</param>
/// <param name="Name">The player id in digits for a holder, the name for a source, a sink or an actor, empty for the ground and the vault, the thing's or the order's id in digits for one of those.</param>
public readonly record struct LedgerAccount(AccountKind Kind, string Name)
{
    /// <summary>The text of the ground's account.</summary>
    public const string Ground = "ground";

    /// <summary>The text of the bank's vault.</summary>
    public const string Vault = "vault";

    /// <summary>The text of the sink that what a player throws away goes to, for good. What went there is still told of by <see cref="LedgerBook.Things"/>.</summary>
    public const string ThrownAway = "sink:thrown-away";

    private const string PlayerPrefix = "player:";
    private const string SourcePrefix = "source:";
    private const string SinkPrefix = "sink:";
    private const string ThingPrefix = "thing:";
    private const string ActorPrefix = "actor:";
    private const string OrderPrefix = "order:";
    private const string LockerPrefix = "locker:";

    /// <summary>The text form of a player's account.</summary>
    /// <param name="id">The player id, 0 or more.</param>
    /// <returns>The account text.</returns>
    public static string Player(int id) => PlayerPrefix + id.ToString(CultureInfo.InvariantCulture);

    /// <summary>The text form of a thing's account, where its charge is held.</summary>
    /// <param name="id">The thing's id, 1 or more.</param>
    /// <returns>The account text.</returns>
    public static string Thing(int id)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(id, 1);
        return ThingPrefix + id.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The text form of an actor's account, where its cells and its ore are.</summary>
    /// <param name="name">The actor's name, one of <see cref="LedgerNames.Actors"/>.</param>
    /// <returns>The account text.</returns>
    public static string Actor(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        return ActorPrefix + name;
    }

    /// <summary>The text form of an order's account.</summary>
    /// <param name="id">The order's id, 1 or more.</param>
    /// <returns>The account text.</returns>
    public static string Order(int id)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(id, 1);
        return OrderPrefix + id.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The text form of a player's locker.</summary>
    /// <param name="player">The player id, 0 or more.</param>
    /// <returns>The account text.</returns>
    public static string Locker(int player) => LockerPrefix + player.ToString(CultureInfo.InvariantCulture);

    /// <summary>Whether the account holds what it has, and is never below 0: every kind but a source and a sink.</summary>
    public bool IsHolder => Kind is not (AccountKind.Source or AccountKind.Sink);

    /// <summary>Whether it is what lies in a backpack (<see cref="Backpacks"/>), left where its owner fell.</summary>
    public bool IsBackpack => Kind == AccountKind.Thing && Backpacks.Is(int.Parse(Name, NumberStyles.None, CultureInfo.InvariantCulture));

    /// <summary>Whether it is what lies in the silo (<see cref="Silo.ThingId"/>): its ore, and the things put in it.</summary>
    public bool IsSilo => Kind == AccountKind.Thing && Name == Silo.ThingId.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Whether an account of this kind may give or take an asset: the ground, a locker and the vault only things; a thing and an actor only cells
    /// and ore, but a backpack and the silo things too, though no backpack; an order only cells and papers; a player, a source and a sink anything.
    /// </summary>
    /// <param name="asset">A valid asset.</param>
    /// <returns>True when it may.</returns>
    public bool Takes(string asset) => Kind switch
    {
        AccountKind.Ground or AccountKind.Locker or AccountKind.Vault => LedgerAssets.IsThing(asset),
        AccountKind.Thing when IsBackpack || IsSilo => LedgerAssets.BackpackOwner(asset) == 0 && !LedgerAssets.IsPaper(asset),
        AccountKind.Thing or AccountKind.Actor => !LedgerAssets.IsSingle(asset),
        AccountKind.Order => asset == LedgerAssets.Cells || LedgerAssets.IsPaper(asset),
        _ => true,
    };

    /// <summary>Reads an account from its text form.</summary>
    /// <param name="text">The text.</param>
    /// <param name="account">The account when the text is one.</param>
    /// <returns>True when the text is a well-formed account.</returns>
    public static bool TryParse(string? text, out LedgerAccount account)
    {
        account = default;
        if (text is null)
        {
            return false;
        }

        if (text == Ground)
        {
            account = new LedgerAccount(AccountKind.Ground, string.Empty);
            return true;
        }

        if (text == Vault)
        {
            account = new LedgerAccount(AccountKind.Vault, string.Empty);
            return true;
        }

        if (TryId(text, PlayerPrefix, 0, out var player))
        {
            account = new LedgerAccount(AccountKind.Holder, player);
            return true;
        }

        if (TryId(text, ThingPrefix, 1, out var thing))
        {
            account = new LedgerAccount(AccountKind.Thing, thing);
            return true;
        }

        if (TryId(text, OrderPrefix, 1, out var order))
        {
            account = new LedgerAccount(AccountKind.Order, order);
            return true;
        }

        if (TryId(text, LockerPrefix, 0, out var locker))
        {
            account = new LedgerAccount(AccountKind.Locker, locker);
            return true;
        }

        if (TryName(text, ActorPrefix, out var actor))
        {
            account = new LedgerAccount(AccountKind.Actor, actor);
            return true;
        }

        if (TryName(text, SourcePrefix, out var source))
        {
            account = new LedgerAccount(AccountKind.Source, source);
            return true;
        }

        if (TryName(text, SinkPrefix, out var sink))
        {
            account = new LedgerAccount(AccountKind.Sink, sink);
            return true;
        }

        return false;
    }

    /// <inheritdoc />
    public override string ToString() => Kind switch
    {
        AccountKind.Holder => PlayerPrefix + Name,
        AccountKind.Source => SourcePrefix + Name,
        AccountKind.Ground => Ground,
        AccountKind.Vault => Vault,
        AccountKind.Thing => ThingPrefix + Name,
        AccountKind.Actor => ActorPrefix + Name,
        AccountKind.Order => OrderPrefix + Name,
        AccountKind.Locker => LockerPrefix + Name,
        _ => SinkPrefix + Name,
    };

    private static bool TryId(string text, string prefix, int min, out string digits)
    {
        digits = string.Empty;
        if (!text.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var rest = text[prefix.Length..];
        if (rest.Length == 0 || !rest.All(char.IsAsciiDigit)
            || !int.TryParse(rest, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            || id < min || id.ToString(CultureInfo.InvariantCulture) != rest)
        {
            return false;
        }

        digits = rest;
        return true;
    }

    private static bool TryName(string text, string prefix, out string name)
    {
        name = string.Empty;
        if (!text.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var rest = text[prefix.Length..];
        if (rest.Length == 0 || !rest.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-'))
        {
            return false;
        }

        name = rest;
        return true;
    }
}
