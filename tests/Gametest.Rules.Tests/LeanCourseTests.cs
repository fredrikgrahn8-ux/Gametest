using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>Whether the chest, as it is drawn, leans the right way and enough when one starts, stops, changes side or goes in a curve.</summary>
public class LeanCourseTests
{
    private static readonly TurnSample Before = new(0, 0, 0, 10, 2, 0, 0, 9, 4, 0.9, 0, default, null);

    [Theory]
    [InlineData(6.1, true)]
    [InlineData(5.9, false)]
    [InlineData(-6.1, false)]
    public void InACurveToTheRightOneLeansInward(double roll, bool holds) =>
        Assert.Equal(holds, LeanCourse.IsInward([Before, Before with { Roll = -30 }, .. Enumerable.Repeat(Before with { Roll = roll }, 60)], 60));

    [Theory]
    [InlineData(26.1, true)]
    [InlineData(25.9, false)]
    public void AtAStartOneLeansForward(double pitch, bool holds) =>
        Assert.Equal(holds, LeanCourse.IsForward([Before, Before with { Pitch = pitch }, Before with { Pitch = 12 }]));

    [Theory]
    [InlineData(3.9, true)]
    [InlineData(4.1, false)]
    public void AtAStopOneIsNearlyUpright(double pitch, bool holds) =>
        Assert.Equal(holds, LeanCourse.IsUpright([Before with { Pitch = 0 }, Before with { Pitch = pitch }, Before]));

    // How he leaned before is not asked: that picture is one of a step.
    [Theory]
    [InlineData(4.1, true)]
    [InlineData(3.9, false)]
    [InlineData(-4.1, false)]
    public void WithAToolOneLeansInwardFromUpright(double roll, bool holds) =>
        Assert.Equal(holds, LeanCourse.IsInwardWithATool([Before with { Roll = 7 }, Before with { Roll = -30 }, .. Enumerable.Repeat(Before with { Roll = roll }, 60)], 60));

    [Theory]
    [InlineData(-0.1, true)]
    [InlineData(0.1, false)]
    public void WhoGoesToTheLeftEndsThere(double roll, bool holds) =>
        Assert.Equal(holds, LeanCourse.IsToTheLeft([Before with { Roll = -30 }, .. Enumerable.Repeat(Before with { Roll = roll }, 30)], 30));

    // What could not be read has not leaned.
    [Fact]
    public void AReadingThatIsNoNumberDoesNotHold()
    {
        var samples = Enumerable.Repeat(Before with { Roll = double.NaN, Pitch = double.NaN }, 90).ToList();

        Assert.False(LeanCourse.IsInward(samples, 60) || LeanCourse.IsForward(samples) || LeanCourse.IsUpright(samples) || LeanCourse.IsToTheLeft(samples, 30) || LeanCourse.IsInwardWithATool(samples, 60));
    }
}
