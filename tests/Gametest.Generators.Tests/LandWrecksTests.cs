namespace Gametest.Generators.Tests;

public class LandWrecksTests
{
    private static readonly LandGround World = LandGroundTests.World;
    private static readonly LandPlace Built = new((-1850, 330), 40, (x, z) => Math.Max(Math.Abs(x + 1850), Math.Abs(z - 330)) - 40);
    private static readonly IReadOnlyList<LandWreck> Near = LandWrecks.Near(World, LandScarsTests.Scars, [Built]);

    private static IEnumerable<(double X, double Y, double Z)> Points(LandWreck wreck) =>
        Enumerable.Range(0, wreck.Mesh.Positions.Length / 3).Select(i => ((double)wreck.Mesh.Positions[3 * i], (double)wreck.Mesh.Positions[(3 * i) + 1], (double)wreck.Mesh.Positions[(3 * i) + 2]));

    /// <summary>What is large stands where nobody comes: the rules' ground ends at two kilometres.</summary>
    [Fact]
    public void TheGreatOnesStandOutsideTheRulesGround()
    {
        var beyond = new LandBeyond(World, HighlandGround.TrialSeed);
        var far = LandWrecks.Far(beyond.Height);
        Assert.Equal(3, far.Count);
        Assert.All(far, w =>
        {
            var points = Points(w).ToArray();
            Assert.All(points, p => Assert.True(Math.Max(Math.Abs(p.X), Math.Abs(p.Z)) > 2_050, $"{w.Name} at {p}"));
            // It is seen for what it is, and it is sunk.
            Assert.InRange(points.Max(p => p.Y - beyond.Height(p.X, p.Z)), 30, 260);
            Assert.Contains(points, p => p.Y < beyond.Height(p.X, p.Z) - 1);
            Assert.InRange(w.Mesh.Indices.Length / 3, 300, 9_000);
            Assert.Equal(w.Mesh.Positions.Length / 3 * 4, w.Colours.Length);
        });
    }

    /// <summary>The match draws what this gives it and asks for nothing by name: what is missing here is not on the land.</summary>
    [Fact]
    public void AllOfItIsHandedOver()
    {
        var beyond = new LandBeyond(World, HighlandGround.TrialSeed);
        var all = LandWrecks.All(beyond, World, LandScarsTests.Scars, [Built]);
        Assert.Equal(3 + 2 + Near.Count, all.Count);
        Assert.Single(all, w => w.Name == "tether" && w.IsGreat && !w.Sways);
        Assert.Single(all, w => w.Name == "strands" && w.IsGreat && w.Sways);
        Assert.Equal(all.Count, all.Select(w => w.Name).Distinct().Count());
        Assert.Contains(", LandWrecks.All(beyond, ground, scars, places))", HighlandShaderTests.Client("LandWork.cs"), StringComparison.Ordinal);
        Assert.Contains("work.Beyond.Patches.Concat(work.Rocks)", HighlandShaderTests.Client("LandSurface.cs"), StringComparison.Ordinal);
    }

    /// <summary>The rules know of none of it, so nobody may be hidden by it: it is flat, or as thin as a stake.</summary>
    [Fact]
    public void WhatOneCanComeToHidesNobody()
    {
        Assert.InRange(Near.Count(w => w.Name.StartsWith("skin", StringComparison.Ordinal)), 10, 26);
        Assert.InRange(Near.Count(w => w.Name.StartsWith("mark", StringComparison.Ordinal)), 60, 200);
        Assert.All(Near, w =>
        {
            var high = Points(w).Where(p => p.Y - World.Drawn(p.X, p.Z).Height > LandWrecks.FlatMetres).ToArray();
            if (high.Length > 0)
            {
                Assert.All(high, p => Assert.InRange(p.Y - World.Drawn(p.X, p.Z).Height, 0, LandWrecks.StakeHigh + 0.05));
                Assert.InRange(high.Max(p => p.X) - high.Min(p => p.X), 0, LandWrecks.StakeMetres + 0.06);
                Assert.InRange(high.Max(p => p.Z) - high.Min(p => p.Z), 0, LandWrecks.StakeMetres + 0.01);
            }
        });
    }

    [Fact]
    public void NoneOfItLiesInWhatIsBuiltOrInTheWheelTracks() =>
        Assert.All(Near.SelectMany(Points), p =>
        {
            Assert.True(Built.Away(p.X, p.Z) > 0);
            Assert.True(LandWay.Worn(p.X, p.Z) < 0.5);
        });
}
