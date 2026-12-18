using Gametest.Generators;

namespace Gametest.Generators.Tests;

public class LatheTests
{
    [Fact]
    public void AConeIsClosedWithTheVolumeOfACone()
    {
        const float r = 0.02f;
        const float h = 0.1f;

        var cone = Lathe.Turn([(0, r), (h, 0)], 64);

        Assert.True(ShapeChecks.IsClosed(cone));
        var expected = Math.PI * r * r * h / 3;
        Assert.InRange(ShapeChecks.SignedVolume(cone), expected * 0.99, expected * 1.01);
    }

    [Fact]
    public void AConePointingBackIsClosedWithTheSameVolume()
    {
        const float r = 0.02f;
        const float h = 0.1f;

        var cone = Lathe.Turn([(0, 0), (h, r)], 64);

        Assert.True(ShapeChecks.IsClosed(cone));
        var expected = Math.PI * r * r * h / 3;
        Assert.InRange(ShapeChecks.SignedVolume(cone), expected * 0.99, expected * 1.01);
    }

    [Fact]
    public void ATubeWithABoreIsClosedWithTheVolumeOfItsWall()
    {
        const float outer = 0.0105f;
        const float bore = 0.0042f;
        const float length = 0.36f;

        var tube = Lathe.Turn([(0, outer), (length, outer)], 16, bore);

        Assert.True(ShapeChecks.IsClosed(tube));
        var expected = Math.PI * (outer * outer - bore * bore) * length;
        // 16 segments: the polygon's area is (16 / 2 pi) sin(2 pi / 16) = 0.9745 of the circle's, so the check is
        // made at 64 segments, and the barrel's 16 only checked for closure.
        var fine = Lathe.Turn([(0, outer), (length, outer)], 64, bore);
        Assert.True(ShapeChecks.IsClosed(fine));
        Assert.InRange(ShapeChecks.SignedVolume(fine), expected * 0.99, expected * 1.01);
        Assert.True(ShapeChecks.SignedVolume(tube) > 0);
    }

    [Fact]
    public void ACylinderHasFlatCapsAndItsExtentAlongX()
    {
        var cylinder = Lathe.Turn([(0.1f, 0.015f), (0.2f, 0.015f)], 32);

        Assert.True(ShapeChecks.IsClosed(cylinder));
        Assert.Equal((0.1f, 0.2f), ShapeChecks.ExtentX(cylinder));
        MeshAssert.NormalsAreUnitAndOutward(cylinder);
    }

    [Fact]
    public void AProfileGivenBackToFrontTurnsToTheSameSolid()
    {
        var forward = Lathe.Turn([(0, 0.01f), (0.05f, 0.02f), (0.1f, 0.01f)], 48);
        var backward = Lathe.Turn([(0.1f, 0.01f), (0.05f, 0.02f), (0, 0.01f)], 48);

        Assert.True(ShapeChecks.IsClosed(backward));
        Assert.Equal(ShapeChecks.SignedVolume(forward), ShapeChecks.SignedVolume(backward), 1e-9);
        Assert.True(ShapeChecks.SignedVolume(backward) > 0);
        MeshAssert.NormalsAreUnitAndOutward(backward);
    }

    [Fact]
    public void ATurnedSurfacesNormalsAreSmoothNotFlat()
    {
        var cylinder = Lathe.Turn([(0, 0.015f), (0.1f, 0.015f)], 16);

        // On the side, a vertex's normal points from the axis straight through the vertex.
        for (var i = 0; i < cylinder.Positions.Length / 3; i++)
        {
            var nx = cylinder.Normals[i * 3];
            if (Math.Abs(nx) > 0.5f)
            {
                continue; // a cap's vertex
            }

            var y = cylinder.Positions[i * 3 + 1];
            var z = cylinder.Positions[i * 3 + 2];
            var len = MathF.Sqrt(y * y + z * z);
            Assert.Equal(y / len, cylinder.Normals[i * 3 + 1], 1e-5);
            Assert.Equal(z / len, cylinder.Normals[i * 3 + 2], 1e-5);
        }
    }

    [Fact]
    public void AZeroRadiusEndMakesNoZeroAreaTriangles()
    {
        var cone = Lathe.Turn([(0, 0.02f), (0.05f, 0.02f), (0.1f, 0)], 24);

        Assert.True(ShapeChecks.IsClosed(cone));
        Assert.Equal(0, MeshAssert.ZeroAreaTriangles(cone));
    }

    [Fact]
    public void ABadProfileIsRefused()
    {
        Assert.Throws<ArgumentNullException>(() => Lathe.Turn(null!, 16));
        Assert.Throws<ArgumentException>(() => Lathe.Turn([(0, 0.01f)], 16));
        Assert.Throws<ArgumentOutOfRangeException>(() => Lathe.Turn([(0, 0.01f), (1, 0.01f)], 2));
        Assert.Throws<ArgumentException>(() => Lathe.Turn([(0, 0.01f), (1, -0.01f)], 16));
        Assert.Throws<ArgumentException>(() => Lathe.Turn([(0, 0.01f), (0.5f, 0), (1, 0.01f)], 16));
        Assert.Throws<ArgumentException>(() => Lathe.Turn([(0, 0), (1, 0)], 16));
    }

    [Fact]
    public void ABoreThatDoesNotFitIsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Lathe.Turn([(0, 0.01f), (1, 0.01f)], 16, 0f));
        Assert.Throws<ArgumentException>(() => Lathe.Turn([(0, 0.01f), (1, 0.01f)], 16, 0.01f));
        Assert.Throws<ArgumentException>(() => Lathe.Turn([(0, 0), (1, 0.01f)], 16, 0.005f));
    }
}
