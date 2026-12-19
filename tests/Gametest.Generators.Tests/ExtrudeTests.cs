using Gametest.Generators;

namespace Gametest.Generators.Tests;

public class ExtrudeTests
{
    private static readonly (float X, float Y)[] UnitSquare = [(0, 0), (1, 0), (1, 1), (0, 1)];

    [Fact]
    public void AUnitCubeIsClosedWithAVolumeOfOne()
    {
        var cube = Extrude.Prism(UnitSquare, 0.5f);

        Assert.True(ShapeChecks.IsClosed(cube));
        Assert.Equal(1.0, ShapeChecks.SignedVolume(cube), 1e-5);
    }

    [Fact]
    public void AClockwiseOutlineStillGivesAPositiveVolume()
    {
        var clockwise = UnitSquare.Reverse().ToArray();

        var cube = Extrude.Prism(clockwise, 0.5f);

        Assert.True(ShapeChecks.IsClosed(cube));
        Assert.Equal(1.0, ShapeChecks.SignedVolume(cube), 1e-5);
    }

    [Fact]
    public void APrismSpansTheHalfWidthOnBothSidesOfTheXyPlane()
    {
        var prism = Extrude.Prism([(0, 0), (2, 0), (2, 1), (0, 1)], 0.25f);

        var z = Enumerable.Range(0, prism.Positions.Length / 3).Select(i => prism.Positions[i * 3 + 2]).ToArray();
        Assert.Equal(-0.25f, z.Min());
        Assert.Equal(0.25f, z.Max());
        Assert.Equal((0f, 2f), ShapeChecks.ExtentX(prism));
        Assert.Equal(1.0, ShapeChecks.SignedVolume(prism), 1e-5);
    }

    [Fact]
    public void APrismsNormalsAreFlatAndOutward()
    {
        var prism = Extrude.Prism([(0, 0), (3, 0), (4, 2), (1, 2)], 0.5f);

        MeshAssert.NormalsAreUnitAndOutward(prism);
        foreach (var n in MeshAssert.Normals(prism))
        {
            // Flat: every normal is along z, or lies in the xy plane.
            Assert.True(Math.Abs(Math.Abs(n.Z) - 1f) < 1e-6f || Math.Abs(n.Z) < 1e-6f, $"normal {n} is neither a cap's nor a side's");
        }
    }

    [Fact]
    public void ACollinearPointInTheOutlineIsAllowed()
    {
        var prism = Extrude.Prism([(0, 0), (0.5f, 0), (1, 0), (1, 1), (0, 1)], 0.5f);

        Assert.True(ShapeChecks.IsClosed(prism));
        Assert.Equal(1.0, ShapeChecks.SignedVolume(prism), 1e-5);
    }

    [Fact]
    public void AConcaveOutlineIsRefused()
    {
        Assert.Throws<ArgumentException>(() => Extrude.Prism([(0, 0), (2, 0), (1, 0.5f), (2, 2), (0, 2)], 0.5f));
    }

    [Fact]
    public void TooFewPointsOrNoWidthIsRefused()
    {
        Assert.Throws<ArgumentException>(() => Extrude.Prism([(0, 0), (1, 0)], 0.5f));
        Assert.Throws<ArgumentException>(() => Extrude.Prism([(0, 0), (1, 0), (2, 0)], 0.5f));
        Assert.Throws<ArgumentOutOfRangeException>(() => Extrude.Prism(UnitSquare, 0f));
        Assert.Throws<ArgumentNullException>(() => Extrude.Prism(null!, 0.5f));
    }
}
