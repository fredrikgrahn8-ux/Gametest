namespace Gametest.Logic;

/// <summary>An axis-aligned box on the ground plane, in centimetres. Its edges count as inside.</summary>
/// <param name="MinXCm">The west edge.</param>
/// <param name="MinZCm">The south edge.</param>
/// <param name="MaxXCm">The east edge.</param>
/// <param name="MaxZCm">The north edge.</param>
public readonly record struct Obstacle(int MinXCm, int MinZCm, int MaxXCm, int MaxZCm)
{
    /// <summary>Whether a point lies inside the box, edges included.</summary>
    public bool Contains(int xCm, int zCm) =>
        xCm >= MinXCm && xCm <= MaxXCm && zCm >= MinZCm && zCm <= MaxZCm;

    /// <summary>
    /// The part of the straight line from one point to another that lies inside the box, its edges not counted, as shares
    /// of the line from 0 to 1; null when the line misses the box or only touches it.
    /// </summary>
    /// <param name="fromX">The line's start x, in centimetres.</param>
    /// <param name="fromZ">The line's start z, in centimetres.</param>
    /// <param name="toX">The line's end x, in centimetres.</param>
    /// <param name="toZ">The line's end z, in centimetres.</param>
    /// <param name="grownCm">How far every edge of the box is moved out first, in centimetres.</param>
    public (double Enter, double Leave)? Crossed(double fromX, double fromZ, double toX, double toZ, double grownCm = 0)
    {
        var x = Share(fromX, toX, MinXCm - grownCm, MaxXCm + grownCm);
        var z = Share(fromZ, toZ, MinZCm - grownCm, MaxZCm + grownCm);
        var enter = Math.Max(0, Math.Max(x.Enter, z.Enter));
        var leave = Math.Min(1, Math.Min(x.Leave, z.Leave));

        // Shorter than this is a touch, rounded. A line of no length crosses only from inside.
        return leave - enter > 1e-9 ? (enter, leave) : null;
    }

    // The part of the line between two edges of one axis: all of it or none for a line along them.
    private static (double Enter, double Leave) Share(double from, double to, double min, double max)
    {
        if (Math.Max(from, to) <= min || Math.Min(from, to) >= max)
        {
            return (1, 0);
        }

        var way = to - from;
        if (Math.Abs(way) < 1e-9)
        {
            return (0, 1);
        }

        var (a, b) = ((min - from) / way, (max - from) / way);
        return (Math.Min(a, b), Math.Max(a, b));
    }
}
