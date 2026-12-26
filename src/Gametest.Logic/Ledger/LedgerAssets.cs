using System.Globalization;
using Gametest.Logic.Outposts;

namespace Gametest.Logic.Ledger;

/// <summary>
/// What a transfer moves: <see cref="Cells"/>, the money, <see cref="Ore"/>, a count that never lies on the ground, (a thing's charge is counted in cells, one cell a Wh), or one thing, written <c>crate-&lt;id&gt;</c> with a positive id
/// in plain digits. A thing is moved one at a time and is held by at most one account.
/// </summary>
public static class LedgerAssets
{
    /// <summary>The money; every transfer that names no asset moves cells.</summary>
    public const string Cells = "cells";

    /// <summary>Ore, counted whole: it lies in a thing's account or a player's, never on the ground, and is lost to a sink.</summary>
    public const string Ore = "ore";

    private const string CratePrefix = "crate-";
    private const string PaperPrefix = "order-";

    /// <summary>The asset of one crate.</summary>
    /// <param name="id">The crate's id, 1 or more.</param>
    /// <returns>The asset text.</returns>
    public static string Crate(int id)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(id, 1);
        return CratePrefix + id.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The asset of one order's paper: whoever holds it has taken the order. It weighs nothing and is no thing.</summary>
    /// <param name="id">The order's id, 1 or more.</param>
    /// <returns>The asset text.</returns>
    public static string Paper(int id)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(id, 1);
        return PaperPrefix + id.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Whether an asset is <see cref="Cells"/>, <see cref="Ore"/>, a well-formed thing or an order's paper.</summary>
    /// <param name="asset">The asset text.</param>
    /// <returns>True when the ledger may book it.</returns>
    public static bool IsValid(string? asset) => asset == Cells || asset == Ore || IsSingle(asset);

    /// <summary>Whether there is only one of an asset, held by one at a time and made once: a thing or an order's paper.</summary>
    /// <param name="asset">The asset text.</param>
    /// <returns>True for one of a kind.</returns>
    public static bool IsSingle(string? asset) => IsThing(asset) || IsPaper(asset);

    /// <summary>Whether an asset is an order's paper: <c>order-</c> and an id as a thing's.</summary>
    /// <param name="asset">The asset text.</param>
    /// <returns>True for a paper.</returns>
    public static bool IsPaper(string? asset) => HasId(asset, PaperPrefix);

    /// <summary>Whether an asset is a well-formed thing: <c>crate-</c> and an id from 1 to <see cref="int.MaxValue"/> without leading zeros.</summary>
    /// <param name="asset">The asset text.</param>
    /// <returns>True for a thing.</returns>
    public static bool IsThing(string? asset) => HasId(asset, CratePrefix);

    /// <summary>The player whose backpack an asset is (<see cref="Backpacks"/>); 0 for any other asset.</summary>
    /// <param name="asset">The asset text.</param>
    /// <returns>The player, or 0.</returns>
    public static int BackpackOwner(string? asset) =>
        IsThing(asset) ? Backpacks.OwnerOf(int.Parse(asset!.AsSpan(CratePrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture)) : 0;

    private static bool HasId(string? asset, string prefix)
    {
        if (asset is null || !asset.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var digits = asset[prefix.Length..];
        // NumberStyles.None takes only the digits 0-9: no sign, no space; printing back refuses leading zeros.
        return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            && id >= 1
            && id.ToString(CultureInfo.InvariantCulture) == digits;
    }
}
