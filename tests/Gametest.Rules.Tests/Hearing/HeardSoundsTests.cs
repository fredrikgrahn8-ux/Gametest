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

    // "You are down" says that the shot hit: told of just before the fall or just after, it is not said beside it, but it is heard.
    [Fact]
    public void TheShotThatFellsOneIsNotToldOf()
    {
        foreach (var at in new[] { 800, 1_000, 1_000 + HeardSounds.OfTheFallMs - 1 })
        {
            var sounds = new HeardSounds();
            for (long now = 0; now < 7_000; now += 10)
            {
                if (now == at / 10 * 10)
                {
                    sounds.Take(new Heard(10, [Sound(LoudKind.Shot, 0, 250), Sound(LoudKind.Alarm, 0, 500)]), now);
                }

                sounds.Lies(now >= 1_000, now);
                Assert.Equal(now is >= 800 and < 1_000 && at == 800, sounds.ShotNow(now) is not null);
            }

            Assert.Equal(1, sounds.LastShot?.Id);
        }
    }

    [Fact]
    public void AShotAfterTheFallIsToldOfWhileOneLiesThereAndOnceOneIsUp()
    {
        var sounds = new HeardSounds();
        sounds.Lies(false, 0);
        foreach (var fell in new[] { 1_000, 40_000 })
        {
            sounds.Lies(true, fell);
            sounds.Take(new Heard(10, [Sound(LoudKind.Shot, 0, 250)]), fell + 5);
            sounds.Lies(true, fell + 500);
            Assert.Null(sounds.ShotNow(fell + 500));

            var later = fell + (int)HeardSounds.OfTheFallMs;
            sounds.Lies(true, later);
            sounds.Take(new Heard(20, [Sound(LoudKind.Shot, 0, 500)]), later);
            Assert.Equal((ushort)500, sounds.ShotNow(later + 10)?.DistanceMetres);
            sounds.Lies(false, later + 20);
            Assert.Equal((ushort)500, sounds.ShotNow(later + 30)?.DistanceMetres);
        }
    }
}
