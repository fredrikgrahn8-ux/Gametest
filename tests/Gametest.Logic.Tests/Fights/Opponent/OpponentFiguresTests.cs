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
        WarnsTurns = 1,
        WarnsAtLeastTurns = 1,
        WarnsUntilCm = 1,
        WaitsTurns = 1,
        StandsBeforeAimTurns = 1,
        HeavyEveryTurns = 1,
        LooksForTurns = 1,
        GivesUpTurns = 1,
        QuietTurns = 1,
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
    [InlineData(nameof(OpponentFigures.WarnsTurns), 0, 36_000)]
    [InlineData(nameof(OpponentFigures.WarnsAtLeastTurns), 0, 36_000)]
    [InlineData(nameof(OpponentFigures.WarnsUntilCm), 1, 100_000)]
    [InlineData(nameof(OpponentFigures.WaitsTurns), 0, 36_000)]
    [InlineData(nameof(OpponentFigures.StandsBeforeAimTurns), 0, 36_000)]
    [InlineData(nameof(OpponentFigures.HeavyEveryTurns), 0, 36_000)]
    [InlineData(nameof(OpponentFigures.LooksForTurns), 1, 36_000)]
    [InlineData(nameof(OpponentFigures.GivesUpTurns), 1, 36_000)]
    [InlineData(nameof(OpponentFigures.QuietTurns), 1, 36_000)]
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
            nameof(OpponentFigures.SeesLateTurns) => (Any with { SeesLateTurns = value }).SeesLateTurns,
            nameof(OpponentFigures.WarnsTurns) => (Any with { WarnsTurns = value }).WarnsTurns,
            nameof(OpponentFigures.WarnsAtLeastTurns) => (Any with { WarnsAtLeastTurns = value }).WarnsAtLeastTurns,
            nameof(OpponentFigures.WarnsUntilCm) => (Any with { WarnsUntilCm = value }).WarnsUntilCm,
            nameof(OpponentFigures.WaitsTurns) => (Any with { WaitsTurns = value }).WaitsTurns,
            nameof(OpponentFigures.StandsBeforeAimTurns) => (Any with { StandsBeforeAimTurns = value }).StandsBeforeAimTurns,
            nameof(OpponentFigures.HeavyEveryTurns) => (Any with { HeavyEveryTurns = value }).HeavyEveryTurns,
            nameof(OpponentFigures.LooksForTurns) => (Any with { LooksForTurns = value }).LooksForTurns,
            nameof(OpponentFigures.GivesUpTurns) => (Any with { GivesUpTurns = value }).GivesUpTurns,
            _ => (Any with { QuietTurns = value }).QuietTurns,
        };
    }

    [Theory]
    [InlineData(nameof(OpponentCoverFigures.HurtPercent), 1, 100)]
    [InlineData(nameof(OpponentCoverFigures.HurtOverTurns), 10, 300)]
    [InlineData(nameof(OpponentCoverFigures.BeyondCm), 0, 10_000)]
    [InlineData(nameof(OpponentCoverFigures.WithinCm), 100, 5_000)]
    [InlineData(nameof(OpponentCoverFigures.LooksBeforeTurns), 0, 50)]
    [InlineData(nameof(OpponentCoverFigures.StaysTurns), 10, 1_200)]
    [InlineData(nameof(OpponentCoverFigures.DrivenOutTurns), 0, 300)]
    [InlineData(nameof(OpponentCoverFigures.RestsTurns), 0, 1_200)]
    [InlineData(nameof(OpponentCoverFigures.SitsTurns), 10, 6_000)]
    public void ACoverFigureOutsideItsLimitsIsRefusedByItsName(string name, int least, int most)
    {
        Assert.Equal(least, Said(least));
        Assert.Equal(most, Said(most));
        Assert.Equal(name, Assert.Throws<ArgumentOutOfRangeException>(() => Said(least - 1)).ParamName);
        Assert.Equal(name, Assert.Throws<ArgumentOutOfRangeException>(() => Said(most + 1)).ParamName);

        int Said(int value)
        {
            var any = new OpponentCoverFigures
            {
                HurtPercent = 1,
                HurtOverTurns = 10,
                BeyondCm = 1,
                WithinCm = 100,
                LooksBeforeTurns = 1,
                StaysTurns = 10,
                DrivenOutTurns = 1,
                RestsTurns = 1,
                SitsTurns = 10,
            };
            return name switch
            {
                nameof(OpponentCoverFigures.HurtPercent) => (any with { HurtPercent = value }).HurtPercent,
                nameof(OpponentCoverFigures.HurtOverTurns) => (any with { HurtOverTurns = value }).HurtOverTurns,
                nameof(OpponentCoverFigures.BeyondCm) => (any with { BeyondCm = value }).BeyondCm,
                nameof(OpponentCoverFigures.WithinCm) => (any with { WithinCm = value }).WithinCm,
                nameof(OpponentCoverFigures.LooksBeforeTurns) => (any with { LooksBeforeTurns = value }).LooksBeforeTurns,
                nameof(OpponentCoverFigures.StaysTurns) => (any with { StaysTurns = value }).StaysTurns,
                nameof(OpponentCoverFigures.DrivenOutTurns) => (any with { DrivenOutTurns = value }).DrivenOutTurns,
                nameof(OpponentCoverFigures.RestsTurns) => (any with { RestsTurns = value }).RestsTurns,
                _ => (any with { SitsTurns = value }).SitsTurns,
            };
        }
    }
}
