namespace Gametest.Logic.Places;

/// <summary>
/// What follows a fall in a world where one practises: when the fallen stands up, and when all are whole. Both go by the
/// turn of the fall alone, so nothing is counted down and a turn may be skipped or come twice.
/// </summary>
/// <param name="UpAfterTurns">How many turns after its fall somebody stands up.</param>
/// <param name="WholeAfterTurns">How many turns after the last fall all are whole.</param>
public sealed record TrialRules(uint UpAfterTurns, uint WholeAfterTurns)
{
    /// <summary>Whether one who fell is on its feet again. A turn from before the fall is not.</summary>
    /// <param name="downedAt">The turn one fell in.</param>
    /// <param name="turn">The turn now.</param>
    /// <returns>True from <see cref="UpAfterTurns"/> turns after the fall.</returns>
    public bool IsUp(uint downedAt, uint turn) => turn >= (ulong)downedAt + UpAfterTurns;

    /// <summary>The turn from which all are whole; the last turn there is, if it would be past it.</summary>
    /// <param name="lastFall">The turn of the latest fall.</param>
    /// <returns>The turn.</returns>
    public uint WholeAt(uint lastFall) => (uint)Math.Min((ulong)lastFall + WholeAfterTurns, uint.MaxValue);

    /// <summary>How many turns are left to a turn; none once it is there or past.</summary>
    /// <param name="at">The turn something happens in: the one somebody stands up in, or <see cref="WholeAt"/>.</param>
    /// <param name="turn">The turn now.</param>
    /// <returns>The turns, never below 0.</returns>
    public static int TurnsLeft(uint at, uint turn) => (int)Math.Clamp((long)at - turn, 0, int.MaxValue);
}
