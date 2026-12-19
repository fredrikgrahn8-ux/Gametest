using Gametest.Generators;

namespace Gametest.Generators.Tests;

public class ShapeChecksTests
{
    private static Mesh Box(float x0, float x1) => Extrude.Prism([(x0, 0), (x1, 0), (x1, 0.1f), (x0, 0.1f)], 0.05f);

    [Fact]
    public void ACubeWithOneTriangleRemovedIsNotClosed()
    {
        var cube = Box(0, 0.1f);
        var holed = cube with { Indices = cube.Indices[3..] };

        Assert.True(ShapeChecks.IsClosed(cube));
        Assert.False(ShapeChecks.IsClosed(holed));
    }

    [Fact]
    public void ACubeWithOneTriangleTurnedInsideOutIsNotClosed()
    {
        var cube = Box(0, 0.1f);
        var indices = (int[])cube.Indices.Clone();
        (indices[1], indices[2]) = (indices[2], indices[1]);

        Assert.False(ShapeChecks.IsClosed(cube with { Indices = indices }));
    }

    [Fact]
    public void ACubeWithATriangleUsedTwiceIsNotClosed()
    {
        var cube = Box(0, 0.1f);

        Assert.False(ShapeChecks.IsClosed(cube with { Indices = [.. cube.Indices, .. cube.Indices[..3]] }));
    }

    [Fact]
    public void AnEmptyOrBrokenMeshIsNotClosed()
    {
        Assert.False(ShapeChecks.IsClosed(new Mesh([], [], [])));
        var cube = Box(0, 0.1f);
        Assert.False(ShapeChecks.IsClosed(cube with { Indices = cube.Indices[1..] }));
        Assert.False(ShapeChecks.IsClosed(cube with { Indices = [0, 0, 1, 1, 0, 0] }));
    }

    [Fact]
    public void ACubeTurnedInsideOutHasANegativeVolume()
    {
        var cube = Box(0, 0.1f);
        var reversed = cube.Indices.Reverse().ToArray();

        Assert.Equal(-0.001, ShapeChecks.SignedVolume(cube with { Indices = reversed }), 1e-7);
    }

    [Fact]
    public void BoxesMeetingFaceToFaceTouch()
    {
        Assert.True(ShapeChecks.Touches(Box(0, 0.1f), Box(0.1f, 0.2f), 0.0005f));
        Assert.True(ShapeChecks.Touches(Box(0.1f, 0.2f), Box(0, 0.1f), 0f));
    }

    [Fact]
    public void BoxesOneMillimetreApartDoNotTouchAtHalfAMillimetre()
    {
        Assert.False(ShapeChecks.Touches(Box(0, 0.1f), Box(0.101f, 0.2f), 0.0005f));
        Assert.False(ShapeChecks.Touches(Box(0.101f, 0.2f), Box(0, 0.1f), 0.0005f));
    }

    [Fact]
    public void BoxesApartAlongAnotherAxisDoNotTouch()
    {
        var a = Box(0, 0.1f);
        var lifted = Extrude.Prism([(0, 0.2f), (0.1f, 0.2f), (0.1f, 0.3f), (0, 0.3f)], 0.05f);

        Assert.False(ShapeChecks.Touches(a, lifted, 0.0005f));
        Assert.True(ShapeChecks.Touches(a, lifted, 0.11f));
    }

    [Fact]
    public void AnEmptyMeshHasNoExtentAndTouchesNothing()
    {
        var empty = new Mesh([], [], []);

        Assert.Throws<ArgumentException>(() => ShapeChecks.ExtentX(empty));
        Assert.False(ShapeChecks.Touches(empty, Box(0, 0.1f), 1f));
        Assert.Equal(0.0, ShapeChecks.SignedVolume(empty));
    }

    [Fact]
    public void ANullMeshIsRefused()
    {
        Assert.Throws<ArgumentNullException>(() => ShapeChecks.IsClosed(null!));
        Assert.Throws<ArgumentNullException>(() => ShapeChecks.SignedVolume(null!));
        Assert.Throws<ArgumentNullException>(() => ShapeChecks.ExtentX(null!));
        Assert.Throws<ArgumentNullException>(() => ShapeChecks.Touches(null!, Box(0, 1), 0));
        Assert.Throws<ArgumentNullException>(() => ShapeChecks.Touches(Box(0, 1), null!, 0));
    }
}
