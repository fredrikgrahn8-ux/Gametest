using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>What is read off a gait from the side.</summary>
public class FootfallsTests
{
    private const double Step = 0.01;

    // A second of two whole loops. Each foot is down for so many hundredths of every fifty, the right one a half loop after the left.
    [Theory]
    [InlineData(15, 0.10)]
    [InlineData(25, 0)]
    [InlineData(30, 0)]
    public void ItSaysHowOftenAFootFallsAndHowLongBothAreUp(int down, double air)
    {
        var read = Footfalls.Of(Foot(down, 0), Foot(down, 25), [.. Enumerable.Range(0, 100).Select(i => 0.9 + (i == 3 ? 0.04 : 0) - (i == 60 ? 0.03 : 0))], Step, 5);

        Assert.Equal(240, read.StepsAMinute, 1e-9);
        Assert.Equal(1.25, read.StepMetres, 1e-9);
        Assert.Equal(air, read.AirSeconds, 1e-9);
        Assert.Equal(0.07, read.HipsMetres, 1e-9);
    }

    [Fact]
    public void AFootHasTheGroundByItsToesAlone()
    {
        var toes = Foot(20, 0).Select((s, i) => s with { Heel = i % 50 < 5 ? s.Heel : 0.3 }).ToList();

        Assert.Equal(0.05, Footfalls.Of(toes, Foot(20, 25), [1], Step, 5).AirSeconds, 1e-9);
    }

    [Fact]
    public void WhoStandsTakesNoSteps() => Assert.Equal(default, Footfalls.Of(Foot(50, 0), Foot(50, 0), [0.9], Step, 0));

    private static List<FootSample> Foot(int down, int after) =>
        [.. Enumerable.Range(0, 100).Select(i => (i + 100 - after) % 50 < down ? new FootSample(0, 0, 0.08, 0.02) : new FootSample(0, 0, 0.3, 0.2))];
}
