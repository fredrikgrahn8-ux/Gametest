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
    public void TheBuoysAreJustTheTestBuoy() => Assert.Equal([Buoy.Test], Buoy.InWorld);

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
