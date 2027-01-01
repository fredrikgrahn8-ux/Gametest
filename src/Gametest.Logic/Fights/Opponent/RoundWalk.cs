namespace Gametest.Logic.Fights.Opponent;

/// <summary>
/// Steps along a <see cref="WatchRound"/>. In whole numbers: a leg is as long as its length to the nearest centimetre, and a
/// place on it is the nearest whole centimetre, so the same steps lead to the same place on every machine.
/// </summary>
public static class RoundWalk
{
    /// <summary>Where a place on the round is in the world.</summary>
    /// <param name="round">The round.</param>
    /// <param name="spot">The place on it.</param>
    /// <returns>The place in the world's centimetres.</returns>
    public static (int XCm, int ZCm) At(WatchRound round, RoundSpot spot)
    {
        ArgumentNullException.ThrowIfNull(round);
        var (from, to) = Ends(round, spot.Leg);
        var length = LengthCm(round, spot.Leg);
        return (Along(from.XCm, to.XCm), Along(from.ZCm, to.ZCm));

        int Along(int fromCm, int toCm) => fromCm + (int)Divided((long)(toCm - fromCm) * spot.CmAlong, length);
    }

    /// <summary>The place that is some way farther along the round.</summary>
    /// <param name="round">The round.</param>
    /// <param name="from">Where the step begins.</param>
    /// <param name="cm">How far it goes, in centimetres; more than a whole round goes round again.</param>
    /// <param name="back">Whether it goes the other way round.</param>
    /// <param name="stopsAtPosts">Whether it ends at the first post it comes to. A post it begins at does not hold it.</param>
    /// <returns>Where the step ends.</returns>
    public static RoundSpot Step(WatchRound round, RoundSpot from, int cm, bool back, bool stopsAtPosts)
    {
        ArgumentNullException.ThrowIfNull(round);
        ArgumentOutOfRangeException.ThrowIfNegative(cm);
        var (leg, along) = from;
        for (var left = cm; left > 0;)
        {
            if (back && along == 0)
            {
                leg = (leg + round.Corners.Count - 1) % round.Corners.Count;
                along = LengthCm(round, leg);
            }

            var toTheCorner = back ? along : LengthCm(round, leg) - along;
            if (left < toTheCorner)
            {
                return new(leg, back ? along - left : along + left);
            }

            left -= toTheCorner;
            (leg, along) = (back ? leg : Next(round, leg), 0);
            if (stopsAtPosts && IsAtPost(round, new(leg, along)))
            {
                break;
            }
        }

        return new(leg, along);
    }

    /// <summary>Whether a place on the round is one of its posts.</summary>
    /// <param name="round">The round.</param>
    /// <param name="spot">The place on it.</param>
    /// <returns>True at every second corner, from the first.</returns>
    public static bool IsAtPost(WatchRound round, RoundSpot spot)
    {
        ArgumentNullException.ThrowIfNull(round);
        return spot.CmAlong == 0 && spot.Leg % 2 == 0;
    }

    /// <summary>The place on the round that is nearest to a place in the world; of several as near, the first from the start.</summary>
    /// <param name="round">The round.</param>
    /// <param name="xCm">The world's x.</param>
    /// <param name="zCm">The world's z.</param>
    /// <returns>The place on the round.</returns>
    public static RoundSpot Nearest(WatchRound round, int xCm, int zCm)
    {
        ArgumentNullException.ThrowIfNull(round);
        return Enumerable.Range(0, round.Corners.Count).Select(leg => NearestOn(round, leg, xCm, zCm)).MinBy(AwaySquared);

        long AwaySquared(RoundSpot spot)
        {
            var at = At(round, spot);
            long dx = at.XCm - xCm;
            long dz = at.ZCm - zCm;
            return (dx * dx) + (dz * dz);
        }
    }

    /// <summary>The place on one leg of the round that is nearest to a place in the world. The far end of the leg is where the next one begins.</summary>
    /// <param name="round">The round.</param>
    /// <param name="leg">The leg.</param>
    /// <param name="xCm">The world's x.</param>
    /// <param name="zCm">The world's z.</param>
    /// <returns>The place on the round.</returns>
    public static RoundSpot NearestOn(WatchRound round, int leg, int xCm, int zCm)
    {
        ArgumentNullException.ThrowIfNull(round);
        var (from, to) = Ends(round, leg);
        var length = LengthCm(round, leg);
        long dx = to.XCm - from.XCm;
        long dz = to.ZCm - from.ZCm;
        var along = (dx * (xCm - from.XCm)) + (dz * (zCm - from.ZCm));
        var cm = Math.Clamp(Divided(along * length, (dx * dx) + (dz * dz)), 0, length);
        return cm == length ? new(Next(round, leg), 0) : new(leg, (int)cm);
    }

    /// <summary>Whether the shorter way round from one place to another goes back. When both are as long, it does not.</summary>
    /// <param name="round">The round.</param>
    /// <param name="from">The place one is at.</param>
    /// <param name="to">The place one goes to.</param>
    /// <returns>True when back is shorter.</returns>
    public static bool GoesBack(WatchRound round, RoundSpot from, RoundSpot to)
    {
        ArgumentNullException.ThrowIfNull(round);
        var forward = AheadCm(round, from, to);
        return WholeCm(round) - forward < forward;
    }

    // How far it is from one place on the round to another, the way that it is walked.
    internal static int AheadCm(WatchRound round, RoundSpot from, RoundSpot to)
    {
        var whole = WholeCm(round);
        return (FromTheStart(round, to.Leg) + to.CmAlong - FromTheStart(round, from.Leg) - from.CmAlong + whole) % whole;
    }

    // How long the whole round is.
    internal static int WholeCm(WatchRound round) => FromTheStart(round, round.Corners.Count);

    private static int FromTheStart(WatchRound round, int legs)
    {
        var cm = 0;
        for (var leg = 0; leg < legs; leg++)
        {
            cm += LengthCm(round, leg);
        }

        return cm;
    }

    private static int Next(WatchRound round, int leg) => (leg + 1) % round.Corners.Count;

    private static ((int XCm, int ZCm) From, (int XCm, int ZCm) To) Ends(WatchRound round, int leg) =>
        (round.Corners[leg], round.Corners[Next(round, leg)]);

    private static int LengthCm(WatchRound round, int leg)
    {
        var (from, to) = Ends(round, leg);
        long dx = to.XCm - from.XCm;
        long dz = to.ZCm - from.ZCm;
        return (int)Math.Round(Math.Sqrt((dx * dx) + (dz * dz)), MidpointRounding.AwayFromZero);
    }

    // To the nearest whole number, a half away from zero.
    private static long Divided(long value, long by) => (value + (Math.Sign(value) * (by / 2))) / by;
}
