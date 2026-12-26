using System.Globalization;
using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>
/// What is seen and what stops a body and hides one are the same thing, both ways: the forms' whole surfaces are looked at, not their corners alone, and how high they go counts, since one sees and shoots over what is low.
/// </summary>
public class OutpostSolidsTests
{
    // As far as one may be from the other, in centimetres; and as far apart as the surfaces are looked at.
    private const int Apart = 25;
    private const float StepMetres = 0.05f;

    // From a high step up to a tall person's height: under that one steps over it, and over that one walks under it.
    private const double LowMetres = 0.3;
    private const double HeadMetres = 1.95;

    private static readonly Func<double, double, double> Slope = OutpostSlope.Height;
    private static readonly List<Seen> All = Sampled();

    // What stands out from a wall farther than that and yet stops nobody: which piece, where, how far out, and why.
    private static readonly (string Key, OutpostArea On, int Cm, string Why)[] Exceptions =
    [
        ("bunk-south", new(1_000, -2_350, 1_140, -2_290), 50, "the step before the door: one goes up it"),
    ];

    [Fact]
    public void WhatIsSeenIsSolidAndAsHigh()
    {
        var solids = OutpostPlan.Solids;
        var stray = All.Where(s => s.Over is > LowMetres and < HeadMetres && Out(s) > Allowed(s)).ToArray();
        Assert.True(stray.Length == 0, string.Join('\n', Gathered(stray).Select(g =>
            string.Create(CultureInfo.InvariantCulture, $"{g.Key}: {g.West:0}..{g.East:0}, {g.South:0}..{g.North:0} cm, {g.Low:0}..{g.High:0} cm over the ground, {g.Out:0} cm out"))));

        double Out(Seen s) => solids.Where(o => o.HighCm + Apart >= 100 * s.Over).Min(o => o.On.From(100 * s.At.X, 100 * s.At.Z));
        static int Allowed(Seen s) => Exceptions.Where(e => e.Key == s.Key && e.On.From(100 * s.At.X, 100 * s.At.Z) <= 0).Select(e => e.Cm).DefaultIfEmpty(Apart).Max();
    }

    [Fact]
    public void NothingIsSolidWhereNothingIsSeen()
    {
        var near = All.Where(s => s.Over is > 0.05 and < HeadMetres).ToLookup(s => Cell(100 * s.At.X, 100 * s.At.Z));
        List<string> wrong = [];
        foreach (var solid in OutpostPlan.Solids)
        {
            var on = solid.On;
            var empty = Along(on.WestCm, on.EastCm).SelectMany(x => new[] { (X: x, Z: on.SouthCm), (X: x, Z: on.NorthCm) }).Concat(Along(on.SouthCm, on.NorthCm).SelectMany(z => new[] { (X: on.WestCm, Z: z), (X: on.EastCm, Z: z) }))
                .Where(p => !OutpostPlan.Solids.Any(o => o != solid && Within(o.On, p.X, p.Z)) && !Around(p.X, p.Z).Any(s => Math.Pow((100 * s.At.X) - p.X, 2) + Math.Pow((100 * s.At.Z) - p.Z, 2) <= Apart * Apart)).ToArray();
            var top = Along(on.WestCm, on.EastCm).SelectMany(x => Along(on.SouthCm, on.NorthCm).SelectMany(z => Around(x, z))).Where(s => on.From(100 * s.At.X, 100 * s.At.Z) <= 10).Select(s => 100 * s.Over).DefaultIfEmpty(0).Max();
            if (empty.Length > 0)
            {
                wrong.Add($"{solid.Of} {on}: nothing is seen at {empty.Length} places on its edge, such as {empty[0].X}, {empty[0].Z}");
            }

            if (top < Math.Min(solid.HighCm, (int)(100 * HeadMetres)) - Apart)
            {
                wrong.Add($"{solid.Of} {on}: {solid.HighCm} cm high, and what is seen there {top:0}");
            }
        }

        Assert.True(wrong.Count == 0, string.Join('\n', wrong));

        IEnumerable<Seen> Around(int x, int z)
        {
            var (i, k) = Cell(x, z);
            return Enumerable.Range(0, 9).SelectMany(n => near[(i - 1 + (n % 3), k - 1 + (n / 3))]);
        }

        // What lies within another is no edge of the two.
        static bool Within(OutpostArea on, int x, int z) => x > on.WestCm && x < on.EastCm && z > on.SouthCm && z < on.NorthCm;
        static (int X, int Z) Cell(double x, double z) => ((int)Math.Floor(x / Apart), (int)Math.Floor(z / Apart));
        static IEnumerable<int> Along(int from, int to) => Enumerable.Range(0, ((to - from) / 10) + 1).Select(i => from + (10 * i)).Append(to);
    }

    /// <summary>Points on all surfaces that a body can come near, one at most for each few centimetres.</summary>
    private static List<Seen> Sampled()
    {
        var taken = new HashSet<(int X, int Y, int Z)>();
        List<Seen> all = [];
        foreach (var piece in OutpostForm.Build(Slope, 0).Pieces)
        {
            var mesh = piece.Mesh.Mesh;
            for (var i = 0; i < mesh.Indices.Length; i += 3)
            {
                Sample(At(i), At(i + 1), At(i + 2), piece.Key);
            }

            Vector3 At(int k) => new(mesh.Positions.AsSpan(3 * mesh.Indices[k], 3));
        }

        return all;

        void Sample(Vector3 a, Vector3 b, Vector3 c, string key)
        {
            var longest = Math.Max(Vector3.Distance(a, b), Math.Max(Vector3.Distance(b, c), Vector3.Distance(a, c)));
            var steps = Math.Clamp((int)Math.Ceiling(longest / StepMetres), 1, 600);
            for (var n = 0; n < (steps + 1) * (steps + 1); n++)
            {
                var (i, k) = (n / (steps + 1), n % (steps + 1));
                var at = a + ((b - a) * i / steps) + ((c - a) * k / steps);
                if (i + k <= steps && taken.Add(((int)MathF.Floor(at.X / StepMetres), (int)MathF.Floor(at.Y / StepMetres), (int)MathF.Floor(at.Z / StepMetres))))
                {
                    var over = at.Y - Slope(at.X, at.Z);
                    if (over is > 0.05 and < 3)
                    {
                        all.Add(new Seen(at, over, key));
                    }
                }
            }
        }
    }

    /// <summary>What lies near each other, of one piece, as one.</summary>
    private static IEnumerable<(string Key, double West, double East, double South, double North, double Low, double High, double Out)> Gathered(Seen[] stray)
    {
        const double cell = 0.3;
        var cells = stray.GroupBy(s => (s.Key, X: (int)Math.Floor(s.At.X / cell), Z: (int)Math.Floor(s.At.Z / cell))).ToDictionary(g => g.Key, g => g.ToArray());
        while (cells.Count > 0)
        {
            var next = new Queue<(string Key, int X, int Z)>([cells.Keys.First()]);
            List<Seen> one = [];
            while (next.TryDequeue(out var here))
            {
                if (cells.Remove(here, out var found))
                {
                    one.AddRange(found);
                    foreach (var n in Enumerable.Range(0, 9))
                    {
                        next.Enqueue((here.Key, here.X - 1 + (n % 3), here.Z - 1 + (n / 3)));
                    }
                }
            }

            yield return (one[0].Key, 100 * one.Min(s => s.At.X), 100 * one.Max(s => s.At.X), 100 * one.Min(s => s.At.Z), 100 * one.Max(s => s.At.Z), 100 * one.Min(s => s.Over), 100 * one.Max(s => s.Over), one.Max(s => OutpostPlan.Solids.Min(o => o.On.From(100 * s.At.X, 100 * s.At.Z))));
        }
    }

    private readonly record struct Seen(Vector3 At, double Over, string Key);
}
