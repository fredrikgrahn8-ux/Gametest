using Gametest.Logic.Fights.Opponent;

namespace Gametest.Logic.Tests.Fights.Opponent;

public class OpponentFiguresTests
{
    private static readonly OpponentFigures Any = new()
    {
        StandsTurns = 1,
        SeesDegrees = 1,
        LooksTurns = 1,
        LooksAgainTurns = 1,
        RaisesWithinCm = 1,
        LowersBeyondCm = 1,
        KeepsWithinCm = 1,
        SeesLateTurns = 1,
    };

    [Theory]
    [InlineData(nameof(OpponentFigures.StandsTurns), 0, 36_000)]
    [InlineData(nameof(OpponentFigures.SeesDegrees), 1, 360)]
    [InlineData(nameof(OpponentFigures.LooksTurns), 1, 36_000)]
    [InlineData(nameof(OpponentFigures.LooksAgainTurns), 1, 36_000)]
    [InlineData(nameof(OpponentFigures.RaisesWithinCm), 1, 100_000)]
    [InlineData(nameof(OpponentFigures.LowersBeyondCm), 1, 100_000)]
    [InlineData(nameof(OpponentFigures.KeepsWithinCm), 1, 100_000)]
    [InlineData(nameof(OpponentFigures.SeesLateTurns), 0, 100)]
    public void AFigureOutsideItsLimitsIsRefusedByItsName(string name, int least, int most)
    {
        Assert.Equal(least, Said(least));
        Assert.Equal(most, Said(most));
        Assert.Equal(name, Assert.Throws<ArgumentOutOfRangeException>(() => Said(least - 1)).ParamName);
        Assert.Equal(name, Assert.Throws<ArgumentOutOfRangeException>(() => Said(most + 1)).ParamName);

        int Said(int value) => name switch
        {
            nameof(OpponentFigures.StandsTurns) => (Any with { StandsTurns = value }).StandsTurns,
            nameof(OpponentFigures.SeesDegrees) => (Any with { SeesDegrees = value }).SeesDegrees,
            nameof(OpponentFigures.LooksTurns) => (Any with { LooksTurns = value }).LooksTurns,
            nameof(OpponentFigures.LooksAgainTurns) => (Any with { LooksAgainTurns = value }).LooksAgainTurns,
            nameof(OpponentFigures.RaisesWithinCm) => (Any with { RaisesWithinCm = value }).RaisesWithinCm,
            nameof(OpponentFigures.LowersBeyondCm) => (Any with { LowersBeyondCm = value }).LowersBeyondCm,
            nameof(OpponentFigures.KeepsWithinCm) => (Any with { KeepsWithinCm = value }).KeepsWithinCm,
            _ => (Any with { SeesLateTurns = value }).SeesLateTurns,
        };
    }
}
