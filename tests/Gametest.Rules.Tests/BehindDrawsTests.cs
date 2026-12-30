namespace Gametest.Rules.Tests;

public class BehindDrawsTests
{
    private const double Step = 1 / 60.0;

    [Fact]
    public void TheWindowInFrontDrawsAsAlways()
    {
        var draws = new BehindDraws();
        draws.Hear(0);

        Assert.All(Run(draws, isInFront: true, isAllThere: true), t => Assert.Equal(DrawTurn.AsAlways, t));
    }

    [Fact]
    public void WithNeitherInFrontAllIsDrawnAsAlways() =>
        Assert.All(Run(new BehindDraws(), isInFront: false, isAllThere: true), t => Assert.Equal(DrawTurn.AsAlways, t));

    // The one behind is looked at then as much as the one in front, and a flash is over in less than the time between two of its pictures.
    [Fact]
    public void WhileTheOtherWindowIsHeardBothDrawAsAlways()
    {
        var draws = new BehindDraws();
        draws.Hear(0);
        Assert.Equal(DrawTurn.Not, draws.Look(false, true, Step, 20));

        Assert.All(Enumerable.Range(2, 60), i => Assert.Equal(DrawTurn.AsAlways, draws.Look(false, true, Step, i * 16, bothDraw: true)));
        Assert.Equal(0, draws.Since);
        Assert.Equal(DrawTurn.Not, draws.Look(false, true, Step, 1_000));
    }

    [Fact]
    public void WhileItLoadsAllIsDrawnAsAlways()
    {
        var draws = new BehindDraws();
        draws.Hear(0);

        Assert.All(Run(draws, isInFront: false, isAllThere: false), t => Assert.Equal(DrawTurn.AsAlways, t));
    }

    [Fact]
    public void TheWindowBehindDrawsTenASecondEvenly()
    {
        var draws = new BehindDraws();
        draws.Hear(0);

        var turns = Run(draws, isInFront: false, isAllThere: true);

        Assert.DoesNotContain(DrawTurn.AsAlways, turns);
        Assert.Equal(10, turns.Count(t => t == DrawTurn.Now));
        int[] drawn = [-1, .. Enumerable.Range(0, turns.Count).Where(i => turns[i] == DrawTurn.Now)];
        Assert.All(drawn.Zip(drawn.Skip(1), (one, next) => (next - one) * Step), between => Assert.Equal(0.1, between, 6));
    }

    [Fact]
    public void StepsALittleShorterThanTheyShouldBeAreStillSixToAPicture()
    {
        var draws = new BehindDraws();
        draws.Hear(0);

        Assert.All(Enumerable.Range(1, 5), i => Assert.Equal(DrawTurn.Not, draws.Look(false, true, Step - 0.0005, i * 16)));
        Assert.Equal(DrawTurn.Now, draws.Look(false, true, Step - 0.0005, 96));
    }

    [Fact]
    public void WhatComesAsOneWalksDoesNotMakeItDrawAsAlwaysAgain()
    {
        var draws = new BehindDraws();
        draws.Hear(0);
        Assert.Equal(DrawTurn.Not, draws.Look(false, true, Step, 20));

        Assert.Equal(DrawTurn.Not, draws.Look(false, false, Step, 40));
    }

    [Fact]
    public void StepsThatAreLongerThanTheTimeBetweenEachDrawOne()
    {
        var draws = new BehindDraws();
        draws.Hear(0);

        Assert.Equal(DrawTurn.Now, draws.Look(false, true, 0.1, 100));
        draws.Drew();
        Assert.Equal(DrawTurn.Now, draws.Look(false, true, 0.1, 200));
    }

    [Fact]
    public void APictureThatCouldNotBeDrawnIsStillDueAtTheNextStep()
    {
        var draws = new BehindDraws();
        draws.Hear(0);

        Assert.Equal(DrawTurn.Now, draws.Look(false, true, 0.11, 110));
        Assert.Equal(DrawTurn.Now, draws.Look(false, true, 0.01, 120));
        Assert.Equal(0.12, draws.Since, 6);
        draws.Drew();
        Assert.Equal(0, draws.Since);
        Assert.Equal(DrawTurn.Not, draws.Look(false, true, 0.01, 130));
    }

    [Fact]
    public void WhatMovesByItselfDoesNotLeapWhenNoneCouldBeDrawnForLong()
    {
        var draws = new BehindDraws();
        for (var i = 0; i < 1_000; i++)
        {
            draws.Hear(i * 100);
            Assert.Equal(DrawTurn.Now, draws.Look(false, true, 0.1, i * 100));
        }

        Assert.Equal(BehindDraws.LongestSeconds, draws.Since);
    }

    [Fact]
    public void ItDrawsAsAlwaysInTheVeryStepThatItComesToTheFront()
    {
        var draws = new BehindDraws();
        draws.Hear(0);
        Assert.Equal(DrawTurn.Not, draws.Look(false, true, Step, 20));

        Assert.Equal(DrawTurn.AsAlways, draws.Look(true, true, Step, 40));

        // And what the other said before does not hold when this one is left for a third program.
        Assert.Equal(DrawTurn.AsAlways, draws.Look(false, true, Step, 60));
    }

    [Fact]
    public void WhatTheOtherSaidHoldsForTwoSeconds()
    {
        var draws = new BehindDraws();
        draws.Hear(1_000);

        Assert.Equal(DrawTurn.Not, draws.Look(false, true, Step, 2_999));
        Assert.Equal(DrawTurn.AsAlways, draws.Look(false, true, Step, 3_000));
        draws.Hear(3_010);
        Assert.Equal(DrawTurn.Not, draws.Look(false, true, Step, 3_020));
    }

    [Fact]
    public void TheWindowInFrontSaysSoAtOnceAndThenTwiceASecond()
    {
        var draws = new BehindDraws();

        Assert.False(draws.Says(false, 0));
        Assert.True(draws.Says(true, 10));
        Assert.False(draws.Says(true, 509));
        Assert.True(draws.Says(true, 510));
        Assert.False(draws.Says(false, 520));
        Assert.True(draws.Says(true, 530));
    }

    [Fact]
    public void ThreeWordsMayBeLostBeforeItIsTakenThatNeitherIsInFront() =>
        Assert.True(BehindDraws.HoldsMs > 3 * BehindDraws.SaysEveryMs);

    [Theory]
    [InlineData(0, 60)]
    [InlineData(144, 60)]
    [InlineData(60, 60)]
    [InlineData(30, 30)]
    public void ItsStepsAreHeldToSixtyAndNeverRaised(int before, int expected) => Assert.Equal(expected, BehindDraws.Steps(before));

    // One second in steps of a sixtieth.
    private static List<DrawTurn> Run(BehindDraws draws, bool isInFront, bool isAllThere)
    {
        var turns = new List<DrawTurn>();
        for (var i = 1; i <= 60; i++)
        {
            turns.Add(draws.Look(isInFront, isAllThere, Step, i * 1_000 / 60));
            if (turns[^1] == DrawTurn.Now)
            {
                draws.Drew();
            }
        }

        return turns;
    }
}
