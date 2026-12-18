using Gametest.Logic;
using Xunit;

namespace Gametest.Logic.Tests;

public class LockTests
{
    [Theory]
    [InlineData(Movement.Still, 5)]
    [InlineData(Movement.Walking, 10)]
    [InlineData(Movement.Running, 25)]
    public void RatePerTurnByMovement(Movement target, int expected) =>
        Assert.Equal(expected, Lock.RatePerTurn(target));

    [Fact]
    public void RatePerTurnRefusesUnknownMovement() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Lock.RatePerTurn((Movement)99));

    [Theory]
    [InlineData(Movement.Still, 0, 1000)]
    [InlineData(Movement.Still, 3000, 1000)]
    [InlineData(Movement.Still, 3001, 400)]
    [InlineData(Movement.Still, 10000, 400)]
    [InlineData(Movement.Walking, 3000, 1000)]
    [InlineData(Movement.Walking, 3001, 700)]
    [InlineData(Movement.Walking, 10000, 700)]
    [InlineData(Movement.Running, 3000, 1000)]
    [InlineData(Movement.Running, 3001, 1000)]
    [InlineData(Movement.Running, 10000, 1000)]
    public void CeilingByMovementAndDistance(Movement target, int distanceCm, int expected) =>
        Assert.Equal(expected, Lock.Ceiling(target, distanceCm));

    [Fact]
    public void CeilingRefusesNegativeDistance() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Lock.Ceiling(Movement.Still, -1));

    [Theory]
    [InlineData(0, Movement.Still, 100, 5)]
    [InlineData(0, Movement.Walking, 100, 10)]
    [InlineData(0, Movement.Running, 100, 25)]
    [InlineData(500, Movement.Running, 100, 525)]
    [InlineData(990, Movement.Running, 100, 1000)]
    [InlineData(975, Movement.Running, 100, 1000)]
    [InlineData(1000, Movement.Running, 100, 1000)]
    [InlineData(395, Movement.Still, 5000, 400)]
    [InlineData(396, Movement.Still, 5000, 400)]
    [InlineData(400, Movement.Still, 5000, 400)]
    [InlineData(690, Movement.Walking, 5000, 700)]
    [InlineData(695, Movement.Walking, 5000, 700)]
    [InlineData(1000, Movement.Still, 5000, 995)]
    [InlineData(1000, Movement.Walking, 5000, 990)]
    [InlineData(1000, Movement.Running, 5000, 1000)]
    [InlineData(402, Movement.Still, 5000, 400)]
    [InlineData(403, Movement.Still, 5000, 400)]
    [InlineData(702, Movement.Walking, 5000, 700)]
    [InlineData(2, Movement.Still, 100, 7)]
    public void StepMovesTowardTheCeilingAndStopsAtIt(int quality, Movement target, int distanceCm, int expected) =>
        Assert.Equal(expected, Lock.Step(quality, target, distanceCm));

    [Fact]
    public void StepDownFromFullToTheStillCeilingAtSixtyMetres()
    {
        var quality = Lock.Full;
        var turns = 0;
        while (quality > 400)
        {
            var next = Lock.Step(quality, Movement.Still, 6000);
            Assert.Equal(quality - 5, next);
            quality = next;
            turns++;
        }

        Assert.Equal(120, turns);
        Assert.Equal(400, quality);
        Assert.Equal(400, Lock.Step(quality, Movement.Still, 6000));
    }

    [Fact]
    public void StepUpFromZeroTakesTwoHundredTurnsForAStillTarget()
    {
        var quality = 0;
        for (var i = 0; i < 200; i++)
        {
            quality = Lock.Step(quality, Movement.Still, 100);
        }

        Assert.Equal(Lock.Full, quality);
        Assert.Equal(Lock.Full, Lock.Step(quality, Movement.Still, 100));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(1001, 0)]
    [InlineData(0, -1)]
    public void StepRefusesOutOfRangeInput(int quality, int distanceCm) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Lock.Step(quality, Movement.Still, distanceCm));

    [Theory]
    [InlineData(0, true)]
    [InlineData(10000, true)]
    [InlineData(10001, false)]
    public void InMarkRangeBoundary(int distanceCm, bool expected) =>
        Assert.Equal(expected, Lock.InMarkRange(distanceCm));

    [Fact]
    public void InMarkRangeRefusesNegativeDistance() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Lock.InMarkRange(-1));

    [Fact]
    public void ConstantsMatchTheRule()
    {
        Assert.Equal(1000, Lock.Full);
        Assert.Equal(10000, Lock.MarkRangeCm);
        Assert.Equal(3000, Lock.CloseRangeCm);
    }
}
