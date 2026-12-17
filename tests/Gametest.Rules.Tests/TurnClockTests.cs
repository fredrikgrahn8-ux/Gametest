namespace Gametest.Rules.Tests;

public class TurnClockTests
{
    [Fact]
    public void TurnsComeFromTheClock() =>
        Assert.Equal(2u, TurnClock.TurnAt(new DateTimeOffset(2026, 1, 1, 0, 0, 0, 250, TimeSpan.Zero)));

    [Fact]
    public void TheClockStartsAtTurnZero() =>
        Assert.Equal(0u, TurnClock.TurnAt(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)));

    [Fact]
    public void AnOffsetDoesNotChangeTheTurn() =>
        Assert.Equal(
            TurnClock.TurnAt(new DateTimeOffset(2026, 12, 17, 12, 0, 0, TimeSpan.Zero)),
            TurnClock.TurnAt(new DateTimeOffset(2026, 12, 17, 13, 0, 0, TimeSpan.FromHours(1))));

    [Fact]
    public void ADayIsEightHundredAndSixtyFourThousandTurns() =>
        Assert.Equal(864_000u, TurnClock.TurnAt(new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero)));

    [Fact]
    public void BeforeTheEpochIsRefused() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => TurnClock.TurnAt(new DateTimeOffset(2025, 12, 31, 23, 59, 59, TimeSpan.Zero)));
}
