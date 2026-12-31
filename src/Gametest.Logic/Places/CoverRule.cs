namespace Gametest.Logic.Places;

/// <summary>
/// The one rule for what stands between two, things and ground: whether the one sees and hits the other at all, and how well
/// the one who is shot at is covered. What is hidden is hidden from both. A thing hides when the line between them meets it
/// below its top, from the eyes of either. One sees past its corner when the line moved to the side is free, the two of them
/// moved out past the corner and never into a thing or through one, and one of the two stands at that corner: he sees and
/// shoots past in full, and has the thing's cover himself. What the line goes over covers whoever stands close behind it,
/// but from nobody who stands at it too. The ground hides, and has no corner.
/// </summary>
public static class CoverRule
{
    /// <summary>What covers the one at the second place against the one at the first.</summary>
    /// <param name="ground">The ground, or null for level ground.</param>
    /// <param name="fromXCm">The x of the one who shoots, in centimetres.</param>
    /// <param name="fromZCm">His z, in centimetres.</param>
    /// <param name="toXCm">The x of the one who is shot at, in centimetres.</param>
    /// <param name="toZCm">His z, in centimetres.</param>
    /// <param name="things">What stands there: at least all that comes within <see cref="CoverReach.CornerCm"/> of the line. What hides nobody is left out. Each of them is one thing, also when they touch: a low wall in pieces covers piece by piece, and a place for a fight has each low thing whole.</param>
    /// <param name="reach">How close one stands to have cover.</param>
    /// <returns>The least that anything lets through, and what does it: of two that do the same, the one that the line meets first.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A place lies outside the small world.</exception>
    public static Stood Between(
        Ground? ground, int fromXCm, int fromZCm, int toXCm, int toZCm, ReadOnlySpan<Solid> things, CoverReach reach)
    {
        // One line has one answer, whoever asks: it is reckoned from the same end always, to the last decimal.
        var turned = fromXCm > toXCm || (fromXCm == toXCm && fromZCm > toZCm);
        var line = turned ? new Line(toXCm, toZCm, fromXCm, fromZCm) : new Line(fromXCm, fromZCm, toXCm, toZCm);
        var hidden = Stood.Nothing;
        var covered = Stood.Nothing;
        for (var i = 0; i < things.Length; i++)
        {
            var on = things[i].On;
            if (on.Crossed(line.XCm, line.ZCm, line.EndXCm, line.EndZCm) is not { } across)
            {
                continue;
            }

            var at = turned ? 1 - across.Leave : across.Enter;
            if (Hides(ground, line, things[i]))
            {
                hidden = Least(hidden, new(Covered.Hidden, i, at));
            }
            else if (IsNear(on, toXCm, toZCm, reach.NearCm) && !IsNear(on, fromXCm, fromZCm, reach.NearCm)
                && Sightline.PassesBothWays(ground, line.XCm, line.ZCm, line.EndXCm, line.EndZCm, on, things[i].HeightCm, endsInside: true))
            {
                covered = Least(covered, new(DegreeOf(things[i]), i, at));
            }
        }

        if (hidden.By == Covered.Hidden)
        {
            var left = IsWayRound(ground, line, 1, things, reach);
            var right = IsWayRound(ground, line, -1, things, reach);
            if (!left && !right)
            {
                return hidden;
            }

            for (var i = 0; i < things.Length; i++)
            {
                var on = things[i].On;
                if (Hides(ground, line, things[i]) && IsAt(on, toXCm, toZCm) && !IsAt(on, fromXCm, fromZCm)
                    && on.Crossed(line.XCm, line.ZCm, line.EndXCm, line.EndZCm) is { } across)
                {
                    covered = Least(covered, new(DegreeOf(things[i]), i, turned ? 1 - across.Leave : across.Enter));
                }
            }

            bool IsAt(Obstacle on, int xCm, int zCm) =>
                (left && IsAtCorner(line, 1, on, xCm, zCm, reach)) || (right && IsAtCorner(line, -1, on, xCm, zCm, reach));
        }

        return ground is not null && Sightline.GroundStopsAt(ground, fromXCm, fromZCm, toXCm, toZCm) is { } share
            ? new(Covered.Hidden, Stood.Ground, share)
            : covered;
    }

    private static bool Hides(Ground? ground, Line line, Solid thing) =>
        !Sightline.PassesBothWays(ground, line.XCm, line.ZCm, line.EndXCm, line.EndZCm, thing.On, thing.HeightCm, endsInside: false);

    // Whether the two see each other when both are moved to one side: 1 is to the left of the line, -1 to the right.
    private static bool IsWayRound(Ground? ground, Line line, int side, ReadOnlySpan<Solid> things, CoverReach reach)
    {
        // Each thing that hides is to have one of the two at a corner of its own. That is seldom so, and costs little to ask.
        foreach (var thing in things)
        {
            if (Hides(ground, line, thing)
                && !IsAtCorner(line, side, thing.On, line.XCm, line.ZCm, reach) && !IsAtCorner(line, side, thing.On, line.EndXCm, line.EndZCm, reach))
            {
                return false;
            }
        }

        // They keep the height they have where they stand: aside may be outside the world.
        var share = side * reach.CornerCm / line.LengthCm;
        var (asideX, asideZ) = (-line.WayZCm * share, line.WayXCm * share);
        var groundCm = Sightline.HeightAt(ground, line.XCm, line.ZCm);
        var endGroundCm = Sightline.HeightAt(ground, line.EndXCm, line.EndZCm);
        foreach (var thing in things)
        {
            var topCm = Sightline.TopCm(ground, thing.On, thing.HeightCm);
            if (!Sightline.PassesBothWays(
                    line.XCm + asideX, line.ZCm + asideZ, line.EndXCm + asideX, line.EndZCm + asideZ, groundCm, endGroundCm, thing.On, topCm)
                || !Sightline.StepPasses(line.XCm, line.ZCm, asideX, asideZ, groundCm, thing.On, topCm)
                || !Sightline.StepPasses(line.EndXCm, line.EndZCm, asideX, asideZ, endGroundCm, thing.On, topCm))
            {
                return false;
            }
        }

        return true;
    }

    // Whether a place is close to a corner of a thing that the line has to clear on one side: it lies on that side of the line,
    // and no further out than the line is moved.
    private static bool IsAtCorner(Line line, int side, Obstacle on, int xCm, int zCm, CoverReach reach)
    {
        var mostCm = reach.CornerCm * line.LengthCm;
        return Is(on.MinXCm, on.MinZCm) || Is(on.MinXCm, on.MaxZCm) || Is(on.MaxXCm, on.MinZCm) || Is(on.MaxXCm, on.MaxZCm);

        bool Is(int cornerXCm, int cornerZCm)
        {
            // How far out it is, times the line's length.
            var far = side * ((line.WayXCm * (cornerZCm - line.ZCm)) - (line.WayZCm * (cornerXCm - line.XCm)));
            return far >= 0 && far <= mostCm && Squared(cornerXCm - xCm, cornerZCm - zCm) <= Squared(reach.NearCm, 0);
        }
    }

    // To its nearest side.
    private static bool IsNear(Obstacle on, int xCm, int zCm, int nearCm) =>
        Squared(Math.Max(0, Math.Max(on.MinXCm - xCm, xCm - on.MaxXCm)), Math.Max(0, Math.Max(on.MinZCm - zCm, zCm - on.MaxZCm))) <= Squared(nearCm, 0);

    private static long Squared(long xCm, long zCm) => (xCm * xCm) + (zCm * zCm);

    private static Covered DegreeOf(Solid thing) => thing.By == Cover.Thin ? Covered.Thin : Covered.Solid;

    private static Stood Least(Stood one, Stood other) => other.By > one.By || (other.By == one.By && other.At < one.At) ? other : one;

    // From the one with the smaller x to the other, and if x is the same from the smaller z.
    private readonly record struct Line(int XCm, int ZCm, int EndXCm, int EndZCm)
    {
        public long WayXCm => (long)EndXCm - XCm;

        public long WayZCm => (long)EndZCm - ZCm;

        public double LengthCm => Math.Sqrt(Squared(WayXCm, WayZCm));
    }
}
