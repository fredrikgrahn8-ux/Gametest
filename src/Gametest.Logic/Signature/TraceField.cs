namespace Gametest.Logic;

/// <summary>
/// Footsteps on a coarse grid that wear away. The figures are the AI's first, to be tuned by play: a square of
/// <see cref="SquareCm"/>, a ceiling of <see cref="CeilingPerSquare"/> traces in it, a life of
/// <see cref="LifeWear"/> wear, which runs one a turn and five in rain.
/// </summary>
public sealed class TraceField
{
    /// <summary>The side of a grid square in centimetres (10 m).</summary>
    public const int SquareCm = 1000;

    /// <summary>The most traces kept in one square; a fifth drops the oldest.</summary>
    public const int CeilingPerSquare = 4;

    /// <summary>The wear a trace lives (15 minutes of clear turns at 10 a second).</summary>
    public const int LifeWear = 9000;

    /// <summary>How far a member reads traces, in centimetres (30 m).</summary>
    public const int ReadRangeCm = 3000;

    /// <summary>The most traces sent to one member at once.</summary>
    public const int MaxSent = 48;

    /// <summary>A member who runs lays a trace every this many turns (twice a second).</summary>
    public const int LayEveryTurns = 5;

    private readonly Dictionary<(int X, int Z), List<Trace>> squares = [];
    private int count;

    /// <summary>Gets the wear clock; it starts at 0 and goes up each turn.</summary>
    public long Wear { get; private set; }

    /// <summary>Gets the number of traces stored, fresh or not yet dropped.</summary>
    public int Count => count;

    /// <summary>The wear one turn adds in a weather.</summary>
    /// <param name="weather">The weather.</param>
    /// <returns>1 in clear and fog, 5 in rain.</returns>
    public static int WearPerTurn(Weather weather) => weather == Weather.Rain ? 5 : 1;

    /// <summary>Runs the wear clock one turn.</summary>
    /// <param name="weather">The weather of the turn.</param>
    public void Advance(Weather weather) => Wear += WearPerTurn(weather);

    /// <summary>Lays a trace at the current wear; a fifth in a square drops that square's oldest.</summary>
    /// <param name="xCm">The x place in centimetres.</param>
    /// <param name="zCm">The z place in centimetres.</param>
    /// <param name="headingCentiDegrees">The heading in hundredths of a degree.</param>
    /// <param name="heat">The heat strength.</param>
    /// <param name="pressure">The pressure strength.</param>
    public void Lay(int xCm, int zCm, short headingCentiDegrees, byte heat, byte pressure)
    {
        var key = SquareOf(xCm, zCm);
        if (!squares.TryGetValue(key, out var list))
        {
            list = [];
            squares[key] = list;
        }

        DropStale(list);
        if (list.Count >= CeilingPerSquare)
        {
            list.RemoveAt(0);
            count--;
        }

        list.Add(new Trace(xCm, zCm, headingCentiDegrees, heat, pressure, Wear));
        count++;
    }

    /// <summary>
    /// The fresh traces within a range on the ground plane (inclusive), freshest first, then nearest, then by x and
    /// z, at most a number. Squares it touches are cleared of faded traces.
    /// </summary>
    /// <param name="xCm">The x place of the reader.</param>
    /// <param name="zCm">The z place of the reader.</param>
    /// <param name="rangeCm">The range in centimetres.</param>
    /// <param name="max">The most to return.</param>
    /// <returns>Each trace with its fresh percent, 100 times what is left of its life, floored but at least 1.</returns>
    public IReadOnlyList<(Trace Trace, int FreshPercent)> Near(int xCm, int zCm, int rangeCm, int max)
    {
        var found = new List<(Trace Trace, int FreshPercent, long DistanceSquared)>();
        var rangeSquared = (long)rangeCm * rangeCm;
        var (minX, minZ) = SquareOf(xCm - rangeCm, zCm - rangeCm);
        var (maxX, maxZ) = SquareOf(xCm + rangeCm, zCm + rangeCm);
        for (var sx = minX; sx <= maxX; sx++)
        {
            for (var sz = minZ; sz <= maxZ; sz++)
            {
                if (!squares.TryGetValue((sx, sz), out var list))
                {
                    continue;
                }

                DropStale(list);
                if (list.Count == 0)
                {
                    squares.Remove((sx, sz));
                }

                foreach (var trace in list)
                {
                    long dx = trace.XCm - xCm;
                    long dz = trace.ZCm - zCm;
                    var distanceSquared = (dx * dx) + (dz * dz);
                    if (distanceSquared <= rangeSquared)
                    {
                        found.Add((trace, FreshPercentOf(trace), distanceSquared));
                    }
                }
            }
        }

        return found
            .OrderByDescending(f => f.Trace.LaidAtWear)
            .ThenBy(f => f.DistanceSquared)
            .ThenBy(f => f.Trace.XCm)
            .ThenBy(f => f.Trace.ZCm)
            .Take(max)
            .Select(f => (f.Trace, f.FreshPercent))
            .ToList();
    }

    private static (int X, int Z) SquareOf(int xCm, int zCm) =>
        (FloorDiv(xCm), FloorDiv(zCm));

    private static int FloorDiv(int value) => (value / SquareCm) - (value % SquareCm < 0 ? 1 : 0);

    private int FreshPercentOf(Trace trace) =>
        Math.Max(1, (int)(100 * (LifeWear - (Wear - trace.LaidAtWear)) / LifeWear));

    private bool IsFresh(Trace trace) => Wear - trace.LaidAtWear < LifeWear;

    private void DropStale(List<Trace> list) => count -= list.RemoveAll(t => !IsFresh(t));
}
