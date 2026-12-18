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
    [InlineData(37, 2, "Lock on Player 2: 37 %")]
    [InlineData(0, 2, "Lock on Player 2: 0 %")]
    [InlineData(100, 1, "Lock on Player 1: 100 %")]
    public void TheLockLineNamesThePlaceAndThePercent(byte yourLock, byte place, string expected) =>
        Assert.Equal(expected, PerceptionText.LockLine(yourLock, place));

    [Fact]
    public void AnUnknownPlaceHasNoLockLine() =>
        Assert.Equal("", PerceptionText.LockLine(37, 0));
}
