namespace Gametest.Rules.Fights;

/// <summary>
/// Whether another still takes aim, by what was told of it once and the client's own clock since. All that is shown of an aim asks here,
/// the stance as well as what is heard and said, so that it is over for all of them at once.
/// </summary>
public static class AimTold
{
    /// <summary>
    /// So many turns after the shot should have gone an aim is over that nothing more has been told of: the server that knew of it may
    /// have fallen, and nobody stands and aims for ever.
    /// </summary>
    public const int EndsTurnsAfter = 3;

    // What is left of an aim is never told as less: that it went is the shot's to say.
    private const double LeastSeconds = 0.1;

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

    // From when it was told; less than nought when the shot should have gone before that.
    private static long MsLeft(uint goesAt, uint toldIn) => (long)unchecked((int)(goesAt - toldIn)) * TurnClock.TurnMilliseconds;
}
