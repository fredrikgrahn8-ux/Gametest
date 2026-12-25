namespace Gametest.Generators.Tests;

/// <summary>The sun is weakened for everything at once, and what knows its own shade gets that again: so the land has the light it always had, and people have the land's.</summary>
public class SunShareTests
{
    public static TheoryData<double, double> Shares => new() { { 1, 1 }, { 0.5, 1 }, { 1, 0.4 }, { 0.6, 0.3 }, { 0.8, 0.07 } };

    [Theory]
    [MemberData(nameof(Shares))]
    public void WhoHasNoMapOfTheHillsHasWhatHillsAndCloudsLeave(double clouds, double hills) =>
        Assert.Equal(1.7 * clouds * hills, SunShare.At(1.7, clouds, hills).Energy, 1e-6);

    /// <summary>A point of the ground that sees so much of the sun by its own maps is as light as if the sun had never been weakened, whatever stands in the sun's way where one looks.</summary>
    [Theory]
    [MemberData(nameof(Shares))]
    [InlineData(0.7, 0.02)]
    [InlineData(1, 0)]
    [InlineData(0.5, 0)]
    public void TheLandHasItsOwnLightAgain(double clouds, double hills)
    {
        var share = SunShare.At(1.7, clouds, hills);
        foreach (var seen in new[] { 1.0, 0.35, 0.0 })
        {
            Assert.Equal(1.7 * seen, share.Energy * seen / Told(share, "sun_here"), 1e-5);
        }
    }

    /// <summary>The grass knows the hills alone; what the clouds take is the sun's own to lose, and it is near the camera.</summary>
    [Theory]
    [MemberData(nameof(Shares))]
    public void TheGrassHasTheCloudsShadowOnce(double clouds, double hills)
    {
        var share = SunShare.At(1.7, clouds, hills);
        Assert.Equal(1.7 * clouds * 0.35, share.Energy * 0.35 / Told(share, "hills_here"), clouds * hills < SunShare.Least ? 0.02 : 1e-5);
    }

    /// <summary>The far haze's glow is not put out when one steps into the shade.</summary>
    [Theory]
    [MemberData(nameof(Shares))]
    [InlineData(1, 0)]
    [InlineData(0.5, 0.04)]
    public void TheHazeGlowsAsMuchWhereverOneStands(double clouds, double hills)
    {
        var share = SunShare.At(1.7, clouds, hills);
        Assert.Equal(1.7 * 0.32, share.Energy * share.Scatters(0.32f), 1e-5);
        Assert.InRange(share.Scatters(0.32f), 0.3199, 6.4001);
    }

    [Fact]
    public void TheShadersHaveWhatTheyAreTold()
    {
        var shader = HighlandShaderTests.Shader("highland.gdshaderinc");
        var told = SunShare.At(1, 0.5, 0.5).Told;
        Assert.Equal(["sun_here", "hills_here"], told.Select(t => t.Name));
        Assert.All(told, t => Assert.Contains($"uniform float {t.Name} = 1.0;", shader, StringComparison.Ordinal));
        Assert.All(SunShare.At(1, 0, 0).Told, t => Assert.Equal(SunShare.Least, t.Value, 1e-6));
    }

    private static float Told(SunShare share, string name) => share.Told.Single(t => t.Name == name).Value;
}
