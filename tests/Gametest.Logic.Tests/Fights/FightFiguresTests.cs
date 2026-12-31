using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using static Gametest.Logic.Tests.ThrowAssert;

namespace Gametest.Logic.Tests.Fights;

public class FightFiguresTests
{
    private static FightFigures Ours => FightTestFigures.Ours;

    [Theory]
    [InlineData(nameof(FightFigures.PauseTurns), 1, 36_000)]
    [InlineData(nameof(FightFigures.BetweenRepliesTurns), 1, 36_000)]
    [InlineData(nameof(FightFigures.PressKeptTurns), 0, 50)]
    [InlineData(nameof(FightFigures.SuitTenths), 0, 100_000)]
    [InlineData(nameof(FightFigures.BodyTenths), 1, 100_000)]
    [InlineData(nameof(FightFigures.HarmVariesPerMille), 0, 1000)]
    [InlineData(nameof(FightFigures.HeatCools), 0, 10_000)]
    [InlineData(nameof(FightFigures.HeatCostsFrom), 0, 9_999)]
    [InlineData(nameof(FightFigures.HeatCostsPerMille), 0, 1000)]
    [InlineData(nameof(FightFigures.HeatOverFrom), 1, 10_000)]
    [InlineData(nameof(FightFigures.OverHarmPerMille), 0, 10_000)]
    [InlineData(nameof(FightFigures.LockGrows), 1, 10_000)]
    [InlineData(nameof(FightFigures.LockGrowsSlow), 0, 10_000)]
    [InlineData(nameof(FightFigures.ShowsTurns), 0, 36_000)]
    [InlineData(nameof(FightFigures.LockLostPerTenth), 0, 10_000)]
    [InlineData(nameof(FightFigures.StoppedHeatPerMille), 0, 1000)]
    [InlineData(nameof(FightFigures.StoppedRecoveryPerMille), 0, 1000)]
    [InlineData(nameof(FightFigures.LockKeptTurns), 0, 600)]
    [InlineData(nameof(FightFigures.ThinLets), 0, 1000)]
    [InlineData(nameof(FightFigures.SolidLets), 0, 1000)]
    public void AFigureOutsideItsLimitsIsRefused(string property, int least, int most)
    {
        Named(property, Assert.Throws<ArgumentOutOfRangeException>(() => With(property, least - 1)));
        Named(property, Assert.Throws<ArgumentOutOfRangeException>(() => With(property, most + 1)));
        Assert.Equal(least, Read(With(property, least), property));
        Assert.Equal(most, Read(With(property, most), property));
    }

    [Theory]
    [InlineData(500, 200, null)]
    [InlineData(0, 0, null)]
    [InlineData(501, 0, "NearCm")]
    [InlineData(-1, 0, "NearCm")]
    [InlineData(0, 201, "CornerCm")]
    [InlineData(0, -1, "CornerCm")]
    public void HowCloseOneStandsHasItsLimits(int nearCm, int cornerCm, string? refused)
    {
        if (refused is null)
        {
            Assert.Equal(new CoverReach(nearCm, cornerCm), (Ours with { Reach = new(nearCm, cornerCm) }).Reach);
            return;
        }

        Assert.Contains(refused, Assert.Throws<ArgumentOutOfRangeException>(() => Ours with { Reach = new(nearCm, cornerCm) }).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void WhatCoversHimLetsItsPartThrough() =>
        Assert.Equal([1000, 650, 300, 0], new[] { Covered.Open, Covered.Thin, Covered.Solid, Covered.Hidden }.Select(Ours.Lets));

    [Theory]
    [InlineData(FightKind.Heavy, nameof(FightAbilityFigures.AimTurns), 1, 36_000)]
    [InlineData(FightKind.Action, nameof(FightAbilityFigures.HarmTenths), 0, 100_000)]
    [InlineData(FightKind.Action, nameof(FightAbilityFigures.Heat), 0, 10_000)]
    [InlineData(FightKind.Heavy, nameof(FightAbilityFigures.Heat), 0, 10_000)]
    [InlineData(FightKind.Reply, nameof(FightAbilityFigures.Heat), -10_000, 10_000)]
    [InlineData(FightKind.Action, nameof(FightAbilityFigures.RecoveryTurns), 0, 36_000)]
    [InlineData(FightKind.Action, nameof(FightAbilityFigures.OnlyWalksTurns), 0, 36_000)]
    [InlineData(FightKind.Heavy, nameof(FightAbilityFigures.OnlyWalksTurns), 0, 36_000)]
    [InlineData(FightKind.Heavy, nameof(FightAbilityFigures.OnlyWalksRestTurns), 0, 36_000)]
    public void AnAbilitysFigureOutsideItsLimitsIsRefused(FightKind kind, string property, int least, int most)
    {
        Named(property, Assert.Throws<ArgumentOutOfRangeException>(() => Row(kind, property, least - 1)));
        Named(property, Assert.Throws<ArgumentOutOfRangeException>(() => Row(kind, property, most + 1)));
        Assert.Equal(least, Read(Row(kind, property, least), property));
        Assert.Equal(most, Read(Row(kind, property, most), property));
    }

    [Fact]
    public void AHeavyHasAnAimAndNoOtherHas()
    {
        Named("AimTurns", Assert.Throws<ArgumentOutOfRangeException>(() => new FightAbilityFigures(FightKind.Heavy, 0, 0, 0, 0, false)));
        Named("AimTurns", Assert.Throws<ArgumentOutOfRangeException>(() => new FightAbilityFigures(FightKind.Action, 1, 0, 0, 0, false)));
        Named("AimTurns", Assert.Throws<ArgumentOutOfRangeException>(() => new FightAbilityFigures(FightKind.Reply, 1, 0, 0, 0, false)));
    }

    [Fact]
    public void OnlyAReplyCools()
    {
        Named("Heat", Assert.Throws<ArgumentOutOfRangeException>(() => new FightAbilityFigures(FightKind.Action, 0, 0, -1, 0, false)));
        Named("Heat", Assert.Throws<ArgumentOutOfRangeException>(() => new FightAbilityFigures(FightKind.Heavy, 1, 0, -1, 0, false)));
        Assert.Equal(-1, new FightAbilityFigures(FightKind.Reply, 0, 0, -1, 0, false).Heat);
    }

    [Theory]
    [InlineData(FightKind.Action, 0)]
    [InlineData(FightKind.Heavy, 1)]
    public void OnlyAReplyIsSaidToGoWhenOverheated(FightKind kind, int aim)
    {
        Named("GoesWhenOver", Assert.Throws<ArgumentOutOfRangeException>(() => new FightAbilityFigures(kind, aim, 0, 0, 0, true)));
        Assert.False(new FightAbilityFigures(kind, aim, 0, 0, 0, false).GoesWhenOver);
        Assert.True(new FightAbilityFigures(FightKind.Reply, 0, 0, 0, 0, true).GoesWhenOver);
    }

    // Which shots slow is said in the figures of each, a heavy one no more than another: what does not say it slows nobody.
    [Fact]
    public void OnlyWalksIsNoughtUntilItIsSaid()
    {
        var heavy = new FightAbilityFigures(FightKind.Heavy, 1, 0, 0, 0, false);
        Assert.Equal((0, 0), (heavy.OnlyWalksTurns, heavy.OnlyWalksRestTurns));
    }

    // A copy with something changed goes by the same limits as a new one.
    [Fact]
    public void ACopyIsCheckedToo()
    {
        var burst = Ours.Of(FightAbility.ControlledBurst)!;
        Named("AimTurns", Assert.Throws<ArgumentOutOfRangeException>(() => burst with { AimTurns = 1 }));
        Named("HarmTenths", Assert.Throws<ArgumentOutOfRangeException>(() => burst with { HarmTenths = -1 }));
        Named("Heat", Assert.Throws<ArgumentOutOfRangeException>(() => burst with { Heat = -1 }));
        Named("RecoveryTurns", Assert.Throws<ArgumentOutOfRangeException>(() => burst with { RecoveryTurns = -1 }));
        Named("GoesWhenOver", Assert.Throws<ArgumentOutOfRangeException>(() => burst with { GoesWhenOver = true }));
        Named("OnlyWalksTurns", Assert.Throws<ArgumentOutOfRangeException>(() => burst with { OnlyWalksTurns = -1 }));
        Named("OnlyWalksRestTurns", Assert.Throws<ArgumentOutOfRangeException>(() => burst with { OnlyWalksRestTurns = -1 }));
        Assert.Equal(70, (burst with { HarmTenths = 70 }).HarmTenths);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void AKindNobodyKnowsIsRefused(int kind) =>
        Named("Kind", Assert.Throws<ArgumentOutOfRangeException>(() => new FightAbilityFigures((FightKind)kind, 0, 0, 0, 0, false)));

    [Fact]
    public void EveryAbilityHasItsFigures()
    {
        var oneShort = new Dictionary<FightAbility, FightAbilityFigures>(Ours.Abilities);
        oneShort.Remove(FightAbility.CoolingPulse);
        var refused = Assert.Throws<ArgumentException>(() => Ours with { Abilities = oneShort });
        Named("Abilities", refused);
        Assert.Contains("CoolingPulse", refused.Message, StringComparison.Ordinal);

        var oneMore = new Dictionary<FightAbility, FightAbilityFigures>(Ours.Abilities) { [(FightAbility)99] = Ours.Of(FightAbility.ControlledBurst)! };
        refused = Assert.Throws<ArgumentException>(() => Ours with { Abilities = oneMore });
        Named("Abilities", refused);
        Assert.Contains("99", refused.Message, StringComparison.Ordinal);

        Named("Abilities", Assert.Throws<ArgumentNullException>(() => Ours with { Abilities = null! }));
    }

    [Fact]
    public void AnAbilityIsFoundByItsNumber()
    {
        Assert.Equal(6, Ours.Of(FightAbility.CoveringFire)!.AimTurns);
        Assert.Null(Ours.Of((FightAbility)99));
        Assert.Null(Ours.Of(0));
    }

    [Fact]
    public void WhatIsHandedInMayBeChangedAfterwards()
    {
        var handedIn = new Dictionary<FightAbility, FightAbilityFigures>(Ours.Abilities);
        var figures = Ours with { Abilities = handedIn };
        handedIn[FightAbility.CoveringFire] = handedIn[FightAbility.ControlledBurst];
        handedIn.Remove(FightAbility.CoolingPulse);
        Assert.Equal(FightKind.Heavy, figures.Of(FightAbility.CoveringFire)!.Kind);
        Assert.NotNull(figures.Of(FightAbility.CoolingPulse));
    }

    private static FightFigures With(string property, int value) => property switch
    {
        nameof(FightFigures.PauseTurns) => Ours with { PauseTurns = value },
        nameof(FightFigures.BetweenRepliesTurns) => Ours with { BetweenRepliesTurns = value },
        nameof(FightFigures.PressKeptTurns) => Ours with { PressKeptTurns = value },
        nameof(FightFigures.SuitTenths) => Ours with { SuitTenths = value },
        nameof(FightFigures.BodyTenths) => Ours with { BodyTenths = value },
        nameof(FightFigures.HarmVariesPerMille) => Ours with { HarmVariesPerMille = value },
        nameof(FightFigures.HeatCools) => Ours with { HeatCools = value },
        nameof(FightFigures.HeatCostsFrom) => Ours with { HeatCostsFrom = value },
        nameof(FightFigures.HeatCostsPerMille) => Ours with { HeatCostsPerMille = value },
        nameof(FightFigures.HeatOverFrom) => Ours with { HeatOverFrom = value },
        nameof(FightFigures.OverHarmPerMille) => Ours with { OverHarmPerMille = value },
        nameof(FightFigures.LockGrows) => Ours with { LockGrows = value },
        nameof(FightFigures.LockGrowsSlow) => Ours with { LockGrowsSlow = value },
        nameof(FightFigures.ShowsTurns) => Ours with { ShowsTurns = value },
        nameof(FightFigures.LockLostPerTenth) => Ours with { LockLostPerTenth = value },
        nameof(FightFigures.StoppedHeatPerMille) => Ours with { StoppedHeatPerMille = value },
        nameof(FightFigures.StoppedRecoveryPerMille) => Ours with { StoppedRecoveryPerMille = value },
        nameof(FightFigures.LockKeptTurns) => Ours with { LockKeptTurns = value },
        nameof(FightFigures.ThinLets) => Ours with { ThinLets = value },
        nameof(FightFigures.SolidLets) => Ours with { SolidLets = value },
        _ => throw new ArgumentException("no such figure", nameof(property)),
    };

    private static FightAbilityFigures Row(FightKind kind, string property, int value) => new(
        kind,
        property == nameof(FightAbilityFigures.AimTurns) ? value : kind == FightKind.Heavy ? 1 : 0,
        property == nameof(FightAbilityFigures.HarmTenths) ? value : 0,
        property == nameof(FightAbilityFigures.Heat) ? value : 0,
        property == nameof(FightAbilityFigures.RecoveryTurns) ? value : 0,
        GoesWhenOver: false,
        property == nameof(FightAbilityFigures.OnlyWalksTurns) ? value : 0,
        property == nameof(FightAbilityFigures.OnlyWalksRestTurns) ? value : 0);

    private static object? Read(object figures, string property) => figures.GetType().GetProperty(property)!.GetValue(figures);
}
