using System.Numerics;

namespace Gametest.Generators.Tests;

public class HighlandRocksTests
{
    private static readonly HighlandGround Ground = new(HighlandGround.TrialSeed);
    private static readonly HighlandMesh Mesh = new(Ground);
    private static readonly HighlandRocks Rocks = Lay();

    private static HighlandRocks Lay()
    {
        var chance = new HighlandField(HighlandGround.TrialSeed);
        return new HighlandRocks(Mesh, new HighlandCover(Mesh, chance, new HighlandMarks(chance, HighlandYard.Bench)), HighlandGround.TrialSeed);
    }

    [Fact]
    public void ThereIsRoomToWalkAndToDrive() => Assert.All(Rocks.All, r =>
    {
        Assert.True(HighlandPath.From(r.X, r.Z) > r.Reach + 0.5);
        Assert.True(Math.Abs(HighlandTracks.From(r.X, r.Z).Away - HighlandTracks.HalfGauge) > r.Reach + 0.2);
        Assert.True(Math.Sqrt((r.X * r.X) + (r.Z * r.Z)) > 4.5 + r.Reach);
    });

    [Fact]
    public void AFewAreLargeEnoughToStandBehindAndMostAreSmall()
    {
        var granite = Rocks.All.Where(r => !r.IsRed).ToArray();
        Assert.InRange(granite.Count(r => r.High > 0.75), 4, 40);
        Assert.True(granite.Count(r => r.High < 0.35) > 0.7 * granite.Length);
        // What has come down from the cliff is of all sizes too, and most of it small.
        var red = Rocks.All.Where(r => r.IsRed).Select(r => r.Reach).ToArray();
        Assert.InRange(red.Length, 100, 900);
        Assert.True(red.Max() > 1.1);
        Assert.True(red.Count(r => r < 0.35) > 0.5 * red.Length);
    }

    private static IEnumerable<(HighlandRockGroup Group, int At)> Stones => Rocks.Groups.SelectMany(g => Enumerable.Range(0, g.Numbers.Length / HighlandRockGroup.NumbersEach).Select(i => (g, i * HighlandRockGroup.NumbersEach)));

    /// <summary>A stone's own points where they are in the place, by its three rows of four.</summary>
    private static IEnumerable<Vector3> Points(HighlandRockGroup group, int at)
    {
        // The middles of its sides' edges too: between two corners there is rock.
        var (n, form) = (group.Numbers, ScannedRock.Stones[$"{(char)('a' + group.Shape)}{group.Level}"]);
        float[] Corner(int i) => [form.Positions[3 * i], form.Positions[(3 * i) + 1], form.Positions[(3 * i) + 2]];
        var edges = Enumerable.Range(0, form.Indices.Length).Select(i => (A: Corner(form.Indices[i]), B: Corner(form.Indices[i % 3 == 2 ? i - 2 : i + 1])));
        return form.Positions.Chunk(3).Concat(edges.Select(e => new[] { (e.A[0] + e.B[0]) / 2, (e.A[1] + e.B[1]) / 2, (e.A[2] + e.B[2]) / 2 })).Select(p => new Vector3(
            (n[at] * p[0]) + (n[at + 1] * p[1]) + (n[at + 2] * p[2]) + n[at + 3],
            (n[at + 4] * p[0]) + (n[at + 5] * p[1]) + (n[at + 6] * p[2]) + n[at + 7],
            (n[at + 8] * p[0]) + (n[at + 9] * p[1]) + (n[at + 10] * p[2]) + n[at + 11]));
    }

    [Fact]
    public void ItIsLightEnoughToDraw()
    {
        Assert.InRange(Stones.Sum(s => ScannedRock.Stones[$"{(char)('a' + s.Group.Shape)}{s.Group.Level}"].Indices.Length / 3), 40_000, 350_000);
        Assert.InRange(Rocks.Groups.Count, 60, 460);
        Assert.All(Rocks.Groups, g => Assert.All(g.Numbers, v => Assert.True(float.IsFinite(v))));
    }

    [Fact]
    public void EveryStoneStandsInTheGroundAllRound() => Assert.All(Stones.Where(s => !IsPiled(s.Group, s.At)), s =>
    {
        // Seen from its middle, in each of eight ways: its lowest there is under the ground, or a hand's breadth over it at most where it is a boulder that leans.
        var middle = new Vector2(s.Group.Numbers[s.At + 3], s.Group.Numbers[s.At + 11]);
        var size = s.Group.Numbers[s.At + 15];
        var gaps = Points(s.Group, s.At).Select(p => (p, High: p.Y - Mesh.Drawn(p.X, p.Z).Height))
            .GroupBy(o => (int)Math.Floor(4 * Math.Atan2(o.p.X - middle.X, o.p.Z - middle.Y) / Math.PI)).Select(g => (double)g.Min(o => o.High)).ToArray();
        Assert.True(gaps.Min() < -0.1 * size);
        Assert.True(gaps.Max() < 0.05 + (0.08 * size), $"{gaps.Max():F2} m under one of {size:F2} m at {middle}");
    });

    [Fact]
    public void APileStandsStoneOnStone()
    {
        foreach (var (x, z) in HighlandWay.Piles)
        {
            var pile = Stones.Where(s => IsPiled(s.Group, s.At) && Math.Abs(s.Group.Numbers[s.At + 3] - x) < 0.3 && Math.Abs(s.Group.Numbers[s.At + 11] - z) < 0.3)
                .Select(s => Points(s.Group, s.At).Select(p => p.Y - Mesh.Drawn(x, z).Height).ToArray()).OrderBy(h => h.Min()).ToArray();
            Assert.Equal(4, pile.Length);
            Assert.True(pile[0].Min() < 0);
            Assert.All(pile.Zip(pile.Skip(1)), p => Assert.True(p.Second.Min() < p.First.Max()));
            Assert.InRange(pile[^1].Max(), 0.9, 1.9);
        }
    }

    private static bool IsPiled(HighlandRockGroup group, int at) => HighlandWay.Piles.Any(p => Math.Abs(p.X - group.Numbers[at + 3]) < 0.1 && Math.Abs(p.Z - group.Numbers[at + 11]) < 0.1);

    [Fact]
    public void TheSameSeedLaysThemTheSame()
    {
        var again = Lay();
        Assert.Equal(Rocks.All, again.All);
        Assert.Equal(Rocks.Groups[3].Numbers, again.Groups[3].Numbers);
    }
}
