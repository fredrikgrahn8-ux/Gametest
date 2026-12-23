namespace Gametest.Logic.Ledger;

/// <summary>What came of asking the ledger to book a transfer. Only <see cref="Booked"/> changes anything.</summary>
public enum BookOutcome : byte
{
    /// <summary>The transfer was booked: two entries and two balances changed.</summary>
    Booked = 0,

    /// <summary>The key was booked before; nothing changes.</summary>
    Duplicate = 1,

    /// <summary>The transfer breaks a rule of its own (key, amount, reason, direction).</summary>
    Invalid = 2,

    /// <summary>An account is not a holder, a named source or a named sink.</summary>
    UnknownAccount = 3,

    /// <summary>A holder would go below 0.</summary>
    Lacking = 4,

    /// <summary>The sender is not the running instance of its cell server; nothing changes.</summary>
    Fenced = 5,

    /// <summary>An account did not hold what the sender expected (<see cref="Transfer.Expects"/>): its copy was old. Nothing changes.</summary>
    Changed = 6,
}
