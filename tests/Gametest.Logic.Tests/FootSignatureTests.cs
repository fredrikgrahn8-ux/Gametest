namespace Gametest.Logic.Tests;

public class FootSignatureTests
{
    private static readonly Pace[] Paces = [Pace.Still, Pace.Creep, Pace.Walk, Pace.Run];
    private static readonly GroundKind[] Grounds = [GroundKind.Firm, GroundKind.Soft, GroundKind.Rock, GroundKind.Water];

    [Theory]
    [InlineData(Pace.Still, 20, 0, 0, 0)]
    [InlineData(Pace.Creep, 22, 8, 3, 0)]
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

    [Fact]
    public void SoundAndVibrationGrowWithThePaceOnEveryGround()
    {
        foreach (var ground in Grounds)
        {
            var strengths = Paces.Select(pace => FootSignature.Of(pace, ground, 0)).ToArray();
            Assert.True(strengths[0].Sound <= strengths[1].Sound);
            Assert.True(strengths[1].Sound < strengths[2].Sound);
            Assert.True(strengths[2].Sound < strengths[3].Sound);
            Assert.True(strengths[0].Vibration <= strengths[1].Vibration);
            Assert.True(strengths[1].Vibration < strengths[2].Vibration);
            Assert.True(strengths[2].Vibration < strengths[3].Vibration);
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
