using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>The scanned cliff and the ground that is laid after it: what is placed reaches down into the ground, and no ground is seen before the rock.</summary>
public class HighlandCliffTests
{
    private static readonly HighlandMesh Mesh = new(new HighlandGround(HighlandGround.TrialSeed));

    /// <summary>Each corner of the cliff's triangles as it stands in the place: how far along it, how far out, how high; and how high the ground is there.</summary>
    private static (double Along, double Out, double High, double Ground)[] Corners(string name)
    {
        var form = ScannedRock.Cliff[name];
        return
        [
            .. Enumerable.Range(0, form.Positions.Length / 3).Select(i =>
            {
                var (along, up, @out) = ((double)form.Positions[3 * i], form.Positions[(3 * i) + 1], (double)form.Positions[(3 * i) + 2]);
                var (x, z) = HighlandGround.OnEdge(along, @out);
                return (along, @out, up + HighlandGround.EdgeBase, (double)Mesh.Drawn(x, z).Height);
            }),
        ];
    }

    /// <summary>The pieces that hang together, by the number of each corner: corners at the same place are one.</summary>
    private static int[] Pieces(Mesh form)
    {
        var parent = Enumerable.Range(0, form.Positions.Length / 3).ToArray();
        int Root(int i)
        {
            while (parent[i] != i)
            {
                i = parent[i] = parent[parent[i]];
            }

            return i;
        }

        var first = new Dictionary<(int, int, int), int>();
        for (var i = 0; i < parent.Length; i++)
        {
            var key = ((int)Math.Round(form.Positions[3 * i] * 1000), (int)Math.Round(form.Positions[(3 * i) + 1] * 1000), (int)Math.Round(form.Positions[(3 * i) + 2] * 1000));
            if (!first.TryAdd(key, i))
            {
                parent[Root(i)] = Root(first[key]);
            }
        }

        for (var t = 0; t < form.Indices.Length; t += 3)
        {
            parent[Root(form.Indices[t + 1])] = Root(form.Indices[t]);
            parent[Root(form.Indices[t + 2])] = Root(form.Indices[t]);
        }

        return [.. parent.Select((_, i) => Root(i))];
    }

    /// <summary>How far under the ground the foot of what stands there is, for each metre along it: along its whole front.</summary>
    private static IEnumerable<double> Footing(IEnumerable<(double Along, double Out, double High, double Ground)> corners) =>
        corners.GroupBy(c => (int)Math.Floor(c.Along / 1.5)).Where(g => g.Count() > 8).Select(g => g.Max(c => c.Ground - c.High));

    [Theory]
    [InlineData("cliff0")]
    [InlineData("cliff1")]
    [InlineData("cliff2")]
    public void EveryPieceOfItStandsInTheGroundAlongItsWholeFooting(string name)
    {
        var (corners, pieces) = (Corners(name), Pieces(ScannedRock.Cliff[name]));
        foreach (var piece in pieces.Select((root, i) => (root, i)).GroupBy(p => p.root).Select(g => g.Select(p => corners[p.i]).ToArray()))
        {
            Assert.True(piece.Max(c => c.Ground - c.High) > 0.1);
            Assert.All(Footing(piece), deep => Assert.InRange(deep, 0.05, 30));
        }
    }

    [Fact]
    public void NoGroundStandsBeforeTheRock()
    {
        // Along the middle of it, where it is a wall: at each height that the ground's step has, the rock is farther out.
        var corners = Corners("cliff1");
        for (var along = HighlandGround.EdgeFirst + 8; along < HighlandGround.EdgeLast - 6; along += 1)
        {
            var near = corners.Where(c => Math.Abs(c.Along - along) < 1.3).ToArray();
            for (var @out = -14.0; @out < 14; @out += 0.25)
            {
                var (x, z) = HighlandGround.OnEdge(along, @out);
                double high = Mesh.Drawn(x, z).Height;
                if (high > HighlandGround.FootHigh + 1.2 && HighlandGround.Edge(x, z).Behind > 0)
                {
                    Assert.True(near.Where(c => c.High > high - 0.8).Max(c => c.Out) > @out - 0.4, $"ground {high:F1} m high stands bare at {along:F0}, {@out:F1}");
                }
            }
        }
    }

    [Fact]
    public void BehindItsLipTheGroundIsAsHighAsTheRock()
    {
        for (var along = HighlandGround.EdgeFirst + 10; along < HighlandGround.EdgeLast - 8; along += 2)
        {
            var top = Corners("cliff0").Where(c => Math.Abs(c.Along - along) < 1.2).ToArray();
            var (x, z) = HighlandGround.OnEdge(along, top.Where(c => c.High > c.Ground).Min(c => c.Out) - 0.5);
            Assert.InRange(top.Max(c => c.High) - Mesh.Drawn(x, z).Height, -1.5, 3.2);
        }
    }

    [Fact]
    public void TheBlockOnThePlainStandsInTheGround()
    {
        var form = ScannedRock.Cliff["block"];
        var (turned, at) = HighlandWay.BlockStands;
        at.Y += Mesh.Drawn(at.X, at.Z).Height;
        var over = form.Positions.Chunk(3).Select(p => Vector3.Transform(new Vector3(p[0], p[1], p[2]), turned) + at).Select(p => (p, High: p.Y - Mesh.Drawn(p.X, p.Z).Height)).ToArray();
        // All round it, seen from its middle, its lowest is under the ground.
        Assert.All(over.GroupBy(o => (int)Math.Floor(4 * Math.Atan2(o.p.X - at.X, o.p.Z - at.Z) / Math.PI)), g => Assert.InRange(g.Min(o => o.High), -9, -0.2f));
        Assert.InRange(over.Max(o => o.High), 3, 9);
    }

    [Theory]
    [InlineData("cliff0", 30_000, 45_000)]
    [InlineData("cliff1", 15_000, 22_000)]
    [InlineData("cliff2", 6_000, 11_000)]
    public void EachLevelIsLighterThanTheLastAndItsNormalsLookOut(string name, int least, int most)
    {
        var form = ScannedRock.Cliff[name];
        Assert.InRange(form.Indices.Length / 3, least, most);
        var agrees = 0;
        for (var t = 0; t < form.Indices.Length; t += 3)
        {
            Vec At(float[] of, int i) => new(of[3 * form.Indices[t + i]], of[(3 * form.Indices[t + i]) + 1], of[(3 * form.Indices[t + i]) + 2]);
            var side = (At(form.Positions, 1) - At(form.Positions, 0)).Cross(At(form.Positions, 2) - At(form.Positions, 0));
            agrees += side.Dot(At(form.Normals, 0) + At(form.Normals, 1) + At(form.Normals, 2)) > 0 ? 1 : 0;
        }

        Assert.True(agrees > 0.97 * form.Indices.Length / 3);
        Assert.All(form.Normals.Chunk(3), n => Assert.InRange(Math.Sqrt((n[0] * n[0]) + (n[1] * n[1]) + (n[2] * n[2])), 0.99, 1.01));
    }

    /// <summary>The scan is a shell that is open where it met the beach and the lawn: all of that rim is under the ground here, so that nobody sees into it or through it.</summary>
    [Theory]
    [InlineData("cliff0")]
    [InlineData("cliff1")]
    [InlineData("cliff2")]
    [InlineData("block")]
    public void AllOfItsRimIsUnderTheGround(string name)
    {
        var form = ScannedRock.Cliff[name];
        (int, int, int) Place(int i) => ((int)Math.Round(form.Positions[3 * i] * 1000), (int)Math.Round(form.Positions[(3 * i) + 1] * 1000), (int)Math.Round(form.Positions[(3 * i) + 2] * 1000));
        var sides = new Dictionary<((int, int, int), (int, int, int)), int>();
        for (var t = 0; t < form.Indices.Length; t += 3)
        {
            for (var i = 0; i < 3; i++)
            {
                sides[(Place(form.Indices[t + i]), Place(form.Indices[t + ((i + 1) % 3)]))] = form.Indices[t + i];
            }
        }

        var (turned, at) = HighlandWay.BlockStands;
        double Over(int i)
        {
            var p = new Vector3(form.Positions[3 * i], form.Positions[(3 * i) + 1], form.Positions[(3 * i) + 2]);
            if (name == "block")
            {
                var stands = Vector3.Transform(p, turned) + at;
                return stands.Y + Mesh.Drawn(at.X, at.Z).Height - Mesh.Drawn(stands.X, stands.Z).Height;
            }

            var (x, z) = HighlandGround.OnEdge(p.X, p.Z);
            return p.Y + HighlandGround.EdgeBase - Mesh.Drawn(x, z).Height;
        }

        var rim = sides.Where(s => s.Key.Item1 != s.Key.Item2 && !sides.ContainsKey((s.Key.Item2, s.Key.Item1))).Select(s => Over(s.Value)).ToArray();
        Assert.InRange(rim.Length, 100, 6000);
        Assert.All(rim, over => Assert.InRange(over, -20, -0.05));
    }
}
