using System.Collections.Concurrent;
using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Solids;

/// <summary>
/// The shortest way on foot between two places past what is solid in a world with the silo and the outpost, for one who walks
/// without keys: straight lines from corner to corner, a body's width off every wall. The ground itself is not looked at.
/// </summary>
public static class FootWay
{
    private const int BodyCm = (int)SolidGuard.BodyRadiusCm;
    private const int OffCm = BodyCm + 5;

    private static readonly SolidWorld World = SolidWorld.Of(true, true);
    private static readonly List<State> Corners = [.. World.Obstacles
        .SelectMany(o => new[] { (o.MinXCm - OffCm, o.MinZCm - OffCm), (o.MinXCm - OffCm, o.MaxZCm + OffCm), (o.MaxXCm + OffCm, o.MinZCm - OffCm), (o.MaxXCm + OffCm, o.MaxZCm + OffCm) })
        .Select(c => new State(c.Item1, c.Item2, 0))
        .Where(c => IsClear(c, c with { XCm = c.XCm + 1 }))];

    // The corners one walks straight to from each, found once: nothing solid moves.
    private static readonly ConcurrentDictionary<State, State[]> Next = [];

    /// <summary>Whether a body walks straight from one place to the other.</summary>
    /// <param name="from">The one place.</param>
    /// <param name="to">The other.</param>
    public static bool IsClear(State from, State to) =>
        !World.Obstacles.Any(o => o.Crossed(from.XCm, from.ZCm, to.XCm, to.ZCm, BodyCm - 1) is not null);

    /// <summary>The places to walk to in turn, the last being the goal; null when no way leads there.</summary>
    /// <param name="from">Where one stands.</param>
    /// <param name="to">The goal.</param>
    public static IReadOnlyList<State>? Between(State from, State to)
    {
        if (IsClear(from, to))
        {
            return [to];
        }

        // Dijkstra over the corners; the goal is the last of them.
        List<State> points = [.. Corners.Append(to).Distinct()];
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

            var straight = Next.GetOrAdd(here, h => [.. Corners.Where(c => IsClear(h, c))]);
            foreach (var next in straight.Concat(IsClear(here, to) ? [to] : []).Where(p => far[here] + Far(here, p) < far[p]))
            {
                far[next] = far[here] + Far(here, next);
                before[next] = here;
            }
        }

        if (double.IsPositiveInfinity(far[to]))
        {
            return null;
        }

        List<State> way = [to];
        while (before.TryGetValue(way[0], out var step))
        {
            way.Insert(0, step);
        }

        return way;
    }

    private static double Far(State a, State b) => Math.Sqrt(Math.Pow(a.XCm - b.XCm, 2) + Math.Pow(a.ZCm - b.ZCm, 2));
}
