namespace Gametest.Rules.Tests;

public class ShadowRouteTests
{
    [Fact]
    public void TryParseKnowsTheTwoRoutes()
    {
        Assert.Equal(ShadowRoute.Nats, Parsed(null));
        Assert.Equal(ShadowRoute.Nats, Parsed(""));
        Assert.Equal(ShadowRoute.Nats, Parsed("nats"));
        Assert.Equal(ShadowRoute.Direct, Parsed("direct"));
        Assert.False(ShadowRoutes.TryParse("Direct", out _));
        Assert.False(ShadowRoutes.TryParse("udp", out _));
        Assert.False(ShadowRoutes.TryParse(" nats", out _));
    }

    [Fact]
    public void PortOfIsFirstPortPlusTheServer()
    {
        Assert.Equal(7801, ShadowRoutes.PortOf(1));
        Assert.Equal(7802, ShadowRoutes.PortOf(2));
        Assert.Throws<ArgumentOutOfRangeException>(() => ShadowRoutes.PortOf(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => ShadowRoutes.PortOf(-1));
    }

    [Fact]
    public void PortOfStopsAtTheLastPort()
    {
        Assert.Equal(65535, ShadowRoutes.PortOf(65535 - 7800));
        Assert.Throws<ArgumentOutOfRangeException>(() => ShadowRoutes.PortOf(65536 - 7800));
    }

    private static ShadowRoute Parsed(string? value)
    {
        Assert.True(ShadowRoutes.TryParse(value, out var route), $"'{value}' should parse");
        return route;
    }
}
