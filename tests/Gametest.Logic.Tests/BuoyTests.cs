namespace Gametest.Logic.Tests;

public class BuoyTests
{
    private static Channels Heard(Pace pace, int distanceCm) =>
        Sensing.Notices(Buoy.Test, FootSignature.Of(pace, GroundKind.Soft, 0), distanceCm);

    [Fact]
    public void TheBuoyDecidesEveryFiveTurns() => Assert.Equal(5, Buoy.DecideEveryTurns);

    [Fact]
    public void TheTestBuoyIsIdOneAtItsPlace()
    {
        Assert.Equal(1, Buoy.Test.Id);
        Assert.Equal(-120_000, Buoy.Test.XCm);
        Assert.Equal(0, Buoy.Test.ZCm);
    }

    [Fact]
    public void TheTestBuoyListensForSoundAndFeelsVibration()
    {
        Assert.Equal(2, Buoy.Test.Senses.Count);
        Assert.Contains(new Sense(Channels.Sound, 100), Buoy.Test.Senses);
        Assert.Contains(new Sense(Channels.Vibration, 150), Buoy.Test.Senses);
    }

    [Fact]
    public void TheBuoysAreTheTestBuoyAndTheRidgeBuoy() => Assert.Equal([Buoy.Test, Buoy.Ridge], Buoy.InWorld);

    [Fact]
    public void TheRidgeBuoyIsIdTwoWestOfTheCrest()
    {
        Assert.Equal(2, Buoy.Ridge.Id);
        Assert.Equal(100_000, Buoy.Ridge.XCm);
        Assert.Equal(0, Buoy.Ridge.ZCm);
    }

    [Fact]
    public void TheRidgeBuoySeesHeatFarAndListensForSoundAndVibration()
    {
        Assert.Equal(3, Buoy.Ridge.Senses.Count);
        Assert.Contains(new Sense(Channels.Heat, 2000), Buoy.Ridge.Senses);
        Assert.Contains(new Sense(Channels.Sound, 100), Buoy.Ridge.Senses);
        Assert.Contains(new Sense(Channels.Vibration, 150), Buoy.Ridge.Senses);
    }

    [Fact]
    public void FromTheRidgeBuoyThePlainIsInSightAndTheFarSideOfTheCrestIsNot()
    {
        // Arrange check of batch 13: the buoy at x = 100 000 stands 200 m west of the crest (x = 120 000), and the map
        // gives what the plan needs without moving it. A point 150 m west is in clear sight; a point 150 m east of the
        // crest is behind it.
        var ground = Ground.SmallWorld;
        Assert.True(Sightline.Clear(ground, Buoy.Ridge.XCm, Buoy.Ridge.ZCm, Buoy.Ridge.XCm - 15_000, 0));
        Assert.False(Sightline.Clear(ground, Buoy.Ridge.XCm, Buoy.Ridge.ZCm, 135_000, 0));
    }

    [Fact]
    public void AStandingWalkerIsSeenByHeatFromFiveHundredMetresOnAClearLine()
    {
        var strengths = FootSignature.Of(Pace.Walk, GroundKind.Soft, 0);

        Assert.Equal(Channels.Heat, Sensing.Notices(Buoy.Ridge, strengths, 50_000) & Channels.Heat);
        Assert.Equal(Channels.None, Sensing.Notices(Buoy.Ridge, strengths, 50_001) & Channels.Heat);
    }

    [Fact]
    public void TheTestBuoyStandsOnSoftGround() =>
        Assert.Equal(GroundKind.Soft, Ground.SmallWorld.KindAt(Buoy.Test.XCm, Buoy.Test.ZCm));

    [Fact]
    public void AWalkerIsHeardAt2400AndNotAt2401()
    {
        Assert.Equal(Channels.Sound, Heard(Pace.Walk, 2400));
        Assert.Equal(Channels.None, Heard(Pace.Walk, 2401));
    }

    [Fact]
    public void ARunnerIsHeardAt7200AndFeltAt3600()
    {
        Assert.Equal(Channels.Sound, Heard(Pace.Run, 7200));
        Assert.Equal(Channels.Sound | Channels.Vibration, Heard(Pace.Run, 3600));
        Assert.Equal(Channels.Sound | Channels.Vibration, Heard(Pace.Run, 3000));
        Assert.Equal(Channels.Sound, Heard(Pace.Run, 3601));
        Assert.Equal(Channels.Sound, Heard(Pace.Run, 5000));
        Assert.Equal(Channels.None, Heard(Pace.Run, 7201));
    }

    [Fact]
    public void ACreeperIsHeardAt600AndNotAt601()
    {
        Assert.Equal(Channels.Sound, Heard(Pace.Creep, 600));
        Assert.Equal(Channels.None, Heard(Pace.Creep, 601));
    }

    [Fact]
    public void AtTwentyMetresCreepWalkAndRunGiveThreeAnswers()
    {
        Assert.Equal(Channels.None, Heard(Pace.Creep, 2000));
        Assert.Equal(Channels.Sound, Heard(Pace.Walk, 2000));
        Assert.Equal(Channels.Sound | Channels.Vibration, Heard(Pace.Run, 2000));
    }
}
