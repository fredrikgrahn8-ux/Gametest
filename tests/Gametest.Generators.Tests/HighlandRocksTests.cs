namespace Gametest.Generators.Tests;

public class HighlandRocksTests
{
    private static readonly HighlandGround Ground = new(HighlandGround.TrialSeed);
    private static readonly HighlandMesh Mesh = new(Ground);
    private static readonly HighlandRocks Rocks = Lay();

    private static HighlandRocks Lay()
    {
        var chance = new HighlandField(HighlandGround.TrialSeed);
        return new HighlandRocks(Ground, Mesh, new HighlandCover(Mesh, chance, new HighlandMarks(chance)), HighlandGround.TrialSeed);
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
        Assert.InRange(Rocks.All.Count(r => r.IsRed), 150, 700);
    }

    [Fact]
    public void ItIsLightEnoughToDraw()
    {
        Assert.InRange(Rocks.Patches.Sum(p => p.Mesh.Indices.Length / 3), 40_000, 260_000);
        Assert.All(Rocks.Patches, p => Assert.Equal(p.Mesh.Positions.Length / 3 * 4, p.Traits.Length));
        Assert.All(Rocks.Patches, p => Assert.All(p.Mesh.Positions, v => Assert.True(float.IsFinite(v))));
        Assert.All(Rocks.Patches, p => Assert.All(p.Mesh.Normals, v => Assert.InRange(v, -1.001f, 1.001f)));
    }

    [Fact]
    public void EveryStoneIsPartlyInTheGround()
    {
        // The lowest point near each stone's middle is under the ground there.
        var points = Rocks.Patches.SelectMany(p => p.Mesh.Positions.Chunk(3)).ToLookup(v => ((int)Math.Floor(v[0] / 2), (int)Math.Floor(v[2] / 2)));
        Assert.All(Rocks.All, r =>
        {
            var near = from i in Enumerable.Range(-1, 3) from k in Enumerable.Range(-1, 3) from v in points[((int)Math.Floor(r.X / 2) + i, (int)Math.Floor(r.Z / 2) + k)]
                       where Math.Pow(v[0] - r.X, 2) + Math.Pow(v[2] - r.Z, 2) < 2 * r.Reach * r.Reach select v[1] - Mesh.Drawn(v[0], v[2]).Height;
            Assert.True(near.Min() < 0);
        });
    }

    [Fact]
    public void TheSameSeedLaysThemTheSame()
    {
        var again = Lay();
        Assert.Equal(Rocks.All, again.All);
        Assert.Equal(Rocks.Patches[3].Mesh.Positions, again.Patches[3].Mesh.Positions);
    }
}
