using Gametest.Logic;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;

namespace Gametest.Rules.Tests.Solids;

// The shortest way on foot between two points past what is solid, for a test that walks an evening: straight lines from
// corner to corner, a body's width off every wall.
internal static class FootWay
{
    private const int BodyCm = (int)SolidGuard.BodyRadiusCm;
    private const int OffCm = BodyCm + 5;

    private static readonly SolidWorld World = SolidWorld.Of(true, true);
    private static readonly List<State> Corners = [.. World.Obstacles
        .SelectMany(o => new[] { (o.MinXCm - OffCm, o.MinZCm - OffCm), (o.MinXCm - OffCm, o.MaxZCm + OffCm), (o.MaxXCm + OffCm, o.MinZCm - OffCm), (o.MaxXCm + OffCm, o.MaxZCm + OffCm) })
        .Select(c => new State(c.Item1, c.Item2, 0))
        .Where(c => IsClear(c, c with { XCm = c.XCm + 1 }))];

    // Whether a body walks straight from one to the other.
    public static bool IsClear(State from, State to) =>
        !World.Obstacles.Any(o => o.Crossed(from.XCm, from.ZCm, to.XCm, to.ZCm, BodyCm - 1) is not null);

    // The points to walk to in turn, the last being the goal.
    public static List<State> Between(State from, State to)
    {
        if (IsClear(from, to))
        {
            return [to];
        }

        // Dijkstra over the corners; the goal is the last of them.
        List<State> points = [.. Corners, to];
        var far = points.ToDictionary(p => p, p => IsClear(from, p) ? Far(from, p) : double.PositiveInfinity);
        var before = new Dictionary<State, State>();
        var left = points.ToHashSet();
        while (left.Count > 0)
        {
            var here = left.MinBy(p => far[p]);
            left.Remove(here);
            if (here == to || double.IsPositiveInfinity(far[here]))
            {
                break;
            }

            foreach (var next in left.Where(p => far[here] + Far(here, p) < far[p] && IsClear(here, p)).ToList())
            {
                far[next] = far[here] + Far(here, next);
                before[next] = here;
            }
        }

        Assert.False(double.IsPositiveInfinity(far[to]), $"no way from {from} to {to}");
        List<State> way = [to];
        while (before.TryGetValue(way[0], out var step))
        {
            way.Insert(0, step);
        }

        return way;
    }

    private static double Far(State a, State b) => Math.Sqrt(Math.Pow(a.XCm - b.XCm, 2) + Math.Pow(a.ZCm - b.ZCm, 2));
}
