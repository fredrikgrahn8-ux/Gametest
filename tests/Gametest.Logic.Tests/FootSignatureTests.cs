namespace Gametest.Logic.Tests;

public class FootSignatureTests
{
    private static readonly Pace[] Paces = [Pace.Still, Pace.Creep, Pace.Stroll, Pace.Walk, Pace.Run];
    private static readonly GroundKind[] Grounds = [GroundKind.Firm, GroundKind.Soft, GroundKind.Rock, GroundKind.Water];

    [Theory]
    [InlineData(Pace.Still, 20, 0, 0, 0)]
    [InlineData(Pace.Creep, 22, 8, 3, 0)]
    [InlineData(Pace.Stroll, 24, 25, 10, 0)]
    [InlineData(Pace.Walk, 25, 30, 12, 0)]
    [InlineData(Pace.Run, 35, 90, 40, 0)]
    public void TheBaseValuesSitOnFirmGroundWithoutALoad(Pace pace, int heat, int sound, int vibration, int light) =>
        Assert.Equal(new ChannelStrengths(heat, sound, vibration, light), FootSignature.Of(pace, GroundKind.Firm, 0));

    [Fact]
    public void SoftGroundDampsTheWalk()
    {
        var walk = FootSignature.Of(Pace.Walk, GroundKind.Soft, 0);
        Assert.Equal(24, walk.Sound);
        Assert.Equal(7, walk.Vibration);
    }

    [Fact]
    public void RockCarriesTheRun()
    {
        var run = FootSignature.Of(Pace.Run, GroundKind.Rock, 0);
        Assert.Equal(108, run.Sound);
        Assert.Equal(52, run.Vibration);
    }

    [Fact]
    public void WaterSplashesButDoesNotShake()
    {
        var walk = FootSignature.Of(Pace.Walk, GroundKind.Water, 0);
        Assert.Equal(45, walk.Sound);
        Assert.Equal(6, walk.Vibration);
    }

    [Fact]
    public void ALoadRaisesSoundAndVibration()
    {
        var walk = FootSignature.Of(Pace.Walk, GroundKind.Firm, 10);
        Assert.Equal(36, walk.Sound);
        Assert.Equal(14, walk.Vibration);
    }

    [Fact]
    public void RoundingIsHalfAwayFromZero()
    {
        // Creep vibration 3 on Water is 1.5 and rounds up to 2; creep sound 8 on Soft is 6.4 and rounds to 6.
        Assert.Equal(2, FootSignature.Of(Pace.Creep, GroundKind.Water, 0).Vibration);
        Assert.Equal(6, FootSignature.Of(Pace.Creep, GroundKind.Soft, 0).Sound);
    }

    [Fact]
    public void HeatAndLightNeverChangeWithGroundOrLoad()
    {
        foreach (var pace in Paces)
        {
            var baseline = FootSignature.Of(pace, GroundKind.Firm, 0);
            foreach (var ground in Grounds)
            {
                foreach (var load in new[] { 0, 10, 100 })
                {
                    var strengths = FootSignature.Of(pace, ground, load);
                    Assert.Equal(baseline.Heat, strengths.Heat);
                    Assert.Equal(baseline.Light, strengths.Light);
                }
            }
        }
    }

    [Fact]
    public void ANegativeLoadIsRefused() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => FootSignature.Of(Pace.Walk, GroundKind.Firm, -1));

    [Fact]
    public void AnUnknownPaceOrGroundIsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FootSignature.Of((Pace)99, GroundKind.Firm, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => FootSignature.Of(Pace.Walk, (GroundKind)99, 0));
    }

    // The owner's rule of 24 December 2026: slower is quieter, without exception. Where whole numbers cannot tell two paces apart
    // they are equal; the vibration of a stroll and a jog is so on some grounds and loads, and their sound never.
    [Fact]
    public void SoundAndVibrationGrowWithThePaceOnEveryGroundUnderEveryLoad()
    {
        foreach (var ground in Grounds)
        {
            foreach (var loadKg in Enumerable.Range(0, 101))
            {
                foreach (var (slower, faster) in Paces.Zip(Paces.Skip(1)))
                {
                    var (less, more) = (FootSignature.Of(slower, ground, loadKg), FootSignature.Of(faster, ground, loadKg));
                    Assert.True(less.Sound < more.Sound, $"{slower} and {faster}, {ground}, {loadKg} kg");
                    Assert.True(less.Vibration < more.Vibration || (slower == Pace.Stroll && less.Vibration == more.Vibration), $"{slower} and {faster}, {ground}, {loadKg} kg");
                    Assert.True(less.Heat < more.Heat);
                }
            }
        }
    }

    [Fact]
    public void OfReadsEachSingleChannel()
    {
        var strengths = new ChannelStrengths(1, 2, 3, 4);
        Assert.Equal(1, strengths.Of(Channels.Heat));
        Assert.Equal(2, strengths.Of(Channels.Sound));
        Assert.Equal(3, strengths.Of(Channels.Vibration));
        Assert.Equal(4, strengths.Of(Channels.Light));
    }

    [Theory]
    [InlineData(Channels.None)]
    [InlineData(Channels.Heat | Channels.Sound)]
    [InlineData((Channels)16)]
    public void OfRefusesNoneAndCombinations(Channels notSingle) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ChannelStrengths(1, 2, 3, 4).Of(notSingle));

    [Fact]
    public void AHeavyLoadMakesTheWalkOnSoftGroundLouder()
    {
        var walk = FootSignature.Of(Pace.Walk, GroundKind.Soft, 27);
        Assert.Equal(37, walk.Sound);
        Assert.Equal(11, walk.Vibration);
    }

    [Fact]
    public void AHeavyLoadMakesTheRunOnSoftGroundLouder() =>
        Assert.Equal(111, FootSignature.Of(Pace.Run, GroundKind.Soft, 27).Sound);

    [Fact]
    public void OfRefusesASetOfChannelsByName()
    {
        var thrown = Assert.Throws<ArgumentOutOfRangeException>(
            () => new ChannelStrengths(1, 2, 3, 4).Of(Channels.Heat | Channels.Sound));
        Assert.Equal("channel", thrown.ParamName);
        Assert.StartsWith("not exactly one channel", thrown.Message, StringComparison.Ordinal);
    }
}
