using Gametest.Logic;

namespace Gametest.Rules.Solids;

/// <summary>
/// What hides, laid out in squares of <see cref="SquareCm"/>, so that a line asks the few solids in the squares it passes
/// and not all of them. It answers as asking each of them would: a solid lies in every square it touches, and a line looks
/// a centimetre to every side of itself, so what it crosses is always in a square it has looked in.
/// </summary>
internal sealed class SolidGrid
{
    /// <summary>The side of a square, in centimetres.</summary>
    public const int SquareCm = 500;

    private const int SlackCm = 1;

    private readonly Obstacle round;
    private readonly int columns;
    private readonly int rows;
    private readonly Solid[][] squares;
    private readonly int[][] numbers;

    /// <summary>Lays them out.</summary>
    /// <param name="solids">What hides; at least one.</param>
    /// <param name="first">The number of the first of them; the next has the next.</param>
    public SolidGrid(IReadOnlyList<Solid> solids, int first)
    {
        round = new(solids.Min(s => s.On.MinXCm), solids.Min(s => s.On.MinZCm), solids.Max(s => s.On.MaxXCm), solids.Max(s => s.On.MaxZCm));
        columns = Square(round.MaxXCm, round.MinXCm) + 1;
        rows = Square(round.MaxZCm, round.MinZCm) + 1;
        squares = [.. Enumerable.Range(0, columns * rows).Select(i => solids.Where(s => Touches(s.On, i % columns, i / columns)).ToArray())];
        numbers = [.. Enumerable.Range(0, columns * rows).Select(i => Enumerable.Range(0, solids.Count).Where(n => Touches(solids[n].On, i % columns, i / columns)).Select(n => first + n).ToArray())];
    }

    /// <summary>Whether one of them stands in the straight line between two places, higher than the line (<see cref="Sightline.Passes"/>).</summary>
    /// <param name="ground">The ground, or null for level ground.</param>
    /// <param name="fromXCm">The first place's x, in centimetres.</param>
    /// <param name="fromZCm">The first place's z, in centimetres.</param>
    /// <param name="toXCm">The other's x, in centimetres.</param>
    /// <param name="toZCm">The other's z, in centimetres.</param>
    public bool Between(Ground? ground, int fromXCm, int fromZCm, int toXCm, int toZCm)
    {
        // A line that misses the box round them all misses each of them.
        if (round.Crossed(fromXCm, fromZCm, toXCm, toZCm) is null)
        {
            return false;
        }

        var last = Square(Math.Max(fromXCm, toXCm) + SlackCm, round.MinXCm, columns);
        for (var column = Square(Math.Min(fromXCm, toXCm) - SlackCm, round.MinXCm, columns); column <= last; column++)
        {
            var (south, north) = Within(column, fromXCm, fromZCm, toXCm, toZCm, SlackCm);
            var top = Square(north + SlackCm, round.MinZCm, rows);
            for (var row = Square(south - SlackCm, round.MinZCm, rows); row <= top; row++)
            {
                foreach (var solid in squares[(row * columns) + column])
                {
                    if (!Sightline.Passes(ground, fromXCm, fromZCm, toXCm, toZCm, solid.On, solid.HeightCm))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    /// <summary>Finds what comes so near the line between two places: all of that, and perhaps more from the same squares.</summary>
    /// <param name="fromXCm">The first place's x, in centimetres.</param>
    /// <param name="fromZCm">The first place's z, in centimetres.</param>
    /// <param name="toXCm">The other's x, in centimetres.</param>
    /// <param name="toZCm">The other's z, in centimetres.</param>
    /// <param name="nearCm">How near.</param>
    /// <param name="found">The numbers of what is found, from the lowest, each of them once. It has room for all there are.</param>
    /// <param name="count">How many are in it already.</param>
    /// <returns>How many are in it now.</returns>
    public int Near(int fromXCm, int fromZCm, int toXCm, int toZCm, int nearCm, Span<int> found, int count)
    {
        var slack = SlackCm + nearCm;
        Obstacle grown = new(round.MinXCm - slack, round.MinZCm - slack, round.MaxXCm + slack, round.MaxZCm + slack);
        if (grown.Crossed(fromXCm, fromZCm, toXCm, toZCm) is null)
        {
            return count;
        }

        var last = Square(Math.Max(fromXCm, toXCm) + slack, round.MinXCm, columns);
        for (var column = Square(Math.Min(fromXCm, toXCm) - slack, round.MinXCm, columns); column <= last; column++)
        {
            var (south, north) = Within(column, fromXCm, fromZCm, toXCm, toZCm, slack);
            var top = Square(north + slack, round.MinZCm, rows);
            for (var row = Square(south - slack, round.MinZCm, rows); row <= top; row++)
            {
                foreach (var number in numbers[(row * columns) + column])
                {
                    count = With(number, found, count);
                }
            }
        }

        return count;
    }

    // Puts a number in its place among them, if it is not there.
    private static int With(int number, Span<int> found, int count)
    {
        var at = count;
        while (at > 0 && found[at - 1] > number)
        {
            at--;
        }

        if (at > 0 && found[at - 1] == number)
        {
            return count;
        }

        found[at..count].CopyTo(found[(at + 1)..]);
        found[at] = number;
        return count + 1;
    }

    // How far south and north the line comes within one column, and so far to both sides of it.
    private (double South, double North) Within(int column, int fromXCm, int fromZCm, int toXCm, int toZCm, int slack)
    {
        var wide = (double)toXCm - fromXCm;
        if (Math.Abs(wide) < SlackCm)
        {
            return (Math.Min(fromZCm, toZCm), Math.Max(fromZCm, toZCm));
        }

        var west = round.MinXCm + ((double)column * SquareCm) - slack;
        var one = ZAt(west);
        var other = ZAt(west + SquareCm + (2 * slack));
        return (Math.Min(one, other), Math.Max(one, other));

        double ZAt(double x) => fromZCm + (((double)toZCm - fromZCm) * Math.Clamp((x - fromXCm) / wide, 0, 1));
    }

    private bool Touches(Obstacle on, int column, int row) =>
        column >= Square(on.MinXCm, round.MinXCm) && column <= Square(on.MaxXCm, round.MinXCm)
        && row >= Square(on.MinZCm, round.MinZCm) && row <= Square(on.MaxZCm, round.MinZCm);

    private static int Square(int cm, int fromCm) => (cm - fromCm) / SquareCm;

    // The same for a place that may lie outside: then the nearest square there is.
    private static int Square(double cm, int fromCm, int count) => (int)Math.Clamp(Math.Floor((cm - fromCm) / SquareCm), 0, count - 1);
}
