using Gametest.Generators;

namespace Gametest.Generators.Tests;

public class ProfilesTests
{
    [Fact]
    public void ARadiusOfZeroGivesTheFourCorners()
    {
        Assert.Equal([(2f, 1f), (-2f, 1f), (-2f, -1f), (2f, -1f)], Profiles.RoundedRectangle(4, 2, 0, 3));
    }

    [Fact]
    public void ARoundedRectangleKeepsItsWidthHeightAndCentre()
    {
        var outline = Profiles.RoundedRectangle(0.04f, 0.06f, 0.01f, 4);

        Assert.Equal(20, outline.Length);
        Assert.Equal(0.02f, outline.Max(p => p.U), 1e-7f);
        Assert.Equal(-0.02f, outline.Min(p => p.U), 1e-7f);
        Assert.Equal(0.03f, outline.Max(p => p.V), 1e-7f);
        Assert.Equal(-0.03f, outline.Min(p => p.V), 1e-7f);
    }

    [Fact]
    public void ACornersPointsLieOnItsArc()
    {
        var corner = Profiles.RoundedRectangle(4, 6, 1, 4).Where(p => p.U > 0 && p.V > 0).ToArray();

        Assert.Equal(5, corner.Length);
        foreach (var (u, v) in corner)
        {
            Assert.Equal(1.0, Math.Sqrt((u - 1.0) * (u - 1.0) + (v - 2.0) * (v - 2.0)), 1e-5);
        }
    }

    [Theory]
    [InlineData(4f, 6f, 1f, 24 - (4 - 3.14159) * 1)]
    [InlineData(4f, 6f, 2f, 24 - (4 - 3.14159) * 4)]
    [InlineData(6f, 4f, 2f, 24 - (4 - 3.14159) * 4)]
    [InlineData(4f, 4f, 2f, 3.14159 * 4)]
    public void ARoundedRectangleRunsCounterClockwiseWithItsWholeArea(float width, float height, float radius, double area)
    {
        Assert.Equal(area, Area(Profiles.RoundedRectangle(width, height, radius, 64)), 0.01);
    }

    [Theory]
    [InlineData(4f, 6f, 2f, 14)]
    [InlineData(6f, 4f, 2f, 14)]
    [InlineData(4f, 4f, 2f, 12)]
    [InlineData(0.04f, 0.06f, 0.019999f, 14)]
    public void WhereTwoCornersMeetTheirPointIsGivenOnce(float width, float height, float radius, int count)
    {
        var outline = Profiles.RoundedRectangle(width, height, radius, 3);

        Assert.Equal(count, outline.Length);
        for (var i = 0; i < count; i++)
        {
            var (a, b) = (outline[i], outline[(i + 1) % count]);
            Assert.True(Math.Abs(a.U - b.U) + Math.Abs(a.V - b.V) > 1e-3f, $"{a} is given twice");
        }
    }

    [Theory]
    [InlineData(4f, 2f, 1.01f, 3)]
    [InlineData(4f, 2f, -0.1f, 3)]
    [InlineData(4f, 2f, float.NaN, 3)]
    [InlineData(0f, 2f, 0f, 3)]
    [InlineData(4f, float.NaN, 0f, 3)]
    [InlineData(4f, float.PositiveInfinity, 0f, 3)]
    [InlineData(4f, 2f, 0.5f, 0)]
    public void ARoundedRectangleThatCannotBeIsRefused(float width, float height, float radius, int segments)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Profiles.RoundedRectangle(width, height, radius, segments));
    }

    [Fact]
    public void AnEllipseRunsCounterClockwiseWithItsWholeArea()
    {
        var outline = Profiles.Ellipse(4, 6, 256);

        Assert.Equal(256, outline.Length);
        Assert.Equal((2f, 0f), outline[0]);
        Assert.Equal(Math.PI * 6, Area(outline), 0.01);
    }

    [Theory]
    [InlineData(0f, 2f, 8)]
    [InlineData(2f, -1f, 8)]
    [InlineData(2f, 2f, 2)]
    public void AnEllipseThatCannotBeIsRefused(float width, float height, int segments)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Profiles.Ellipse(width, height, segments));
    }

    private static double Area((float U, float V)[] outline) =>
        outline.Zip(outline.Skip(1).Append(outline[0])).Sum(e => (double)e.First.U * e.Second.V - (double)e.Second.U * e.First.V) / 2;
}
