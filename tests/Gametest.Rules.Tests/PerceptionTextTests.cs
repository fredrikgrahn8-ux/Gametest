using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class PerceptionTextTests
{
    private static Other At(int id, byte place) => new(id, new State(0, 0, 0), 0, place);

    [Theory]
    [InlineData(Perception.NotNoticed, 2, "Player 2 does not notice you")]
    [InlineData(Perception.Heard, 2, "Player 2 hears you")]
    [InlineData(Perception.Seen, 2, "Player 2 sees you")]
    [InlineData(Perception.Heard, 1, "Player 1 hears you")]
    public void TheLineNamesThePlaceAndThePerception(Perception noticesYou, byte place, string expected) =>
        Assert.Equal(expected, PerceptionText.PerceptionLine((byte)noticesYou, place));

    [Theory]
    [InlineData(Perception.NotNoticed)]
    [InlineData(Perception.Heard)]
    [InlineData(Perception.Seen)]
    public void AnUnknownPlaceHasNoLine(Perception noticesYou) =>
        Assert.Equal("", PerceptionText.PerceptionLine((byte)noticesYou, 0));

    [Fact]
    public void AnUnknownPerceptionHasNoLine() =>
        Assert.Equal("", PerceptionText.PerceptionLine(3, 2));

    [Fact]
    public void NoOthersHaveNoLine() =>
        Assert.Equal("", PerceptionText.Line(new Dictionary<int, Perception>(), []));

    [Fact]
    public void TheOneOtherIsShownWithWhatIsShownForIt() =>
        Assert.Equal(
            "Player 2 hears you",
            PerceptionText.Line(new Dictionary<int, Perception> { [7] = Perception.Heard }, [At(7, 2)]));

    [Fact]
    public void TheOtherThatNoticesMostIsShown() =>
        Assert.Equal(
            "Player 3 sees you",
            PerceptionText.Line(
                new Dictionary<int, Perception> { [7] = Perception.Heard, [8] = Perception.Seen, [9] = Perception.NotNoticed },
                [At(7, 2), At(8, 3), At(9, 1)]));

    [Fact]
    public void ATieGoesToTheLowestPlace() =>
        Assert.Equal(
            "Player 2 hears you",
            PerceptionText.Line(
                new Dictionary<int, Perception> { [7] = Perception.Heard, [8] = Perception.Heard },
                [At(7, 4), At(8, 2)]));

    [Fact]
    public void AnOtherWithAnUnknownPlaceGivesWayToOneWithAPlace() =>
        Assert.Equal(
            "Player 3 does not notice you",
            PerceptionText.Line(
                new Dictionary<int, Perception> { [7] = Perception.Seen, [8] = Perception.NotNoticed },
                [At(7, 0), At(8, 3)]));

    [Fact]
    public void AnOtherWithNothingShownIsLeftOut() =>
        Assert.Equal(
            "Player 4 does not notice you",
            PerceptionText.Line(
                new Dictionary<int, Perception> { [8] = Perception.NotNoticed },
                [At(7, 2), At(8, 4)]));

    [Fact]
    public void OnlyOthersWithAnUnknownPlaceHaveNoLine() =>
        Assert.Equal(
            "",
            PerceptionText.Line(new Dictionary<int, Perception> { [7] = Perception.Seen }, [At(7, 0)]));

    [Theory]
    [InlineData(37, 2, 100, "Lock on Player 2: 37 % · suit 100")]
    [InlineData(0, 2, 100, "Lock on Player 2: 0 % · suit 100")]
    [InlineData(100, 1, 60, "Lock on Player 1: 100 % · suit 60")]
    [InlineData(100, 2, 0, "Lock on Player 2: 100 % · suit 0")]
    public void TheLockLineNamesThePlaceThePercentAndTheSuit(byte yourLock, byte place, byte suit, string expected) =>
        Assert.Equal(expected, PerceptionText.LockLine(yourLock, place, suit));

    [Fact]
    public void AnUnknownPlaceHasNoLockLine() =>
        Assert.Equal("", PerceptionText.LockLine(37, 0, 60));

    [Theory]
    [InlineData(100, 0, "Suit 100")]
    [InlineData(60, 0, "Suit 60")]
    [InlineData(0, 0, "Suit 0")]
    [InlineData(0, 1, "Suit 0 · damaged")]
    [InlineData(0, 2, "Suit 0 · downed")]
    [InlineData(20, 1, "Suit 20 · damaged")]
    public void TheSuitLineNamesTheSuitAndABodyThatIsNotHealthy(byte suit, byte body, string expected) =>
        Assert.Equal(expected, PerceptionText.SuitLine(suit, body));

    [Fact]
    public void AnUnknownBodyShowsOnlyTheSuit() =>
        Assert.Equal("Suit 40", PerceptionText.SuitLine(40, 3));

    [Theory]
    [InlineData(40, "Hit: -40")]
    [InlineData(16, "Hit: -16")]
    [InlineData(1, "Hit: -1")]
    public void TheHitLineNamesTheDamage(byte damage, string expected) =>
        Assert.Equal(expected, PerceptionText.HitLine(damage));

    [Fact]
    public void NoDamageHasNoHitLine() =>
        Assert.Equal("", PerceptionText.HitLine(0));

    private static Other Warns(int id, byte place, byte warnPercent, int xCm, int zCm) =>
        new(id, new State(xCm, zCm, 0), Place: place, WarnPercent: warnPercent);

    [Theory]
    [InlineData(50, 0, 0)]
    [InlineData(100, 6000, -300)]
    [InlineData(73, -12, 99999)]
    public void ASimpleHelmetSaysOnlyThatSomeoneIsLocking(byte warnPercent, int dxCm, int dzCm) =>
        Assert.Equal("Someone is locking you", PerceptionText.WarningLine(0, warnPercent, dxCm, dzCm));

    [Theory]
    [InlineData(-6000, 0, 34, "Locked from the west, 60 m, 34 %")]
    [InlineData(6000, 0, 30, "Locked from the east, 60 m, 30 %")]
    [InlineData(0, -2500, 100, "Locked from the north, 25 m, 100 %")]
    [InlineData(0, 2500, 45, "Locked from the south, 25 m, 45 %")]
    [InlineData(3000, -3000, 31, "Locked from the north-east, 42 m, 31 %")]
    [InlineData(3000, 3000, 31, "Locked from the south-east, 42 m, 31 %")]
    [InlineData(-3000, 3000, 31, "Locked from the south-west, 42 m, 31 %")]
    [InlineData(-3000, -3000, 31, "Locked from the north-west, 42 m, 31 %")]
    public void ASensorHelmetSaysWhereHowFarAndHowMuch(int dxCm, int dzCm, byte warnPercent, string expected) =>
        Assert.Equal(expected, PerceptionText.WarningLine(1, warnPercent, dxCm, dzCm));

    [Theory]
    [InlineData(5949, "59 m")]
    [InlineData(5950, "60 m")]
    [InlineData(6049, "60 m")]
    [InlineData(6050, "61 m")]
    [InlineData(1, "0 m")]
    [InlineData(49, "0 m")]
    [InlineData(50, "1 m")]
    public void TheDistanceIsRoundedToTheNearestMetreAHalfUp(int dxCm, string metres) =>
        Assert.Equal($"Locked from the east, {metres}, 40 %", PerceptionText.WarningLine(1, 40, dxCm, 0));

    [Fact]
    public void TheDistanceIsStraightNotAlongTheAxes() =>
        Assert.Equal("Locked from the south-east, 50 m, 40 %", PerceptionText.WarningLine(1, 40, 3000, 4000));

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void NoWarningHasNoLine(byte helmet) =>
        Assert.Equal("", PerceptionText.WarningLine(helmet, 0, -6000, 0));

    [Fact]
    public void AnUnknownHelmetHasNoLine() =>
        Assert.Equal("", PerceptionText.WarningLine(2, 50, -6000, 0));

    [Fact]
    public void NoOthersHaveNoWarning() =>
        Assert.Equal("", PerceptionText.Warning(1, new State(0, 0, 0), []));

    [Fact]
    public void OthersThatDoNotWarnHaveNoWarning() =>
        Assert.Equal("", PerceptionText.Warning(1, new State(0, 0, 0), [Warns(7, 2, 0, 100, 0), At(8, 3)]));

    [Fact]
    public void TheWarningIsFromTheOwnPlaceToTheLocker() =>
        Assert.Equal(
            "Locked from the west, 60 m, 34 %",
            PerceptionText.Warning(1, new State(1000, 500, 0), [Warns(7, 1, 34, -5000, 500)]));

    [Fact]
    public void TheStrongestLockIsShown() =>
        Assert.Equal(
            "Locked from the north, 10 m, 80 %",
            PerceptionText.Warning(
                1,
                new State(0, 0, 0),
                [Warns(7, 1, 40, -2000, 0), Warns(8, 3, 80, 0, -1000), Warns(9, 2, 0, 500, 0)]));

    [Fact]
    public void ATieInWarningGoesToTheLowestPlace() =>
        Assert.Equal(
            "Locked from the south, 20 m, 50 %",
            PerceptionText.Warning(1, new State(0, 0, 0), [Warns(7, 3, 50, 2000, 0), Warns(8, 2, 50, 0, 2000)]));

    [Fact]
    public void ATieInWarningAndPlaceGoesToTheLowestId() =>
        Assert.Equal(
            "Locked from the east, 20 m, 50 %",
            PerceptionText.Warning(1, new State(0, 0, 0), [Warns(9, 0, 50, 0, 2000), Warns(8, 0, 50, 2000, 0)]));

    [Fact]
    public void ASimpleHelmetWarnsWithoutTheDirection() =>
        Assert.Equal(
            "Someone is locking you",
            PerceptionText.Warning(0, new State(0, 0, 0), [Warns(7, 1, 55, -6000, 0)]));
}
