using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>When a computer is done with what loading left for it, before anything is measured.</summary>
public class PeopleSettlingTests
{
    [Fact]
    public void AComputerThatIsCalmFromTheFirstStillWaitsThirtySeconds() => Assert.Equal(30, DoneAt(_ => 40, _ => 0.6), 1.0);

    [Fact]
    public void SomethingAskedForLateIsWaitedFor() =>
        // The last shader at 28 s: ten seconds must go without one.
        Assert.Equal(38, DoneAt(at => at < 28 ? 40 : 41, _ => 0.6), 1.0);

    [Fact]
    public void WhatWasAskedForMustAlsoBeFinished()
    {
        // Nothing new is asked for, but three more of the processor's cores work until 43 s.
        var done = DoneAt(_ => 40, at => at < 43 ? 3.6 : 0.6);

        Assert.InRange(done, 50, 60);
    }

    [Fact]
    public void WorkThatDiesAwayIsWaitedForUntilItIsGone() => Assert.InRange(DoneAt(_ => 40, at => 0.6 + Math.Max(0, 4 - (at * 0.08))), 50, 65);

    [Fact]
    public void AComputerThatIsNeverCalmIsNotWaitedForForEver()
    {
        Assert.Equal(90, DoneAt(at => (long)at, _ => 0.6), 1.0);
        Assert.Equal(90, DoneAt(_ => 40, at => (int)(at / 5) % 2 == 0 ? 3 : 0.5), 1.0);
    }

    // Asked twice a second.
    private static double DoneAt(Func<double, long> asked, Func<double, double> cores)
    {
        var settling = new PeopleSettling();
        var worked = 7.0;
        for (var at = 0.0; at < 200; at += 0.5)
        {
            if (settling.IsDone(at, asked(at), worked))
            {
                return at;
            }

            worked += cores(at) * 0.5;
        }

        return double.PositiveInfinity;
    }
}
