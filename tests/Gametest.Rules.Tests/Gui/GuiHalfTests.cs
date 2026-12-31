using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

/// <summary>That the measurings of the interface can be done in two jobs, and that the two do what one would.</summary>
public class GuiHalfTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(1676)]
    public void TheTwoHalvesTogetherMeasureEachOnce(int measurings)
    {
        var (first, second) = (Of("1/2"), Of("2/2"));
        for (var i = 0; i < measurings; i++)
        {
            Assert.True(first.TakesNext() ^ second.TakesNext(), $"measuring {i} is done twice, or not at all");
        }

        Assert.Equal((measurings, measurings, measurings), (first.Whole, second.Whole, first.Taken + second.Taken));
        Assert.InRange(first.Taken - second.Taken, 0, 1);
    }

    [Fact]
    public void WithoutAHalfAllIsMeasured()
    {
        var all = Of(null);
        Assert.True(Enumerable.Range(0, 7).All(_ => all.TakesNext()));
        Assert.Equal((7, 7, true), (all.Taken, all.Whole, all.IsWhole));
        Assert.Null(all.Said);
    }

    // What is asked once for all windows is asked in the first job, and in the only one.
    [Fact]
    public void WhatIsAskedOnceIsAskedInTheFirst()
    {
        Assert.Equal((true, true, false), (Of(null).AsksOnce, Of("1/2").AsksOnce, Of("2/2").AsksOnce));
        Assert.False(Of("1/2").IsWhole);
    }

    // tools/gui-check.sh reads this line.
    [Fact]
    public void AHalfSaysHowManyOfAllItTook()
    {
        var second = Of("2/2");
        for (var i = 0; i < 5; i++)
        {
            second.TakesNext();
        }

        Assert.Equal("half 2/2 took 2 of 5 measurings", second.Said);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0/2")]
    [InlineData("3/2")]
    [InlineData("1/3")]
    [InlineData("half")]
    public void AnotherShareIsNone(string asked) => Assert.Throws<ArgumentException>(() => Of(asked));

    private static GuiHalf Of(string? asked) => GuiHalf.Of(asked);
}
