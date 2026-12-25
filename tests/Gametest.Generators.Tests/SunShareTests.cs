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

    /// <summary>
    /// The far haze is nowhere brighter because one stands in the shade: towards the sun its glow goes with the sun, and on the other side, where a light shines that has lost nothing, it is what it was. Reckoned as the
    /// engine does (scene_forward_clustered.glsl, fog_process): every directional light there is, whatever its mask, by its strength and the eighth power of how straight one looks towards it.
    /// </summary>
    [Theory]
    [MemberData(nameof(Shares))]
    [InlineData(1, 0)]
    [InlineData(0.5, 0.04)]
    public void TheHazeGlaresNowhereWhereverOneStands(double clouds, double hills)
    {
        const double west = 266, east = west - 180, fill = 0.35;
        for (var degrees = 0; degrees < 360; degrees += 15)
        {
            var open = Haze(SunShare.At(1.7, 1, 1), degrees);
            var shaded = Haze(SunShare.At(1.7, clouds, hills), degrees);
            Assert.InRange(shaded, 0, open + 1e-6);
            if (Towards(degrees - west) <= 0)
            {
                Assert.Equal(open, shaded, 1e-6);
            }
        }

        static double Haze(SunShare share, double looks) => Scatter * ((share.Energy * Towards(looks - west)) + (fill * Towards(looks - east)));

        static double Towards(double off) => Math.Pow(Math.Max(Math.Cos(off * Math.PI / 180), 0), 8);
    }

    // As LandLight has it with a low sun. It is given once for every hour, and by nothing that knows where one stands: that is asked of the client's own text.
    private const double Scatter = 0.32;

    [Fact]
    public void HowMuchTheHazeScattersIsTheHoursAlone()
    {
        var light = HighlandShaderTests.Client("LandLight.cs");
        Assert.Equal(2, light.Split("FogSunScatter = ").Length);
        Assert.DoesNotContain("FogSunScatter *=", light, StringComparison.Ordinal);
        Assert.DoesNotContain("FogSunScatter /=", light, StringComparison.Ordinal);
        var sky = light[light.IndexOf("private void ShowSky(", StringComparison.Ordinal)..];
        Assert.Contains("air.FogSunScatter = (0.12f + (0.2f * sky.Low * (1 - sky.Night))) * (1 - now.Overcast) * (1 - early);", sky, StringComparison.Ordinal);
        // No third light either: the engine asks every pixel about each, and that costs more than a millisecond.
        Assert.Equal(2, light.Split("new() { Name = ").Length);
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
