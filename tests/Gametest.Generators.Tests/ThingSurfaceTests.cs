using System.Numerics;
using Gametest.Logic.Things;

namespace Gametest.Generators.Tests;

/// <summary>What the client is told of a thing's form beside its shape: its plates, its grids and the sky over it.</summary>
public class ThingSurfaceTests
{
    [Fact]
    public void APlateKnowsHowFarItsBordersAre()
    {
        var mesh = Joined([Box(new(0, 1, 0), new(0.4f, 1, 0.02f)), Box(new(2, 1, 0), new(0.4f, 1, 0.02f))]);
        var plates = ThingPlates.Of(mesh, 3);
        for (var corner = 0; corner < mesh.Indices.Length; corner++)
        {
            var p = At(mesh, corner);
            var normal = Flat(mesh, corner / 3);
            var (down, up, left, right) = (plates.Borders[4 * corner], plates.Borders[4 * corner + 1], plates.Borders[4 * corner + 2], plates.Borders[4 * corner + 3]);
            var lies = MathF.Abs(normal.Y) > 0.8f;
            Assert.Equal(lies ? 0.02f : 1f, down + up, 1e-5f);
            Assert.Equal(MathF.Abs(normal.X) > 0.8f ? 0.02f : 0.4f, left + right, 1e-5f);
            // The broad sides are a sheet's; its ends are not.
            Assert.Equal(MathF.Abs(normal.Z) > 0.8f ? 1f : 0f, plates.Flat[corner], 1e-6f);
            if (!lies)
            {
                Assert.Equal(p.Y - 0.5f, up, 1e-5f);
            }
        }

        // One number for each of the two, and not the same.
        Assert.Equal(2, plates.Lots.Distinct().Count());
        Assert.All(plates.Lots, l => Assert.InRange(l, 0f, 0.99999f));
        Assert.Equal(plates.Lots, ThingPlates.Of(mesh, 3).Lots);
        Assert.NotEqual(plates.Lots, ThingPlates.Of(mesh, 4).Lots);
    }

    [Fact]
    public void EachOfTheSilosPlatesHasANumberOfItsOwn()
    {
        var casing = SiloForm.Build(SiloState.Closed).Single(p => p.Name == "casing");
        var lots = ThingPlates.Of(casing.Mesh, 1).Lots.Distinct().ToArray();
        Assert.Equal(16, lots.Length);
        Assert.All(lots, l => Assert.Equal(1, lots.Count(other => MathF.Abs(other - l) < 1e-3f)));
    }

    [Fact]
    public void TheCellsFollowTheThingsSizeAndAreNeverMoreThanACardTakes()
    {
        Assert.Equal(ThingGrid.LeastCell, ThingGrid.CellFor(new(0.5f, 0.3f, 0.35f)), 1e-7f);
        Assert.InRange(ThingGrid.CellFor(new(3, 6, 3)), 0.025f, 0.035f);
        var (min, max) = ThingGrid.BoxOf(SiloForm.Build(SiloState.Closed).Select(p => p.Mesh));
        Assert.True(Vector3.Distance(max - min, new(3, 6, 3)) < 1e-4f);
        foreach (var size in new[] { max - min, new Vector3(0.9f, 0.18f, 0.4f), new Vector3(1.2f, 1, 1.2f) })
        {
            var cell = ThingGrid.CellFor(size);
            Assert.True(MathF.Max(size.X, MathF.Max(size.Y, size.Z)) / cell + 2 <= 256);
            // Two grids of four bytes a cell, in megabytes.
            Assert.InRange(8e-6f * (size.X / cell + 2) * (size.Y / cell + 2) * (size.Z / cell + 2), 0, 50);
        }
    }

    [Fact]
    public void TheSkyIsSeenFromTheTopAndNotFromInsideOrUnderneath()
    {
        // A hollow box with one side gone, standing on nothing.
        var walls = Joined(
        [
            Box(new(0, 1, 0), new(1, 0.05f, 1)), Box(new(0, 0, 0), new(1.02f, 0.05f, 1.02f)), Box(new(-0.5f, 0.5f, 0), new(0.05f, 1, 1.04f)),
            Box(new(0, 0.5f, 0.5f), new(1.06f, 1.02f, 0.05f)), Box(new(0, 0.5f, -0.5f), new(1.08f, 1.04f, 0.05f)),
        ]);
        var grid = CavityVolume.Of([walls], 0.04f, 0.0404f);
        var share = SkyShare.Of(grid);
        Assert.Equal(grid.Filled.Length, share.Length);
        Assert.InRange(At(new(0, 1.05f, 0)), 0.97f, 1);
        Assert.InRange(At(new(-0.35f, 0.5f, 0)), 0, 0.12f);
        Assert.InRange(At(new(0.46f, 0.5f, 0)), 0.15f, 0.6f);
        Assert.True(At(new(0.46f, 0.5f, 0)) > 2 * At(new(-0.35f, 0.5f, 0)));
        Assert.InRange(At(new(0, -0.05f, 0)), 0, 0.2f);
        Assert.Throws<ArgumentNullException>(() => SkyShare.Of(null!));

        float At(Vector3 p)
        {
            var c = (p - grid.Origin) / grid.Cell;
            return share[(int)c.X + grid.CountX * ((int)c.Y + grid.CountY * (int)c.Z)] / 255f;
        }
    }

    [Fact]
    public void TheTorchHasBurntWhatItCutAndNothingElse()
    {
        Assert.Empty(SiloForm.Scorched(SiloState.Closed));
        Assert.Throws<ArgumentNullException>(() => SiloForm.Scorched(null!));
        foreach (var state in SiloState.Named.Select(n => n.State).Where(st => st.IsCut))
        {
            var places = SiloForm.Scorched(state);
            var parts = SiloForm.Build(state);
            Assert.Equal(["cut edge", "cut plates' edges"], places.Select(p => p.Name).Distinct());
            ThingRules.None(new ThingRules(parts).Misplaced(places));
            // A torch that went along the cut has not been at what hangs over it, behind it or beside it.
            foreach (var part in parts.Where(p => p.Name is "shoulder" or "ladder" or "rungs" or "feed pipe" or "vessel" or "rails" or "lugs" or "grille" or "feet"))
            {
                Assert.True(!places.Any(p => p.MayReach(part.Mesh)), $"the torch has been at the {part.Name}");
            }

            // Every place is as near the cut as it is broad.
            var cut = parts.Where(p => p.Name is "cut edge" or "cut plates' edges").Select(p => new MeshGeometry.Solid(p.Mesh)).ToArray();
            Assert.All(places, p => Assert.InRange(cut.Min(c => MeshGeometry.Nearest(p, c)), 0, 0.4f * p.Radius));
        }
    }

    /// <summary>The client's list cannot be reached from here, since it needs the engine; its text can. A treatment without a surface is else found when a thing is shown.</summary>
    [Fact]
    public void TheClientHasASurfaceForEveryTreatment()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Gametest.slnx")))
        {
            folder = folder.Parent;
        }

        var text = File.ReadAllText(Path.Combine(folder!.FullName, "client", "ThingSurfaces.cs"));
        Assert.All(Enum.GetNames<ThingTreatment>(), t => Assert.Contains($"[ThingTreatment.{t}] = new(", text, StringComparison.Ordinal));
    }

    private static Mesh Joined(Mesh[] meshes) => new(
        [.. meshes.SelectMany(m => m.Positions)], [.. meshes.SelectMany(m => m.Normals)],
        [.. meshes.SelectMany((m, i) => m.Indices.Select(n => n + (meshes.Take(i).Sum(b => b.Positions.Length) / 3)))]);

    private static Mesh Box(Vector3 middle, Vector3 size)
    {
        var (x, y) = (size.X / 2, size.Y / 2);
        (float, float)[] outline = [(x, y), (-x, y), (-x, -y), (x, -y)];
        return Loft.Between(
            [
                new Frame(middle - Vector3.UnitZ * size.Z / 2, Vector3.UnitX, Vector3.UnitY, outline),
                new Frame(middle + Vector3.UnitZ * size.Z / 2, Vector3.UnitX, Vector3.UnitY, outline),
            ],
            38);
    }

    private static Vector3 At(Mesh mesh, int corner)
    {
        var i = 3 * mesh.Indices[corner];
        return new(mesh.Positions[i], mesh.Positions[i + 1], mesh.Positions[i + 2]);
    }

    private static Vector3 Flat(Mesh mesh, int t) =>
        Vector3.Normalize(Vector3.Cross(At(mesh, 3 * t + 1) - At(mesh, 3 * t), At(mesh, 3 * t + 2) - At(mesh, 3 * t)));
}
