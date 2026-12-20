namespace Gametest.Rules.Tests;

public class WeatherLookTests
{
    private const double Tolerance = 1e-9;

    [Fact]
    public void ClearIsExactlyTheScene()
    {
        var look = WeatherLook.Of(0);

        Assert.InRange(look.FogDensity, 0.0002f - Tolerance, 0.0002f + Tolerance);
        Assert.InRange(look.LightScale, 1f - Tolerance, 1f + Tolerance);
        Assert.False(look.Rain);
    }

    [Fact]
    public void FogThickensTheFogAndDimsTheLight()
    {
        var look = WeatherLook.Of(1);

        Assert.InRange(look.FogDensity, 0.02f - Tolerance, 0.02f + Tolerance);
        Assert.InRange(look.LightScale, 0.8f - Tolerance, 0.8f + Tolerance);
        Assert.False(look.Rain);
    }

    [Fact]
    public void RainDarkensTheLightAndFalls()
    {
        var look = WeatherLook.Of(2);

        Assert.InRange(look.FogDensity, 0.002f - Tolerance, 0.002f + Tolerance);
        Assert.InRange(look.LightScale, 0.6f - Tolerance, 0.6f + Tolerance);
        Assert.True(look.Rain);
    }

    [Theory]
    [InlineData((byte)3)]
    [InlineData((byte)255)]
    public void AnUnknownWeatherIsDrawnAsClear(byte weather)
    {
        var clear = WeatherLook.Of(0);
        var look = WeatherLook.Of(weather);

        Assert.InRange(look.FogDensity, clear.FogDensity - Tolerance, clear.FogDensity + Tolerance);
        Assert.InRange(look.LightScale, clear.LightScale - Tolerance, clear.LightScale + Tolerance);
        Assert.Equal(clear.Rain, look.Rain);
    }
}
