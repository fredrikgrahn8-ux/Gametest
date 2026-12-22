using System.Diagnostics;
using System.Numerics;
using System.Security.Cryptography;
using Gametest.Logic;
using Xunit.Abstractions;

namespace Gametest.Generators.Tests;

public class CavityVolumeTests(ITestOutputHelper output)
{
    private const float Millimetre = 0.001f;
    private const float Cell = 4 * Millimetre;
    private const float Radius = 12 * Millimetre;

    public static TheoryData<int> Indexes() => CarbineFormTests.Indexes();

    [Fact]
    public void OnAFlatSideHalfIsFilled()
    {
        // Wherever the side lies between the cells, and whichever way it looks.
        for (var i = 0; i < 9; i++)
        {
            var half = (30 + 0.47f * i) * Millimetre;
            var grid = CavityVolume.Of([Box(-half, half, -half, half, -half, half)], Cell, Radius);
            Assert.All(
                new[] { new(half, 0, 0), new(-half, 0, 0), new(0, half, 0), new(0, -half, 0), new(0, 0, half), new Vector3(3 * Millimetre, 0, -half) },
                p => Assert.Equal(0.5f, At(grid, p), 0.015f));
            Assert.Equal(1f, At(grid, Vector3.Zero), 1e-6f);
            Assert.Equal(0.5f, At(CavityVolume.Of([Leaning(half)], Cell, Radius), new Vector3(half, 0, half) / 2), 0.02f);
        }
    }

    [Fact]
    public void AtAnOutwardCornerLessIsFilled()
    {
        const float half = 31 * Millimetre;
        var grid = CavityVolume.Of([Box(-half, half, -half, half, -half, half)], Cell, Radius);
        Assert.Equal(0.25f, At(grid, new Vector3(half, half, 0)), 0.02f);
        Assert.Equal(0.125f, At(grid, new Vector3(half, half, half)), 0.02f);
    }

    [Fact]
    public void InTheCornerBetweenTwoPartsMoreIsFilledAndNotOnTheOpenSideNearby()
    {
        // A box on a plate, a little down into it.
        var grid = CavityVolume.Of(
            [Box(-0.05f, 0.05f, -0.03f, 0, -0.05f, 0.05f), Box(-0.02f, 0.02f, -0.002f, 0.03f, -0.05f, 0.05f)], Cell, Radius);
        Assert.Equal(0.75f, At(grid, new Vector3(0.02f, 0, 0)), 0.02f);
        Assert.Equal(0.5f, At(grid, new Vector3(0.02f + Radius, 0, 0)), 0.02f);
        Assert.Equal(0.5f, At(grid, new Vector3(0.02f, 0.015f, 0)), 0.02f);
    }

    [Theory]
    [InlineData(1f, 2f, 0.61f)]
    [InlineData(1.5f, 2f, 0.61f)]
    [InlineData(2f, 2f, 0.61f)]
    [InlineData(1f, 5f, 0.78f)]
    [InlineData(2f, 5f, 0.76f)]
    public void AGapNarrowerThanTheRadiusIsACrevice(float width, float depth, float least)
    {
        for (var i = 0; i < 8; i++)
        {
            // A seam along the bore, moved half a millimetre at a time over the cells; its floor is a part of its own.
            var (middle, half, floor) = (0.5f * i * Millimetre, width / 2 * Millimetre, -depth * Millimetre);
            var grid = CavityVolume.Of(
                [
                    Box(-0.04f, 0.04f, -0.03f, floor, -0.04f, 0.04f),
                    Box(-0.04f, 0.04f, -0.03f, 0, -0.04f, middle - half), Box(-0.04f, 0.04f, -0.03f, 0, middle + half, 0.04f),
                ],
                Cell, Radius);
            Assert.InRange(At(grid, new Vector3(0, floor, middle)), least, 1f);
            // The flat side past it, and close by it, is no crevice.
            Assert.Equal(0.5f, At(grid, new Vector3(0, 0, middle + 15 * Millimetre)), 0.015f);
            Assert.InRange(At(grid, new Vector3(0, 0, middle + half + 1 * Millimetre)), 0.4f, 0.51f);
        }
    }

    [Fact]
    public void WhatIsInsideTwoPartsIsFilledOnce()
    {
        var whole = CavityVolume.Of([Box(-0.03f, 0.03f, -0.02f, 0.02f, -0.02f, 0.02f)], Cell, Radius);
        var overlapping = CavityVolume.Of(
            [
                Box(-0.03f, 0.01f, -0.02f, 0.02f, -0.02f, 0.02f), Box(-0.01f, 0.03f, -0.02f, 0.02f, -0.02f, 0.02f),
                Box(-0.005f, 0.02f, -0.01f, 0.01f, -0.015f, 0.01f),
            ],
            Cell, Radius);
        // The same but for rounding.
        Assert.Equal(whole.Filled.Length, overlapping.Filled.Length);
        Assert.All(whole.Filled.Zip(overlapping.Filled), b => Assert.InRange(b.First - b.Second, -1, 1));
    }

    [Fact]
    public void EveryCellIsFilledAsMuchAsThePartsFillIt()
    {
        // With a radius that hardly passes the cell nothing is averaged. The turned box has no side along a ray.
        const float cell = 1.5f * Millimetre;
        foreach (var mesh in new[] { Leaning(0.02f), Lathe.Turn([(0, 0.01f), (0.02f, 0.015f), (0.05f, 0.01f)], 17, 0.004f) })
        {
            var grid = CavityVolume.Of([mesh], cell, 1.0001f * cell);
            var volume = grid.Filled.Sum(b => b / 255.0) * cell * cell * cell;
            Assert.Equal(ShapeChecks.SignedVolume(mesh), volume, 0.002 * ShapeChecks.SignedVolume(mesh));
        }
    }

    [Fact]
    public void TheSamePartsGiveTheSameGridInAnyOrder()
    {
        var parts = Parts(3);
        var grid = CavityVolume.Of(parts, Cell, Radius);
        foreach (var again in new[] { CavityVolume.Of(Parts(3), Cell, Radius), CavityVolume.Of([.. parts.AsEnumerable().Reverse()], Cell, Radius) })
        {
            Assert.Equal((grid.CountX, grid.CountY, grid.CountZ, grid.Origin), (again.CountX, again.CountY, again.CountZ, again.Origin));
            Assert.True(grid.Filled.SequenceEqual(again.Filled));
        }
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void TheTargetCarbineIsDeepInItsSeamAndNotOnItsSides(int i)
    {
        var recipe = CarbineFormTests.Recipe(i);
        var parts = CarbineTarget.Build(recipe);
        var meshes = parts.Select(p => p.Mesh).ToArray();
        var grid = CavityVolume.Of(meshes, Cell, Radius);
        Assert.Equal(grid.CountX * grid.CountY * grid.CountZ, grid.Filled.Length);

        // Every point lies in the grid, with at least a cell to spare.
        var last = grid.Origin + grid.Cell * new Vector3(grid.CountX, grid.CountY, grid.CountZ);
        Assert.All(meshes.SelectMany(MeshAssert.Positions), p =>
            Assert.True(Vector3.Min(p - grid.Origin, last - p) is { X: > 0.99f * Cell, Y: > 0.99f * Cell, Z: > 0.99f * Cell }));

        // The seam between the receiver's halves is 1.6 mm wide. Seen straight from the side, over the grip where nothing
        // else is near, its floor is the first thing met, and 5 mm above it the flat side is.
        var solids = meshes.Select(m => new MeshGeometry.Solid(m)).ToArray();
        float First(float x, float y)
        {
            var from = new Vector3(x, y, 1000) * Millimetre;
            var way = solids.SelectMany(s => MeshGeometry.Crossings(s, from, -Vector3.UnitZ)).Min();
            return At(grid, from - way * Vector3.UnitZ);
        }

        var seam = -0.2f * recipe.ReceiverHeightMm;
        for (var x = 20.3f; x < 0.2f * recipe.ReceiverMm; x += 7)
        {
            Assert.InRange(First(x, seam + 0.01f), 0.6f, 0.8f);
            Assert.InRange(First(x, seam + 5), 0.4f, 0.52f);
        }
    }

    [Fact]
    public void EachCellOfTheTargetCarbineIsFilledOnlyWhereItIsInsideAPart()
    {
        const float cell = 9 * Millimetre;
        var solids = Parts(5).SelectMany(MeshGeometry.Pieces).Select(p => new MeshGeometry.Solid(p)).ToArray();
        var grid = CavityVolume.Of(Parts(5), cell, 1.0001f * cell);
        var (full, empty) = (0, 0);
        for (var i = 0; i < grid.Filled.Length; i++)
        {
            if (grid.Filled[i] is not (0 or 255))
            {
                continue;
            }

            // A little off the middle, where no ray runs along a face.
            var middle = grid.Origin + cell * new Vector3(
                i % grid.CountX + 0.513f, i / grid.CountX % grid.CountY + 0.491f, i / grid.CountX / grid.CountY + 0.507f);
            var inside = solids.Any(s => MeshGeometry.Crossings(s, middle, Vector3.Normalize(new Vector3(0.3713f, 0.7391f, 0.5627f))).Length % 2 == 1);
            Assert.True(inside == (grid.Filled[i] == 255), $"{middle} is filled to {grid.Filled[i]}");
            (full, empty) = inside ? (full + 1, empty) : (full, empty + 1);
        }

        Assert.True(full > 50 && empty > 1000, $"{full} full and {empty} empty cells");
    }

    /// <summary>The very bytes for one carbine, so that no change comes unseen. As for its form, only worked out on Linux x64.</summary>
    [Fact]
    public void TheGridOfOneCarbineIsTheSameToTheBit()
    {
        var grid = CavityVolume.Of(Parts(6), Cell, Radius);
        Assert.Equal((217, 79, 18), (grid.CountX, grid.CountY, grid.CountZ));
        Assert.Equal(22.813, grid.Filled.Average(b => b), 0.001);
        Assert.Equal("8E867907FB5B9363D723F678433093720968C2F51FFDF2CC4651C62CDCDABC45", Convert.ToHexString(SHA256.HashData(grid.Filled)));
    }

    /// <summary>
    /// Prints how long a whole carbine takes, which concept 17.10 gives 100 ms after the first time in a finished build.
    /// The machine that runs the tests may be busy, and CI's code coverage alone makes it some fifty times slower (about
    /// 1.5 s), so that the test itself only fails when something is badly wrong.
    /// </summary>
    [Fact]
    public void AWholeCarbineIsWorkedOutInTime()
    {
        var best = (Form: double.MaxValue, Edges: double.MaxValue, Crevices: double.MaxValue);
        for (var i = 0; i < 6; i++)
        {
            var watch = Stopwatch.StartNew();
            var parts = Parts(0);
            var form = watch.Elapsed.TotalMilliseconds;
            foreach (var part in parts)
            {
                EdgedMesh.Of(part, 35f);
            }

            var edges = watch.Elapsed.TotalMilliseconds;
            CavityVolume.Of(parts, Cell, Radius);
            var crevices = watch.Elapsed.TotalMilliseconds;
            best = (Math.Min(best.Form, form), Math.Min(best.Edges, edges - form), Math.Min(best.Crevices, crevices - edges));
        }

        output.WriteLine($"Form {best.Form:F1} ms, edges {best.Edges:F1} ms, crevices {best.Crevices:F1} ms.");
        Assert.InRange(best.Form + best.Edges + best.Crevices, 0, 10_000);
    }

    [Fact]
    public void WhatHasNoInsideIsRefused()
    {
        var box = Box(-0.02f, 0.02f, -0.02f, 0.02f, -0.02f, 0.02f);
        Assert.Throws<ArgumentNullException>(() => CavityVolume.Of(null!, Cell, Radius));
        Assert.Throws<ArgumentException>(() => CavityVolume.Of([], Cell, Radius));
        Assert.Throws<ArgumentException>(() => CavityVolume.Of([new Mesh([], [], [])], Cell, Radius));
        // Without the triangle at one end a ray goes in and never out.
        Assert.Throws<ArgumentException>(() => CavityVolume.Of(
            [box with { Indices = [.. box.Indices.Chunk(3).Where(t => t.Any(i => box.Normals[3 * i] < 0.5f)).SelectMany(t => t)] }], Cell, Radius));
        Assert.Throws<ArgumentOutOfRangeException>(() => CavityVolume.Of([box], 0, Radius));
        Assert.Throws<ArgumentOutOfRangeException>(() => CavityVolume.Of([box], float.NaN, Radius));
        Assert.Throws<ArgumentOutOfRangeException>(() => CavityVolume.Of([box], 1e-6f, Radius));
        Assert.Throws<ArgumentOutOfRangeException>(() => CavityVolume.Of([box], Cell, Cell));
        Assert.Throws<ArgumentOutOfRangeException>(() => CavityVolume.Of([box], Cell, float.NaN));
    }

    [Fact]
    public void APartWoundInwardsIsRefused()
    {
        var box = Box(-0.02f, 0.02f, -0.02f, 0.02f, -0.02f, 0.02f);
        static Mesh Turned(Mesh mesh) => mesh with { Indices = [.. mesh.Indices.Chunk(3).SelectMany(t => new[] { t[0], t[2], t[1] })] };
        Assert.Throws<ArgumentException>(() => CavityVolume.Of([Turned(box)], Cell, Radius));
        // Also where it is wholly inside another, which would else get a hole.
        var around = Box(-0.04f, 0.04f, -0.04f, 0.04f, -0.04f, 0.04f);
        Assert.Throws<ArgumentException>(() => CavityVolume.Of([around, Turned(box)], Cell, Radius));
        // And one piece of a part whose other piece is bigger.
        var aside = Turned(Box(0.05f, 0.06f, -0.01f, 0.01f, -0.01f, 0.01f));
        var both = new Mesh(
            [.. around.Positions, .. aside.Positions],
            [.. around.Normals, .. aside.Normals],
            [.. around.Indices, .. aside.Indices.Select(i => i + around.Positions.Length / 3)]);
        Assert.Throws<ArgumentException>(() => CavityVolume.Of([both], Cell, Radius));
        // A hollow is a surface wound inwards within its own part, and is no fault.
        var hollow = both with { Positions = [.. around.Positions, .. Turned(box).Positions], Normals = [.. around.Normals, .. box.Normals], Indices = [.. around.Indices, .. Turned(box).Indices.Select(i => i + around.Positions.Length / 3)] };
        Assert.InRange(At(CavityVolume.Of([hollow], Cell, Radius), Vector3.Zero), 0f, 0.01f);
    }

    private static Mesh[] Parts(int i) => [.. CarbineTarget.Build(CarbineFormTests.Recipe(i)).Select(p => p.Mesh)];

    /// <summary>How filled it is at a place, 0 to 1, as a graphics card reads a texture: between the middles of the eight nearest cells.</summary>
    private static float At(CavityVolume grid, Vector3 place)
    {
        var p = (place - grid.Origin) / grid.Cell - new Vector3(0.5f);
        var (x, y, z) = ((int)MathF.Floor(p.X), (int)MathF.Floor(p.Y), (int)MathF.Floor(p.Z));
        var sum = 0f;
        for (var corner = 0; corner < 8; corner++)
        {
            var (i, j, k) = (x + (corner & 1), y + (corner >> 1 & 1), z + (corner >> 2));
            sum += (1 - MathF.Abs(p.X - i)) * (1 - MathF.Abs(p.Y - j)) * (1 - MathF.Abs(p.Z - k))
                * grid.Filled[i + grid.CountX * (j + grid.CountY * k)];
        }

        return sum / 255;
    }

    private static Mesh Box(float x0, float x1, float y0, float y1, float z0, float z1)
    {
        var mesh = Extrude.Prism([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], (z1 - z0) / 2);
        return mesh with { Positions = [.. mesh.Positions.Select((v, i) => i % 3 == 2 ? v + (z0 + z1) / 2 : v)] };
    }

    /// <summary>A bar with its corners up and down, fore and aft along y: its sides lean 45 degrees between x and z.</summary>
    private static Mesh Leaning(float half) => Loft.Between(
        [.. new[] { -half, half }.Select(y => new Frame(
            new Vector3(0, y, 0), Vector3.UnitZ, Vector3.UnitX, [(half, 0), (0, half), (-half, 0), (0, -half)]))],
        30f);
}
