using Gametest.Logic.Outposts;

namespace Gametest.Logic.Tests.Outposts;

public class DistressSignalTests
{
    [Fact]
    public void OneWakesInTownWithinReachOfItsLocker()
    {
        for (var player = 1; player <= 10; player++)
        {
            var (x, z) = DistressSignal.WakesAt(player);
            Assert.Equal(Zone.Town, Outpost.ZoneAt(x, z));
            Assert.True(Outpost.InReach(OutpostPlace.Locker, x, z), $"player {player} wakes out of reach of its locker");
            Assert.NotEqual(DistressSignal.WakesAt(player + 1), (x, z));
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => DistressSignal.WakesAt(0));
    }

    // Five in a row along the lockers, 1.2 m apart, round the place where one stands at them and on the lockers' side of
    // it: whoever wakes looks out over the yard, which lies east, with the lockers at its back.
    [Fact]
    public void TheyWakeInFivePlaces120CmApartBeforeTheLockers()
    {
        var locker = Outpost.Of(OutpostPlace.Locker);
        var places = Enumerable.Range(1, 5).Select(DistressSignal.WakesAt).OrderBy(p => p.ZCm).ToList();

        Assert.All(places, p => Assert.True(p.XCm == places[0].XCm && p.XCm < locker.XCm, $"{p}"));
        Assert.Equal([120, 120, 120, 120], places.Zip(places.Skip(1), (a, b) => b.ZCm - a.ZCm));
        Assert.Equal(locker.ZCm, places[2].ZCm);
        Assert.All(Enumerable.Range(1, 5), player => Assert.Equal(DistressSignal.WakesAt(player), DistressSignal.WakesAt(player + 5)));
    }
}
