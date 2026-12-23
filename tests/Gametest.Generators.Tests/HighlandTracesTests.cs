namespace Gametest.Generators.Tests;

public class HighlandTracesTests
{
    private const int Size = HighlandTraces.Size;
    private static readonly HighlandField Chance = new(HighlandGround.TrialSeed);
    private static readonly HighlandGround Ground = new(HighlandGround.TrialSeed);
    private static readonly HighlandMesh Mesh = new(Ground);
    private static readonly byte[] Map = HighlandTraces.Texture(Chance, HighlandGround.TrialSeed);

    private static byte At(double x, double z, int channel) =>
        Map[(2 * (((int)((z + HighlandTraces.HalfMetres) / 16 * Size) * Size) + (int)((x + HighlandTraces.HalfMetres) / 16 * Size))) + channel];

    [Fact]
    public void SomebodyHasWalkedBetweenTheHatchTheCratesAndTheTracks()
    {
        foreach (var (start, end) in HighlandTraces.Trails)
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
        var (mesh, colours) = HighlandDebris.Build(Mesh, HighlandGround.TrialSeed);
        Assert.Equal(mesh.Positions.Length / 3 * 4, colours.Length);
        Assert.InRange(mesh.Indices.Length / 3, 400, 3000);
        for (var i = 0; i < mesh.Positions.Length; i += 3)
        {
            Assert.InRange(mesh.Positions[i + 1] - Mesh.Drawn(mesh.Positions[i], mesh.Positions[i + 2]).Height, -0.12, 0.12);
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
    public void TheRedEdgeIsOfPiecesOfAllSizesAndGoesDownIntoTheGroundAtItsEnds()
    {
        var rocks = new HighlandRocks(Ground, Mesh, new HighlandCover(Mesh, Chance, new HighlandMarks(Chance)), HighlandGround.TrialSeed);
        var red = rocks.Patches.SelectMany(p => Enumerable.Range(0, p.Mesh.Positions.Length / 3).Where(i => p.Traits[(4 * i) + 2] > 150)
            .Select(i => (X: p.Mesh.Positions[3 * i], Y: p.Mesh.Positions[(3 * i) + 1], Z: p.Mesh.Positions[(3 * i) + 2]))).ToArray();
        double Highest(double from, double to) => red.Where(v => (v.X - v.Z) * 0.7071 is var along && along >= from && along < to).Select(v => (double)(v.Y - Mesh.Drawn(v.X, v.Z).Height)).DefaultIfEmpty(0).Max();
        var top = red.Max(v => v.Y) - red.Min(v => v.Y);
        Assert.InRange(top, 8, 18);
        Assert.InRange(Highest(38, 60), 0, 2.2);
        Assert.InRange(Highest(-60, -47), 0, 2.2);
        // Fallen pieces from a fist's size to a hut's.
        var fallen = rocks.All.Where(r => r.IsRed).Select(r => r.Reach).ToArray();
        Assert.True(fallen.Min() < 0.15);
        Assert.True(fallen.Max() > 1.1);
        Assert.True(fallen.Count(r => r < 0.3) > 0.5 * fallen.Length);
    }
}
