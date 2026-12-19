namespace Gametest.Logic.Ledger;

/// <summary>The totals of a ledger.</summary>
/// <param name="Exists">The sum of all holder balances.</param>
/// <param name="Sourced">The sum of all amounts out of sources.</param>
/// <param name="Sunk">The sum of all amounts into sinks.</param>
/// <param name="Transfers">How many transfers are booked.</param>
public readonly record struct LedgerSum(long Exists, long Sourced, long Sunk, long Transfers)
{
    /// <summary>Whether what exists equals the sources minus the sinks.</summary>
    public bool Holds => Exists == Sourced - Sunk;
}
