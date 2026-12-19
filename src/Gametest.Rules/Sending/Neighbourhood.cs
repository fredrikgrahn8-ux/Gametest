using Gametest.Rules.Protocol;

namespace Gametest.Rules.Sending;

/// <summary>
/// Where everyone is on one turn, in squares of <see cref="SquareCm"/> on a side, so finding who is near a point looks at
/// the few squares around it rather than at everyone. Built once per range recompute from every player's and other's
/// state; an id given more than once keeps its last state.
/// </summary>
public sealed class Neighbourhood
{
    /// <summary>The side of one square: 1 km, the sending range, so a range search looks at three squares by three.</summary>
    public const int SquareCm = 100_000;

    private readonly Dictionary<(long X, long Z), List<(int Id, State State)>> _squares = [];

    private readonly HashSet<int> _ids = [];

    /// <summary>Puts every (id, state) into its square.</summary>
    public Neighbourhood(IEnumerable<(int Id, State State)> everyone)
    {
        ArgumentNullException.ThrowIfNull(everyone);
        var last = new Dictionary<int, State>();
        foreach (var (id, state) in everyone)
        {
            last[id] = state;
        }

        foreach (var (id, state) in last)
        {
            _ids.Add(id);
            var key = (Square(state.XCm), Square(state.ZCm));
            if (!_squares.TryGetValue(key, out var square))
            {
                square = [];
                _squares[key] = square;
            }

            square.Add((id, state));
        }
    }

    /// <summary>Whether <paramref name="id"/> was given when this was built.</summary>
    public bool Has(int id) => _ids.Contains(id);

    /// <summary>The ids at most <paramref name="radiusCm"/> from <paramref name="at"/>, by <see cref="Cell.DistanceCm"/>.</summary>
    public IReadOnlySet<int> Within(State at, int radiusCm)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(radiusCm);
        var found = new HashSet<int>();
        for (var x = Square((long)at.XCm - radiusCm); x <= Square((long)at.XCm + radiusCm); x++)
        {
            for (var z = Square((long)at.ZCm - radiusCm); z <= Square((long)at.ZCm + radiusCm); z++)
            {
                if (!_squares.TryGetValue((x, z), out var square))
                {
                    continue;
                }

                foreach (var (id, state) in square)
                {
                    if (Cell.DistanceCm(at, state) <= radiusCm)
                    {
                        found.Add(id);
                    }
                }
            }
        }

        return found;
    }

    /// <summary>The square a coordinate falls in, rounding down, so -1 cm is in square -1 and 0 cm in square 0.</summary>
    private static long Square(long cm) => cm >= 0 ? cm / SquareCm : ((cm + 1) / SquareCm) - 1;
}
