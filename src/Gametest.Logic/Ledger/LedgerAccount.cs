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
}

/// <summary>An account, written as <c>player:&lt;id&gt;</c>, <c>source:&lt;name&gt;</c>, <c>sink:&lt;name&gt;</c> or <c>ground</c>.</summary>
/// <param name="Kind">What kind of account it is.</param>
/// <param name="Name">The player id in digits for a holder, the name for a source or a sink, empty for the ground.</param>
public readonly record struct LedgerAccount(AccountKind Kind, string Name)
{
    /// <summary>The text of the ground's account.</summary>
    public const string Ground = "ground";

    private const string PlayerPrefix = "player:";
    private const string SourcePrefix = "source:";
    private const string SinkPrefix = "sink:";

    /// <summary>The text form of a player's account.</summary>
    /// <param name="id">The player id, 0 or more.</param>
    /// <returns>The account text.</returns>
    public static string Player(int id) => PlayerPrefix + id.ToString(CultureInfo.InvariantCulture);

    /// <summary>Whether the account holds what it has: a player or the ground, neither ever below 0.</summary>
    public bool IsHolder => Kind is AccountKind.Holder or AccountKind.Ground;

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

        if (text.StartsWith(PlayerPrefix, StringComparison.Ordinal))
        {
            var digits = text[PlayerPrefix.Length..];
            if (digits.Length == 0 || !digits.All(char.IsAsciiDigit)
                || !int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
                || id.ToString(CultureInfo.InvariantCulture) != digits)
            {
                return false;
            }

            account = new LedgerAccount(AccountKind.Holder, digits);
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
        _ => SinkPrefix + Name,
    };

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
