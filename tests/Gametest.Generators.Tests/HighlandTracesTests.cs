namespace Gametest.Generators.Tests;

public class HighlandTracesTests
{
    private const int Size = HighlandTraces.Size;
    private static readonly HighlandField Chance = new(HighlandGround.TrialSeed);
    private static readonly HighlandGround Ground = new(HighlandGround.TrialSeed);
    private static readonly HighlandMesh Mesh = new(Ground);
    private static readonly byte[] Map = HighlandTraces.Texture(Chance, HighlandGround.TrialSeed, HighlandYard.Bench);

    private static byte At(double x, double z, int channel) =>
        Map[(2 * (((int)((z + HighlandTraces.HalfMetres) / 16 * Size) * Size) + (int)((x + HighlandTraces.HalfMetres) / 16 * Size))) + channel];

    [Fact]
    public void SomebodyHasWalkedBetweenTheHatchTheCratesAndTheTracks()
    {
        foreach (var (start, end, _) in HighlandYard.Bench.Ways)
        {
            // On the way there and close beside it there are prints, and between them none.
            var near = (from i in Enumerable.Range(0, 80) from k in Enumerable.Range(-20, 41)
                        let share = i / 80.0 let across = k / 40.0
                        select At(start.X + (share * (end.X - start.X)) + across, start.Z + (share * (end.Z - start.Z)), 0)).ToArray();
            Assert.InRange(near.Count(p => p > 60) / (double)near.Length, 0.01, 0.4);
        }
    }

    [Fact]
    public void SootLiesUnderBothHolesAndNowhereElse()
    {
        double Mean(double forth, double across) => (from i in Enumerable.Range(-6, 13) from k in Enumerable.Range(-6, 13)
                                                     let f = forth + (i * 0.05) let a = across + (k * 0.05)
                                                     select (double)At((f * HighlandStead.HatchEast) + (a * HighlandStead.HatchNorth), (f * HighlandStead.HatchNorth) - (a * HighlandStead.HatchEast), 1)).Average();
        Assert.True(Mean(1.75, 0) > 90);
        Assert.True(Mean(-1.75, 0) > 90);
        Assert.InRange(Mean(0, 3), 0, 1);
        Assert.InRange(Mean(5.5, 0), 0, 1);
    }

    [Fact]
    public void WhatWasLeftLiesOnTheGroundBeforeTheHatches()
    {
        var (mesh, colours) = HighlandDebris.Build(Mesh, HighlandGround.TrialSeed, HighlandYard.Bench);
        Assert.Equal(mesh.Positions.Length / 3 * 4, colours.Length);
        Assert.InRange(mesh.Indices.Length / 3, 400, 4000);
        for (var i = 0; i < mesh.Positions.Length; i += 3)
        {
            Assert.InRange(mesh.Positions[i + 1] - Mesh.Drawn(mesh.Positions[i], mesh.Positions[i + 2]).Height, -0.14, 0.14);
            Assert.InRange(Math.Sqrt((mesh.Positions[i] * mesh.Positions[i]) + (mesh.Positions[i + 2] * mesh.Positions[i + 2])), 1.2, 4.6);
        }
    }

    [Fact]
    public void ACloudTakesNoMoreOfTheSunThanItMayAndMostOfTheLandIsLit()
    {
        var left = (from x in Enumerable.Range(0, 60) from z in Enumerable.Range(0, 60) select HighlandWeather.Left(Chance, x * 9, z * 9, (280, 500), 0.55)).ToArray();
        Assert.InRange(left.Min(), 0.44, 0.7);
        Assert.InRange(left.Max(), 0.999, 1);
        Assert.InRange(left.Average(), 0.7, 0.95);
        // The place itself is in the sun to begin with, and it is the same as many steps later at as many steps' way.
        Assert.True(HighlandWeather.Left(Chance, 0, 0, (280, 500), 0.55) > 0.99);
        Assert.Equal(HighlandWeather.Left(Chance, 10, 20, (0, 0), 0.55), HighlandWeather.Left(Chance, 79, 49, (69, 29), 0.55), 6);
    }

    [Fact]
    public void SomethingHeavyWasDraggedFromTheHatchToTheWheelTracks()
    {
        // Two grooves all the way, a man's foot broad, and the ground between them untouched where nobody has trodden.
        for (var share = 0.15; share < 0.95; share += 0.05)
        {
            var ((x, z), (nextX, nextZ)) = (HighlandPath.Between(HighlandYard.Bench.Dragged, share), HighlandPath.Between(HighlandYard.Bench.Dragged, share + 0.01));
            var length = Math.Sqrt(Math.Pow(nextX - x, 2) + Math.Pow(nextZ - z, 2));
            var (asideX, asideZ) = (-(nextZ - z) / length, (nextX - x) / length);
            foreach (var side in new[] { -HighlandTraces.HalfRunners, HighlandTraces.HalfRunners })
            {
                var pressed = Enumerable.Range(-6, 13).Select(i => At(x + ((side + (i * 0.016)) * asideX), z + ((side + (i * 0.016)) * asideZ), 0)).ToArray();
                Assert.True(pressed.Max() > 70, $"no groove at {share:F2}");
                Assert.True(pressed.Count(p => p > 60) < 13);
            }
        }

        // Beside the way nobody dragged anything.
        Assert.Equal(0, At(4, 4, 0));
    }

    [Fact]
    public void SootGoesUpInTonguesAndNotBeforeTheHole()
    {
        var map = HighlandSoot.Texture(Chance);
        int Thick(double across, double up) => map[(4 * (((int)((HighlandSoot.Over - up) * HighlandSoot.High) * HighlandSoot.Wide) + (int)((across + 1) / 2 * HighlandSoot.Wide))) + 3];
        // How high each stretch along the edge goes: some hardly at all and some more than twice as high as others.
        var heights = Enumerable.Range(-6, 13).Select(i => Enumerable.Range(1, 60).Count(k => Thick(i / 10.0, k * 0.01) > 40)).ToArray();
        Assert.True(heights.Max() > 2 * heights.Order().ElementAt(1), string.Join(" ", heights));
        Assert.InRange(heights.Max(), 20, 60);
        Assert.True(Enumerable.Range(-6, 13).Average(i => Thick(i / 10.0, 0.01)) > 60);
        Assert.All(Enumerable.Range(-9, 19), i => Assert.Equal(0, Thick(i / 10.0, -0.1)));
        Assert.All(Enumerable.Range(0, HighlandSoot.High), row => Assert.Equal(0, map[(4 * row * HighlandSoot.Wide) + 3]));
    }

    [Fact]
    public void EarthIsPushedUpAgainstWhatStandsThereAndRunsOutIntoTheGround()
    {
        var banks = HighlandBanks.Build(Mesh, Chance, HighlandYard.Bench);
        var points = banks.Positions.Chunk(3).Select(p => (X: (double)p[0], Z: (double)p[2], High: p[1] - Mesh.Drawn(p[0], p[2]).Height)).ToArray();
        foreach (var (outline, high, _) in HighlandBanks.Footprints(HighlandYard.Bench))
        {
            var (x, z) = (outline.Average(p => p.X), outline.Average(p => p.Z));
            var reach = outline.Max(p => Math.Sqrt(Math.Pow(p.X - x, 2) + Math.Pow(p.Z - z, 2)));
            // At its sides there is earth, more here and less there; and the farthest of it is under the ground.
            var near = points.Where(p => Math.Sqrt(Math.Pow(p.X - x, 2) + Math.Pow(p.Z - z, 2)) < reach + 0.6).ToArray();
            Assert.InRange(near.Max(p => p.High), 0.5 * high, 2 * high);
            Assert.True(near.OrderByDescending(p => Math.Sqrt(Math.Pow(p.X - x, 2) + Math.Pow(p.Z - z, 2))).First().High < 0.03);
        }

        Assert.All(banks.Normals.Chunk(3), n => Assert.True(n[1] > -0.001f));
    }

    [Fact]
    public void BitsOfPlateAreBentAndLieHalfInTheEarth()
    {
        // The plates are the first fifteen: each of their corners, held to the ground.
        var (mesh, _) = HighlandDebris.Build(Mesh, HighlandGround.TrialSeed, HighlandYard.Bench);
        var high = mesh.Positions.Chunk(3).Select(p => p[1] - Mesh.Drawn(p[0], p[2]).Height).ToArray();
        Assert.InRange(high.Count(h => h < 0) / (double)high.Length, 0.2, 0.65);
        Assert.InRange(high.Max(), 0.03, 0.14);
    }
}
