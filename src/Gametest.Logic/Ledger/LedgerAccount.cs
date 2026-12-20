using System.Globalization;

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

    /// <summary>A thing that holds charge or ore: a holder like a player, never below 0, and it holds only cells or ore.</summary>
    Thing,
}

/// <summary>An account, written as <c>player:&lt;id&gt;</c>, <c>source:&lt;name&gt;</c>, <c>sink:&lt;name&gt;</c> <c>ground</c> or <c>thing:&lt;id&gt;</c>.</summary>
/// <param name="Kind">What kind of account it is.</param>
/// <param name="Name">The player id in digits for a holder, the name for a source or a sink, empty for the ground, the thing id in digits for a thing.</param>
public readonly record struct LedgerAccount(AccountKind Kind, string Name)
{
    /// <summary>The text of the ground's account.</summary>
    public const string Ground = "ground";

    private const string PlayerPrefix = "player:";
    private const string SourcePrefix = "source:";
    private const string SinkPrefix = "sink:";
    private const string ThingPrefix = "thing:";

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

    /// <summary>Whether the account holds what it has: a player, the ground or a thing, none ever below 0.</summary>
    public bool IsHolder => Kind is AccountKind.Holder or AccountKind.Ground or AccountKind.Thing;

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
        AccountKind.Thing => ThingPrefix + Name,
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
