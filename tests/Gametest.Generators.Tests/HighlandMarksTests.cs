namespace Gametest.Generators.Tests;

public class HighlandMarksTests
{
    private static readonly HighlandField Chance = new(HighlandGround.TrialSeed);
    private static readonly HighlandMarks Marks = new(Chance, HighlandYard.Bench);
    private static readonly HighlandMesh Mesh = new(new HighlandGround(HighlandGround.TrialSeed));
    private static readonly HighlandCover Cover = new(Mesh, Chance, Marks);

    [Fact]
    public void TwoWheelsHaveWornTheGroundAndNotWhatIsBetween()
    {
        var (wheels, between) = (new List<double>(), new List<double>());
        for (var i = 40; i < 320; i++)
        {
            var (a, b) = (HighlandTracks.Along[i], HighlandTracks.Along[i + 1]);
            var length = Math.Sqrt(Math.Pow(b.X - a.X, 2) + Math.Pow(b.Z - a.Z, 2));
            var (sideX, sideZ) = ((b.Z - a.Z) / length, -(b.X - a.X) / length);
            wheels.Add(Marks.At(a.X + (HighlandTracks.HalfGauge * sideX), a.Z + (HighlandTracks.HalfGauge * sideZ)).Bare);
            wheels.Add(Marks.At(a.X - (HighlandTracks.HalfGauge * sideX), a.Z - (HighlandTracks.HalfGauge * sideZ)).Bare);
            between.Add(Marks.At(a.X, a.Z).Bare);
            Assert.True(Marks.At(a.X, a.Z).Lush > 0.5);
        }

        // Worn everywhere, and here and there half grown over.
        Assert.InRange(wheels.Average(), 0.45, 0.95);
        Assert.InRange(wheels.Min(), 0.05, 0.4);
        Assert.InRange(between.Average(), 0, 0.12);
    }

    [Fact]
    public void ThereIsBurntEarthUnderBothHolesAndNowhereElse()
    {
        foreach (var side in new[] { 1, -1 })
        {
            Assert.True(Marks.At(side * 1.62 * HighlandStead.HatchEast, side * 1.62 * HighlandStead.HatchNorth).Burnt > 0.6);
            Assert.InRange(Marks.At(side * 1.62 * HighlandStead.HatchNorth, side * -1.62 * HighlandStead.HatchEast).Burnt, 0, 0.05);
        }

        Assert.InRange(Marks.At(6, 6).Burnt, 0, 0.001);
    }

    [Fact]
    public void ItIsTroddenBeforeTheHatchAndSparedAtTheLegs()
    {
        var (x, z) = HighlandPath.At(1);
        Assert.True(Marks.At(x, z).Bare > 0.6);
        var own = HighlandStead.LegMetres;
        var leg = ((own * HighlandStead.HatchEast) + (own * HighlandStead.HatchNorth), (own * HighlandStead.HatchNorth) - (own * HighlandStead.HatchEast));
        Assert.True(Marks.At(leg.Item1, leg.Item2).Lush > 0.8);
        Assert.True(Marks.At(leg.Item1, leg.Item2).Bare < 0.4);
    }

    [Fact]
    public void WhatIsLaidDownIsDarkUnderItAndNotBeside()
    {
        var marks = new HighlandMarks(Chance, HighlandYard.Bench);
        marks.Lay(20, 21, 0.8, 0.7);
        Assert.InRange(marks.At(20, 21).Dark, 0.65, 0.75);
        Assert.InRange(marks.At(22, 21).Dark, 0, 0.001);
        Assert.Equal(HighlandMarks.Size * HighlandMarks.Size * 4, marks.Bytes().Length);
        Assert.Equal(default, marks.At(900, 3));
    }

    [Fact]
    public void WhatTheMapSaysIsReadAlikeFromTheTexture()
    {
        // The field is read as a graphics card reads it: in a point's own middle that point's bytes.
        for (var i = 0; i < 200; i++)
        {
            var (x, y) = ((i * 37) % HighlandNoise.Size, (i * 91) % HighlandNoise.Size);
            Assert.Equal(Chance.Bytes[(4 * ((y * HighlandNoise.Size) + x)) + 2] / 255.0, Chance.At((x + 0.5) / HighlandNoise.Size, (y + 0.5) / HighlandNoise.Size).Z, 5);
            // And in the next smaller copy, between four of them, their mean.
            double Of(int column, int row) => Chance.Bytes[(4 * ((row * HighlandNoise.Size) + column)) + 2] / 255.0;
            var (left, top) = (x & ~1, y & ~1);
            Assert.Equal((Of(left, top) + Of(left + 1, top) + Of(left, top + 1) + Of(left + 1, top + 1)) / 4, Chance.At((left + 1.0) / HighlandNoise.Size, (top + 1.0) / HighlandNoise.Size, 1).Z, 5);
        }
    }

    [Fact]
    public void GrassGrowsOnMostOfThePlaceButNotOnRedRock()
    {
        var all = (from x in Enumerable.Range(-60, 121) from z in Enumerable.Range(-60, 121) select (x, z, Cover: Cover.At(x, z))).ToArray();
        Assert.InRange(all.Average(p => p.Cover.Grown), 0.33, 0.85);
        Assert.All(all.Where(p => Mesh.Lie(p.x, p.z).Red > 0.33), p => Assert.InRange(p.Cover.Grown, 0, 0.3));
        Assert.All(all.Where(p => p.Cover.Granite > 0.9), p => Assert.InRange(p.Cover.Grown, 0, 0.1));
        Assert.All(all, p => Assert.InRange(p.Cover.Bright, 0.4, 1.8));
    }
}
