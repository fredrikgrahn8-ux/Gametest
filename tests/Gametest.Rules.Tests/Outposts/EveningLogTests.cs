using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

public class EveningLogTests
{
    private static readonly uint AtSix = DayClock.Parse("18:04");

    private static You Noticed(byte buoy, Channels by) => new(100, 0, 0, [new SensorNotice(1, 0), new SensorNotice(2, 0), new SensorNotice(buoy, (byte)by)]);

    private static readonly You Unnoticed = new(100, 0, 0, [new SensorNotice(1, 0), new SensorNotice(2, 0)]);

    private static State FromBuoy(int eastCm, int zCm) => new(Buoy.Test.XCm + eastCm, Buoy.Test.ZCm + zCm, 0);

    [Fact]
    public void ABuoyThatBeginsToHearIsToldWithWhenWhereAndWhatWasCarried()
    {
        var log = new EveningLog();

        Assert.Null(log.Take(Unnoticed, FromBuoy(0, 9_000), 500, AtSix, 0));
        Assert.Equal("18:04: the valley buoy heard you, 40 m to the south of it, with 500 ore", log.Take(Noticed(1, Channels.Sound | Channels.Vibration), FromBuoy(0, 4_000), 500, AtSix, 100));
        Assert.Equal("18:04: the ridge buoy saw you, 100 m to the west of it, with no ore", log.Take(Noticed(2, Channels.Heat), new State(Buoy.Ridge.XCm - 10_000, Buoy.Ridge.ZCm, 0), 0, AtSix, 100));
        Assert.Equal("18:04: the valley buoy felt you, 1 m to the east of it, with 1 ore", new EveningLog().Take(Noticed(1, Channels.Vibration), FromBuoy(100, 0), 1, AtSix, 0));
    }

    [Fact]
    public void OneNoticingIsToldOnceAndANewOneAfterAPauseAgain()
    {
        var log = new EveningLog();
        var heard = Noticed(1, Channels.Sound);

        Assert.NotNull(log.Take(heard, FromBuoy(0, 4_000), 500, AtSix, 0));
        Assert.Null(log.Take(heard, FromBuoy(0, 3_900), 500, AtSix, 100));
        Assert.Null(log.Take(heard, FromBuoy(0, 3_900), 500, AtSix, 100 + EveningLog.SameWithinMs));
        Assert.NotNull(log.Take(heard, FromBuoy(0, 3_900), 500, AtSix, 101 + (2 * EveningLog.SameWithinMs)));
    }

    [Fact]
    public void ABuoyTheWorldDoesNotHaveIsPassedOver()
    {
        Assert.Null(new EveningLog().Take(Noticed(9, Channels.Sound), FromBuoy(0, 0), 0, 0, 0));
        Assert.Null(new EveningLog().Take(new You(100, 0, 0), FromBuoy(0, 0), 0, 0, 0));
    }

    [Fact]
    public void AfterTheFirstDealTheEveningIsToldWithWhatCameInAndWhatIsLeft()
    {
        var log = new EveningLog();
        log.Take(new Told((byte)ToldWhat.OrderIsYours));
        Assert.False(log.HasTraded);
        Assert.Empty(log.Lines(500, 0));

        log.Take(new Told((byte)ToldWhat.Delivered, 100, 8_000, 300));
        log.Take(new Told((byte)ToldWhat.Delivered, 100, 8_000, 200));
        log.Take(new Told((byte)ToldWhat.Sold, 100, 6_000));

        Assert.Equal(
            ["THE EVENING SO FAR", "the order: 200 of 400 ore for 16.0 cells", "the buyer: 100 ore for 6.0 cells", "on your account: 22.0 cells", "still with you: 200 ore", "no buoy noticed you"],
            log.Lines(200, 22_000));
        Assert.Equal("no ore left", log.Lines(0, 22_000)[4]);
    }

    [Fact]
    public void TheLatestThreeNoticingsStandLast()
    {
        var log = new EveningLog();
        log.Take(new Told((byte)ToldWhat.Sold, 1, 60));
        for (var i = 1; i <= 4; i++)
        {
            log.Take(Noticed(1, Channels.Sound), FromBuoy(0, 1_000 * i), 500, AtSix, i * 100_000L);
        }

        var lines = log.Lines(0, 60);
        Assert.Equal(7, lines.Count);
        Assert.Contains("20 m to the south", lines[4], StringComparison.Ordinal);
        Assert.Contains("40 m to the south", lines[6], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("00:00")]
    [InlineData("06:05")]
    [InlineData("18:04")]
    [InlineData("23:59")]
    public void TheFaceIsWhatParseReads(string face)
    {
        Assert.Equal(face, DayClock.Face(DayClock.Parse(face)));
        Assert.Equal(face, DayClock.Face(DayClock.Parse(face) + 9_999));
        Assert.Equal(face, DayClock.Face(DayClock.Parse(face) + DayClock.DayLengthMs));
    }
}
