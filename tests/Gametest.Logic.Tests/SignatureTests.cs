namespace Gametest.Logic.Tests;

public class SignatureTests
{
    [Theory]
    [InlineData(Movement.Still, 1000)]
    [InlineData(Movement.Walking, 2500)]
    [InlineData(Movement.Running, 8000)]
    public void EachMovementHasItsRange(Movement movement, int range) =>
        Assert.Equal(range, Signature.NoticeRangeCm(movement));

    [Fact]
    public void TheCloseRangeIsTenMetres() => Assert.Equal(1000, Signature.CloseRangeCm);

    [Theory]
    [InlineData(Movement.Still)]
    [InlineData(Movement.Walking)]
    [InlineData(Movement.Running)]
    public void ExactlyAtTheRangeIsNoticed(Movement movement) =>
        Assert.True(Signature.IsNoticed(movement, Signature.NoticeRangeCm(movement)));

    [Theory]
    [InlineData(Movement.Still)]
    [InlineData(Movement.Walking)]
    [InlineData(Movement.Running)]
    public void OneCentimetrePastTheRangeIsNotNoticed(Movement movement) =>
        Assert.False(Signature.IsNoticed(movement, Signature.NoticeRangeCm(movement) + 1));

    [Theory]
    [InlineData(Movement.Still, 1000, Perception.Seen)]
    [InlineData(Movement.Walking, 1001, Perception.Heard)]
    [InlineData(Movement.Walking, 2501, Perception.NotNoticed)]
    [InlineData(Movement.Running, 6000, Perception.Heard)]
    [InlineData(Movement.Still, 6000, Perception.NotNoticed)]
    [InlineData(Movement.Still, 0, Perception.Seen)]
    public void PerceiveSeparatesSeenHeardAndNotNoticed(Movement movement, int distanceCm, Perception expected) =>
        Assert.Equal(expected, Signature.Perceive(movement, distanceCm));

    [Theory]
    [InlineData(0, Movement.Still)]
    [InlineData(49, Movement.Still)]
    [InlineData(50, Movement.Walking)]
    [InlineData(650, Movement.Walking)]
    [InlineData(651, Movement.Running)]
    [InlineData(2000, Movement.Running)]
    [InlineData(2001, Movement.Still)]
    public void MovementFollowsTheSpeed(int cmPerSecond, Movement expected) =>
        Assert.Equal(expected, Signature.MovementFromSpeed(cmPerSecond));

    [Fact]
    public void TheMaxPlausibleSpeedIsTwentyMetresPerSecond() =>
        Assert.Equal(2000, Signature.MaxPlausibleSpeedCmPerSecond);

    [Fact]
    public void ANegativeSpeedThrows() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Signature.MovementFromSpeed(-1));

    [Fact]
    public void ANegativeDistanceThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Signature.IsNoticed(Movement.Still, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Signature.Perceive(Movement.Running, -1));
    }
}
