namespace Gametest.Logic.Ledger;

/// <summary>One movement of an asset from an account to another, inside a <see cref="Transfer"/>.</summary>
/// <param name="From">Who gives.</param>
/// <param name="To">Who takes.</param>
/// <param name="Amount">How much, as in a <see cref="Transfer"/>.</param>
/// <param name="Asset">What moves.</param>
public readonly record struct TransferLeg(string From, string To, long Amount, string Asset);

/// <summary>What a transfer was reckoned on: an account, one it touches or another, holds just this much before it (<see cref="Transfer.Expects"/>).</summary>
/// <param name="Account">The account.</param>
/// <param name="Asset">The asset.</param>
/// <param name="Balance">What it must hold.</param>
public readonly record struct ExpectedBalance(string Account, string Asset, long Balance);

/// <summary>
/// A request to move cells, or one thing, from one account to another, once per key. With <see cref="And"/> more than one
/// thing moves under the key, such as ore one way and cells the other: all of it or none.
/// </summary>
/// <param name="Key">1 to 96 characters of a-z, 0-9, '-', ':' and '.'.</param>
/// <param name="From">A holder, a thing's account or a source.</param>
/// <param name="To">A holder, a thing's account or a sink.</param>
/// <param name="Amount">1 to 1 000 000 whole cells, each of a thing's cells one Wh; exactly 1 of a thing.</param>
/// <param name="Reason">Up to 64 characters.</param>
/// <param name="Asset">What moves: <see cref="LedgerAssets.Cells"/>, <see cref="LedgerAssets.Ore"/> or a thing; the ground takes and gives only things, and a thing's account only cells or ore, but a backpack's and the silo's things too.</param>
public sealed record Transfer(string Key, string From, string To, long Amount, string Reason, string Asset = LedgerAssets.Cells)
{
    /// <summary>The longest key.</summary>
    public const int MaxKeyLength = 96;

    /// <summary>The most one transfer may move.</summary>
    public const long MaxAmount = 1_000_000;

    /// <summary>The longest reason.</summary>
    public const int MaxReasonLength = 64;

    /// <summary>The most legs one key may move, the first included.</summary>
    public const int MaxLegs = 4;

    /// <summary>
    /// The most legs, the first included, when every one moves a backpack or what goes in or out of one: more things than a
    /// backpack holds of the smallest there is, so that a fall is one booking whatever was carried.
    /// </summary>
    public const int MaxBackpackLegs = 64;

    /// <summary>What else moves under the key, after the first; none for a plain transfer. None of it comes from a source.</summary>
    public IReadOnlyList<TransferLeg> And { get; init; } = [];

    /// <summary>
    /// What the sender reckoned on, such as the store a price follows from; none by default. Booked only when every one is
    /// so, else <see cref="BookOutcome.Changed"/>. Each names an account that may hold the asset, touched by a
    /// leg or not, such as the player who must have the order's paper.
    /// </summary>
    public IReadOnlyList<ExpectedBalance> Expects { get; init; } = [];

    /// <summary>Every leg in order: the transfer's own, then <see cref="And"/>.</summary>
    public IReadOnlyList<TransferLeg> Legs => [new(From, To, Amount, Asset), .. And];

    /// <summary>Every account and asset the transfer is worked out on, each once: those its legs move and those it <see cref="Expects"/>.</summary>
    public IReadOnlyList<(string Account, string Asset)> Touches =>
        [.. Legs.SelectMany(l => new[] { (l.From, l.Asset), (l.To, l.Asset) }).Concat(Expects.Select(e => (e.Account, e.Asset))).Distinct()];

    /// <summary>
    /// Works the legs out one after another on the balances given, and says what comes of the whole: a balance that is not as
    /// <see cref="Expects"/> says is <see cref="BookOutcome.Changed"/>, a holder below 0 is
    /// <see cref="BookOutcome.Lacking"/>, a holder of a thing that would hold two is <see cref="BookOutcome.Invalid"/>. A
    /// missing balance is 0. Only <see cref="BookOutcome.Booked"/> leaves balances that mean anything.
    /// </summary>
    /// <param name="balances">The balances of <see cref="Touches"/>, by account and asset; changed in place.</param>
    /// <returns>The outcome of the first leg that fails, or <see cref="BookOutcome.Booked"/>.</returns>
    public BookOutcome WorkOut(IDictionary<(string Account, string Asset), long> balances)
    {
        ArgumentNullException.ThrowIfNull(balances);
        if (Expects.Any(e => (balances.TryGetValue((e.Account, e.Asset), out var holds) ? holds : 0) != e.Balance))
        {
            return BookOutcome.Changed;
        }

        foreach (var leg in Legs)
        {
            _ = LedgerAccount.TryParse(leg.From, out var from);
            _ = LedgerAccount.TryParse(leg.To, out var to);
            balances.TryGetValue((leg.From, leg.Asset), out var gives);
            balances.TryGetValue((leg.To, leg.Asset), out var takes);
            if (from.IsHolder && gives < leg.Amount)
            {
                return BookOutcome.Lacking;
            }

            if (to.IsHolder && LedgerAssets.IsSingle(leg.Asset) && takes >= 1)
            {
                return BookOutcome.Invalid;
            }

            balances[(leg.From, leg.Asset)] = gives - leg.Amount;
            balances[(leg.To, leg.Asset)] = takes + leg.Amount;
        }

        return BookOutcome.Booked;
    }

    /// <summary>Checks a transfer against the rules that need no book: its key and reason, then each leg in order.</summary>
    /// <param name="t">The transfer.</param>
    /// <returns><see cref="BookOutcome.Booked"/> when valid, else <see cref="BookOutcome.Invalid"/> or <see cref="BookOutcome.UnknownAccount"/>.</returns>
    public static BookOutcome Check(Transfer t)
    {
        ArgumentNullException.ThrowIfNull(t);
        if (!ValidKey(t.Key) || t.Reason is null || t.Reason.Length > MaxReasonLength || t.And is null || t.And.Count >= MostLegs(t))
        {
            return BookOutcome.Invalid;
        }

        var legs = t.Legs;
        for (var i = 0; i < legs.Count; i++)
        {
            if (CheckLeg(legs[i], first: i == 0) is var check && check != BookOutcome.Booked)
            {
                return check;
            }
        }

        return t.Expects is not null && t.Expects.All(CanHold) ? BookOutcome.Booked : BookOutcome.Invalid;
    }

    private static int MostLegs(Transfer t) => t.Legs.All(IsOfABackpack) ? MaxBackpackLegs : MaxLegs;

    private static bool IsOfABackpack(TransferLeg leg) =>
        LedgerAssets.BackpackOwner(leg.Asset) != 0
        || (LedgerAccount.TryParse(leg.From, out var from) && from.IsBackpack)
        || (LedgerAccount.TryParse(leg.To, out var to) && to.IsBackpack);

    private static bool CanHold(ExpectedBalance e) =>
        LedgerAssets.IsValid(e.Asset) && LedgerAccount.TryParse(e.Account, out var account) && LedgerNames.IsNamed(account) && account.Takes(e.Asset);

    private static BookOutcome CheckLeg(TransferLeg leg, bool first)
    {
        if (!LedgerAssets.IsValid(leg.Asset) || leg.Amount < 1 || leg.Amount > (LedgerAssets.IsSingle(leg.Asset) ? 1 : MaxAmount))
        {
            return BookOutcome.Invalid;
        }

        if (!LedgerAccount.TryParse(leg.From, out var from) || !LedgerAccount.TryParse(leg.To, out var to)
            || !LedgerNames.IsNamed(from) || !LedgerNames.IsNamed(to))
        {
            return BookOutcome.UnknownAccount;
        }

        var oneWay = from != to && from.Kind != AccountKind.Sink && to.Kind != AccountKind.Source && (first || from.Kind != AccountKind.Source);
        return oneWay && from.Takes(leg.Asset) && to.Takes(leg.Asset) && GoesHome(leg.Asset, from, to) ? BookOutcome.Booked : BookOutcome.Invalid;
    }

    // A backpack goes from the starting kit to its owner or to the ground, and between those two: never to another, nor sold.
    private static bool GoesHome(string asset, LedgerAccount from, LedgerAccount to)
    {
        var owner = LedgerAssets.BackpackOwner(asset);
        return owner == 0 || (IsHome(from, owner) || from.Kind == AccountKind.Source) && IsHome(to, owner);
    }

    private static bool IsHome(LedgerAccount account, int owner) =>
        account.Kind == AccountKind.Ground || account.ToString() == LedgerAccount.Player(owner);

    private static bool ValidKey(string? key) =>
        key is { Length: >= 1 and <= MaxKeyLength }
        && key.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c is '-' or ':' or '.');
}
