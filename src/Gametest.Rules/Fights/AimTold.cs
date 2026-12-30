namespace Gametest.Rules.Fights;

/// <summary>
/// Whether another still takes aim, by what was told of it once and the client's own clock since. All that is shown of an aim asks here,
/// the stance as well as what is heard and said, so that it is over for all of them at once.
/// </summary>
public static class AimTold
{
    /// <summary>
    /// A server that has taken up somebody in the middle of an aim lets the shot go at most so many turns after its time. Later than that
    /// it lets go of the aim (<see cref="IsTooLate"/>).
    /// </summary>
    public const int LetGoAfterTurns = 3;

    // What the server tells last is up to a turn old when it is sent, and a little on its way.
    private const int OnItsWayTurns = 2;

    /// <summary>
    /// So many turns after the shot should have gone an aim is over that nothing more has been told of: the server that knew of it may
    /// have fallen, and nobody stands and aims for ever. It is longer than any server waits, so that no aim goes out before its burst.
    /// </summary>
    public const int EndsTurnsAfter = LetGoAfterTurns + OnItsWayTurns;

    // What is left of an aim is never told as less: that it went is the shot's to say.
    private const double LeastSeconds = 0.1;

    /// <summary>Whether an aim that was brought from another server has come too late for its shot.</summary>
    /// <param name="goesAt">The turn that the shot was to go in.</param>
    /// <param name="turn">The turn that is run.</param>
    public static bool IsTooLate(uint goesAt, uint turn) => unchecked((int)(turn - goesAt)) > LetGoAfterTurns;

    /// <summary>Whether he still takes aim.</summary>
    /// <param name="goesAt">The turn that the shot goes in, as it was told (<see cref="Protocol.Other"/>); 0 for one who takes no aim.</param>
    /// <param name="toldIn">The turn that it was in the world when that was told.</param>
    /// <param name="sinceMs">How long ago that is by the client's own clock, in milliseconds.</param>
    public static bool IsOn(uint goesAt, uint toldIn, long sinceMs) =>
        goesAt != 0 && sinceMs < MsLeft(goesAt, toldIn) + (EndsTurnsAfter * TurnClock.TurnMilliseconds);

    /// <summary>How long it is until the shot is to go.</summary>
    /// <param name="goesAt">As for <see cref="IsOn"/>.</param>
    /// <param name="toldIn">As for <see cref="IsOn"/>.</param>
    /// <param name="sinceMs">As for <see cref="IsOn"/>.</param>
    /// <returns>The seconds, never less than a tenth while the aim is on; 0 when it is not.</returns>
    public static double SecondsLeft(uint goesAt, uint toldIn, long sinceMs) =>
        IsOn(goesAt, toldIn, sinceMs) ? Math.Max((MsLeft(goesAt, toldIn) - sinceMs) / 1_000.0, LeastSeconds) : 0;

    /// <summary>Whether a newer pair of turn and time says that less is left of the same aim than the pair that is kept: then the kept one came late, and all that is counted from it is too much.</summary>
    /// <param name="goesAt">As for <see cref="IsOn"/>.</param>
    /// <param name="toldIn">The kept pair's turn.</param>
    /// <param name="sinceMs">How long ago the kept pair's time is, in milliseconds.</param>
    /// <param name="toldNow">The turn that is told now.</param>
    public static bool LeavesLess(uint goesAt, uint toldIn, long sinceMs, uint toldNow) => MsLeft(goesAt, toldNow) < MsLeft(goesAt, toldIn) - sinceMs;

    /// <summary>How much of an aim has gone. It is reckoned from its end, so one that is told of late begins in the middle.</summary>
    /// <param name="goesAt">As for <see cref="IsOn"/>.</param>
    /// <param name="toldIn">As for <see cref="IsOn"/>.</param>
    /// <param name="sinceMs">As for <see cref="IsOn"/>.</param>
    /// <param name="aimTurns">How many turns the whole of it is.</param>
    /// <returns>From 0 to 1, and 1 for as long as the shot is waited for.</returns>
    public static double Share(uint goesAt, uint toldIn, long sinceMs, int aimTurns) =>
        Math.Clamp(1 - ((MsLeft(goesAt, toldIn) - sinceMs) / (double)(Math.Max(1, aimTurns) * TurnClock.TurnMilliseconds)), 0, 1);

    // From when it was told; less than nought when the shot should have gone before that.
    private static long MsLeft(uint goesAt, uint toldIn) => (long)unchecked((int)(goesAt - toldIn)) * TurnClock.TurnMilliseconds;
}
