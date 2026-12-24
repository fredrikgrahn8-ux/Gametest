using Gametest.Logic;
using Gametest.Logic.Outposts;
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
        Assert.Equal("18:04: the ridge buoy saw you, 100 m to the west of it, with no ore", new EveningLog().Take(Noticed(2, Channels.Heat), new State(Buoy.Ridge.XCm - 10_000, Buoy.Ridge.ZCm, 0), 0, AtSix, 100));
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
        Assert.Null(log.Sum);

        log.Take(new Told((byte)ToldWhat.Delivered, 100, 8_000, 300));
        log.Take(new Told((byte)ToldWhat.Delivered, 100, 8_000, 200));
        log.Take(new Told((byte)ToldWhat.Sold, 100, 6_000));

        Assert.Equal(new Rules.Gui.EveningSum(300, 22_000, 0, null), log.Sum);
        Assert.Equal(
            ["THE EVENING SO FAR", "the order: 200 of 600 ore for 16.0 cells", "the buyer: 100 ore for 6.0 cells", "on your account: 22.0 cells", "still with you: 200 ore", "no buoy noticed you"],
            log.Lines(200, 22_000));
        Assert.Equal("no ore left", log.Lines(0, 22_000)[4]);
    }

    [Fact]
    public void WhatWentToAnothersOrderIsToldAsTheirsAndWhatCameToOnesOwnAsOnesOwn()
    {
        var helper = new EveningLog();
        helper.Take(new Told((byte)ToldWhat.OrderIsNow, Player: 1));
        Assert.False(helper.HasTraded);
        helper.Take(new Told((byte)ToldWhat.DeliveredFor, 100, 8_000, 500, 1));
        helper.Take(new Told((byte)ToldWhat.DeliveredFor, 50, 4_000, 450, 1));
        Assert.Equal(["THE EVENING SO FAR", "to player 1's order: 150 ore, 12.0 cells to player 1", "on your account: 0.0 cells"], helper.Lines(0, 0).Take(3));

        var taker = new EveningLog();
        taker.Take(new Told((byte)ToldWhat.DeliveredForYou, 100, 8_000, 500, 2));
        Assert.Equal("the order: 100 of 600 ore for 8.0 cells", taker.Lines(0, 8_000)[1]);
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
        Assert.Equal(8, lines.Count);
        Assert.Equal("the buoys noticed you 4 times:", lines[4]);
        Assert.Contains("20 m to the south", lines[5], StringComparison.Ordinal);
        Assert.Contains("40 m to the south", lines[7], StringComparison.Ordinal);
    }

    [Fact]
    public void AGapInTheLineIsOneNoticingAndTheNextPlaceAnother()
    {
        var log = new EveningLog();
        log.Take(new Told((byte)ToldWhat.Sold, 1, 60));
        log.Take(Noticed(1, Channels.Sound), FromBuoy(0, 3_800), 500, AtSix, 0);
        Assert.Equal("the buoys noticed you once:", log.Lines(0, 60)[4]);

        var at = new State(BuoyLine.Buoys[7].XCm, BuoyLine.Buoys[7].ZCm + 4_400, 0);
        Assert.StartsWith("18:04: line buoy 8 heard you", log.Take(new You(100, 0, 0, [new SensorNotice(17, 2), new SensorNotice(18, 2)]), at, 500, AtSix, 60_000), StringComparison.Ordinal);
        Assert.Null(log.Take(new You(100, 0, 0, [new SensorNotice(18, 2)]), at, 500, AtSix, 61_000));
        Assert.Equal(2, log.Noticed);
        Assert.Equal("the buoys noticed you twice:", log.Lines(0, 60)[4]);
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
