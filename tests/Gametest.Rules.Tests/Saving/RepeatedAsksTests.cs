using Gametest.Rules.Saving;

namespace Gametest.Rules.Tests.Saving;

public class RepeatedAsksTests
{
    private readonly RepeatedAsks asks = new(10);

    [Fact]
    public void ItIsDueAtOnceAndEveryTenthTurnUntilItIsAnswered()
    {
        Assert.False(asks.Any);
        Assert.Empty(asks.Due(99));

        asks.Want(7);

        Assert.True(asks.Any);
        Assert.Equal([7], asks.Due(100));
        Assert.Empty(asks.Due(100));
        Assert.Empty(asks.Due(109));
        Assert.Equal([7], asks.Due(110));
        Assert.Empty(asks.Due(119));
        Assert.Equal([7], asks.Due(121));

        Assert.True(asks.Answered(7));
        Assert.False(asks.Any);
        Assert.Empty(asks.Due(200));
    }

    [Fact]
    public void AnAnswerThatComesTwiceIsWaitedForOnce()
    {
        asks.Want(7);
        asks.Want(8);
        asks.Due(100);

        Assert.True(asks.Answered(7));
        Assert.False(asks.Answered(7));
        Assert.False(asks.Answered(9));
        Assert.Equal([8], asks.Due(110));
    }

    // It left and came again: what was asked for its first time here says nothing of its second.
    [Fact]
    public void AnAnswerAskedForBeforeItWasWantedAgainIsPassedOver()
    {
        asks.Want(7);
        asks.Due(100);
        asks.Forget(7);
        Assert.False(asks.Answered(7, 100));

        asks.Want(7);
        Assert.False(asks.Answered(7, 100));
        Assert.Equal([7], asks.Due(104));
        Assert.False(asks.Answered(7, 100));
        Assert.Equal([7], asks.Due(114));

        // The first of the two that count comes late, and does as well as the second.
        Assert.True(asks.Answered(7, 104));
        Assert.False(asks.Answered(7, 114));
    }

    // Whoever waits for long says so, once each time.
    [Fact]
    public void WhatHasBeenWaitedForLongIsToldOnce()
    {
        asks.Want(7);
        Assert.Empty(asks.Late(500, 50));
        asks.Due(100);
        asks.Want(8);
        asks.Due(120);

        Assert.Empty(asks.Late(149, 50));
        Assert.Equal([7], asks.Late(150, 50));
        Assert.Empty(asks.Late(151, 50));
        Assert.Equal([8], asks.Late(170, 50));

        asks.Want(7);
        asks.Due(200);
        Assert.Equal([7], asks.Late(250, 50));
    }
}
