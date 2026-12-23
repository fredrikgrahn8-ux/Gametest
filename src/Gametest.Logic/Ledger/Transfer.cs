namespace Gametest.Logic.Ledger;

/// <summary>A request to move cells, or one thing, from one account to another, once per key.</summary>
/// <param name="Key">1 to 96 characters of a-z, 0-9, '-', ':' and '.'.</param>
/// <param name="From">A holder, a thing's account or a source.</param>
/// <param name="To">A holder, a thing's account or a sink.</param>
/// <param name="Amount">1 to 1 000 000 whole cells, each of a thing's cells one Wh; exactly 1 of a thing.</param>
/// <param name="Reason">Up to 64 characters.</param>
/// <param name="Asset">What moves: <see cref="LedgerAssets.Cells"/>, <see cref="LedgerAssets.Ore"/> or a thing; the ground takes and gives only things, and a thing's account only cells or ore.</param>
public sealed record Transfer(string Key, string From, string To, long Amount, string Reason, string Asset = LedgerAssets.Cells)
{
    /// <summary>The longest key.</summary>
    public const int MaxKeyLength = 96;

    /// <summary>The most one transfer may move.</summary>
    public const long MaxAmount = 1_000_000;

    /// <summary>The longest reason.</summary>
    public const int MaxReasonLength = 64;

    /// <summary>Checks a transfer against the rules that need no book.</summary>
    /// <param name="t">The transfer.</param>
    /// <returns><see cref="BookOutcome.Booked"/> when valid, else <see cref="BookOutcome.Invalid"/> or <see cref="BookOutcome.UnknownAccount"/>.</returns>
    public static BookOutcome Check(Transfer t)
    {
        ArgumentNullException.ThrowIfNull(t);
        var thing = LedgerAssets.IsThing(t.Asset);
        if (!ValidKey(t.Key) || t.Amount < 1 || t.Amount > (thing ? 1 : MaxAmount)
            || t.Reason is null || t.Reason.Length > MaxReasonLength || !LedgerAssets.IsValid(t.Asset))
        {
            return BookOutcome.Invalid;
        }

        if (!LedgerAccount.TryParse(t.From, out var from) || !LedgerAccount.TryParse(t.To, out var to)
            || !LedgerNames.IsNamed(from) || !LedgerNames.IsNamed(to))
        {
            return BookOutcome.UnknownAccount;
        }

        if (from == to || from.Kind == AccountKind.Sink || to.Kind == AccountKind.Source
            || (!thing && (from.Kind == AccountKind.Ground || to.Kind == AccountKind.Ground))
            || (thing && (from.Kind == AccountKind.Thing || to.Kind == AccountKind.Thing)))
        {
            return BookOutcome.Invalid;
        }

        return BookOutcome.Booked;
    }

    private static bool ValidKey(string? key) =>
        key is { Length: >= 1 and <= MaxKeyLength }
        && key.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c is '-' or ':' or '.');
}
