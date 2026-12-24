using Gametest.Logic;
using Gametest.Rules.Hearing;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Hearing;

public class HeardSoundsTests
{
    private static HeardSound Sound(LoudKind kind, short bearing, ushort metres) => new((byte)kind, bearing, metres);

    [Fact]
    public void AnAlarmSoundsUntilItIsNoLongerToldOf()
    {
        var sounds = new HeardSounds();
        Assert.Equal("", sounds.Text(0));
        sounds.Take(new Heard(10, [Sound(LoudKind.Alarm, 4_000, 500)]), 1_000);
        sounds.Take(new Heard(30, [Sound(LoudKind.Alarm, 5_000, 250)]), 3_000);

        Assert.Equal("You hear an alarm to the north-east, less than 400 m away.", sounds.Text(3_100));
        Assert.Equal(250, sounds.AlarmNow(3_000 + HeardSounds.AlarmHoldsMs - 1)!.Value.DistanceMetres);
        Assert.Null(sounds.AlarmNow(3_000 + HeardSounds.AlarmHoldsMs));
        Assert.Null(sounds.LastShot);
    }

    [Fact]
    public void EachShotHasANumberAndItsWordsPass()
    {
        var sounds = new HeardSounds();
        sounds.Take(new Heard(10, [Sound(LoudKind.Shot, 18_000, 1_500), Sound(LoudKind.Alarm, 0, 3_000)]), 1_000);
        Assert.Equal("You hear an alarm to the north, about 3000 m away.\nYou hear a shot to the south, about 1500 m away.", sounds.Text(1_000));

        sounds.Take(new Heard(12, [Sound(LoudKind.Shot, -9_000, 750)]), 1_200);
        Assert.Equal(new HeardShot(2, Sound(LoudKind.Shot, -9_000, 750), 1_200), sounds.LastShot);
        Assert.Equal("You hear a shot to the west, about 750 m away.", sounds.Text(5_100));
        Assert.Equal("", sounds.Text(1_200 + HeardSounds.ShotShowsMs));
    }
}
