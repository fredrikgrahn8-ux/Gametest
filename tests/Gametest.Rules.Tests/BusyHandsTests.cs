using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// Whether the own hands are free to fire, as the window asks it.
public class BusyHandsTests
{
    private static JobNow Job(bool byItself) => new(1, 40, Working: true, Pause: 0) { Safely = byItself };

    [Theory]
    [InlineData(false, null, false, false)]
    [InlineData(false, false, false, false)]
    [InlineData(true, null, false, true)]
    [InlineData(true, false, false, true)]
    [InlineData(false, true, false, true)]
    [InlineData(false, null, true, true)]
    [InlineData(true, true, true, true)]
    public void WhatKeepsTheHands(bool holds, bool? byItself, bool open, bool busy) =>
        Assert.Equal(busy, BusyHands.Are(holds, byItself is { } runs ? Job(runs) : null, Silo.XCm - Silo.ReachCm, Silo.ZCm, open));

    // The card says to step closer there. What is open beside the bag, and a run by itself, are the server's to end when one goes away.
    [Fact]
    public void HeldOutOfReachIsNoWork()
    {
        const int beyond = Silo.XCm - Silo.ReachCm - 1;
        Assert.False(BusyHands.Are(true, Job(false), beyond, Silo.ZCm, false));
        Assert.True(BusyHands.Are(true, Job(true), beyond, Silo.ZCm, false));
        Assert.True(BusyHands.Are(true, null, beyond, Silo.ZCm, true));
    }
}
