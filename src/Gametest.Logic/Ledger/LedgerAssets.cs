using System.Globalization;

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

    /// <summary>The asset of one crate.</summary>
    /// <param name="id">The crate's id, 1 or more.</param>
    /// <returns>The asset text.</returns>
    public static string Crate(int id)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(id, 1);
        return CratePrefix + id.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Whether an asset is <see cref="Cells"/>, <see cref="Ore"/> or a well-formed thing.</summary>
    /// <param name="asset">The asset text.</param>
    /// <returns>True when the ledger may book it.</returns>
    public static bool IsValid(string? asset) => asset == Cells || asset == Ore || IsThing(asset);

    /// <summary>Whether an asset is a well-formed thing: <c>crate-</c> and an id from 1 to <see cref="int.MaxValue"/> without leading zeros.</summary>
    /// <param name="asset">The asset text.</param>
    /// <returns>True for a thing.</returns>
    public static bool IsThing(string? asset)
    {
        if (asset is null || !asset.StartsWith(CratePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var digits = asset[CratePrefix.Length..];
        // NumberStyles.None takes only the digits 0-9: no sign, no space; printing back refuses leading zeros.
        return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            && id >= 1
            && id.ToString(CultureInfo.InvariantCulture) == digits;
    }
}
