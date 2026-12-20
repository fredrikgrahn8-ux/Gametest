namespace Gametest.Rules.Tests;

public class CoarseLookTests
{
    [Theory]
    [InlineData(0, 0, -100)]
    [InlineData(9000, 100, 0)]
    [InlineData(18000, 0, 100)]
    [InlineData(-9000, -100, 0)]
    public void TheLabelStandsAHundredMetresAlongTheBearing(short bearing, float x, float z)
    {
        var (dx, dz) = CoarseLook.Offset(bearing);

        Assert.Equal(x, dx, 0.01f);
        Assert.Equal(z, dz, 0.01f);
    }
}
