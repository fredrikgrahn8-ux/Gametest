namespace Gametest.Logic.Ledger;

/// <summary>What an account holds of a counted asset now.</summary>
/// <param name="Account">The holder's account text.</param>
/// <param name="Asset">Cells or ore.</param>
/// <param name="Amount">How much, more than 0.</param>
public sealed record LedgerHolding(string Account, string Asset, long Amount);
