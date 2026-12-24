using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;

namespace Gametest.Logic.Tests.Outposts;

// What the line of buoys costs, in the rules' own numbers.
public class BuoyLineTests
{
    private const int TwoToolsKg = 6;
    private const int WithHalfTheSiloKg = 26;

    private static double Apart(double x1, double z1, double x2, double z2) => Math.Sqrt(((x1 - x2) * (x1 - x2)) + ((z1 - z2) * (z1 - z2)));

    private static long HeardCm(Pace pace, int loadKg, bool night, Weather weather = Weather.Clear)
    {
        var strengths = FootSignature.Of(pace, GroundKind.Soft, loadKg);
        var conditions = Conditions.Of(night, weather);
        return Buoy.Test.Senses.Max(s => Sensing.ReachCm(strengths.Of(s.Channel), s.AcuityPercent, conditions.Of(s.Channel)));
    }

    [Fact]
    public void FourteenBuoysStandEvenlyOnSoftGroundInAStraightLine()
    {
        var line = BuoyLine.Buoys;

        Assert.Equal(14, line.Count);
        Assert.Equal(Enumerable.Range(BuoyLine.FirstId, 14), line.Select(b => (int)b.Id));
        foreach (var (a, b) in line.Zip(line.Skip(1)))
        {
            Assert.InRange(Apart(a.XCm, a.ZCm, b.XCm, b.ZCm), BuoyLine.GapCm - 150, BuoyLine.GapCm + 150);
        }

        Assert.All(line, b => Assert.True(Ground.SmallWorld.Passable(b.XCm, b.ZCm)));
        Assert.All(line, b => Assert.Equal(GroundKind.Soft, Ground.SmallWorld.KindAt(b.XCm, b.ZCm)));
        Assert.All(line, b => Assert.Equal(Zone.FreeLand, Outpost.ZoneAt(b.XCm, b.ZCm)));
        Assert.Equal(16, BuoyLine.WithWorld.Select(b => b.Id).Distinct().Count());
        Assert.DoesNotContain(null, BuoyLine.WithWorld);
    }

    [Theory]
    [InlineData(Pace.Walk, TwoToolsKg, false, Weather.Clear, true)]
    [InlineData(Pace.Walk, WithHalfTheSiloKg, false, Weather.Clear, true)]
    [InlineData(Pace.Run, TwoToolsKg, false, Weather.Clear, false)]
    [InlineData(Pace.Run, TwoToolsKg, false, Weather.Rain, true)]
    [InlineData(Pace.Walk, TwoToolsKg, true, Weather.Clear, true)]
    [InlineData(Pace.Walk, WithHalfTheSiloKg, true, Weather.Clear, false)]
    [InlineData(Pace.Stroll, WithHalfTheSiloKg, true, Weather.Clear, false)]
    [InlineData(Pace.Stroll, TwoToolsKg, true, Weather.Clear, true)]
    [InlineData(Pace.Creep, WithHalfTheSiloKg, true, Weather.Clear, true)]
    [InlineData(Pace.Walk, WithHalfTheSiloKg, true, Weather.Rain, true)]
    public void WhoSlipsThroughTheMiddleOfAGap(Pace pace, int loadKg, bool night, Weather weather, bool slips) =>
        Assert.Equal(slips, HeardCm(pace, loadKg, night, weather) < (BuoyLine.GapCm / 2) - 100);

    // The owner's decision of 24 December 2026: the stroll is a little quieter than the jog, and the line still hears it home with
    // half a silo after sunset. 25 is the lowest sound of which that is so.
    [Fact]
    public void AStrollHomeWithHalfASiloIsHeardInTheMiddleOfAGapAndNoLowerSoundWouldBe()
    {
        Assert.Equal(4_500, HeardCm(Pace.Stroll, WithHalfTheSiloKg, night: true));
        Assert.Equal(5_400, HeardCm(Pace.Walk, WithHalfTheSiloKg, night: true));
        Assert.Equal(1_500, HeardCm(Pace.Creep, WithHalfTheSiloKg, night: true));

        // One less on firm ground is one less here, and that is not heard at 44 m.
        var here = FootSignature.Of(Pace.Stroll, GroundKind.Soft, WithHalfTheSiloKg).Sound;
        Assert.True(Sensing.ReachCm(here, 100, Conditions.Of(true, Weather.Clear).Sound) >= BuoyLine.GapCm / 2);
        Assert.True(Sensing.ReachCm(here - 1, 100, Conditions.Of(true, Weather.Clear).Sound) < BuoyLine.GapCm / 2);
        Assert.Equal(here - 1, ((FootSignature.Of(Pace.Stroll, GroundKind.Firm, 0).Sound - 1) * 80 * 152 + 5_000) / 10_000);
    }

    [Fact]
    public void TheStraightWayGoesThroughTheMiddleOfAGap()
    {
        var gate = Outpost.Of(OutpostPlace.Gate);
        var nearest = Enumerable.Range(0, 1001)
            .Select(i => (X: Silo.XCm + ((gate.XCm - Silo.XCm) * i / 1000.0), Z: Silo.ZCm + ((gate.ZCm - Silo.ZCm) * i / 1000.0)))
            .Min(p => BuoyLine.Buoys.Min(b => Apart(p.X, p.Z, b.XCm, b.ZCm)));

        Assert.InRange(nearest, 4_250, 4_550);
    }

    [Fact]
    public void CreepingThroughCostsHalfAMinuteAndGoingRoundThree()
    {
        var walk = CarriedLoad.SpeedCmPerSecond(FootSpeeds.WalkCmPerSecond, WithHalfTheSiloKg * 1_000);
        var creep = CarriedLoad.SpeedCmPerSecond(FootSpeeds.CreepCmPerSecond, WithHalfTheSiloKg * 1_000);
        var heard = HeardCm(Pace.Walk, WithHalfTheSiloKg, night: true);
        var half = BuoyLine.GapCm / 2.0;
        var stretch = 2 * Math.Sqrt((heard * (double)heard) - (half * half));
        Assert.InRange((stretch / creep) - (stretch / walk), 30, 40);

        var gate = Outpost.Of(OutpostPlace.Gate);
        foreach (var (end, inner) in new[] { (BuoyLine.Buoys[0], BuoyLine.Buoys[1]), (BuoyLine.Buoys[^1], BuoyLine.Buoys[^2]) })
        {
            // By one corner, far enough past the last buoy that neither leg comes within its hearing.
            const double Past = 12_000.0 / BuoyLine.GapCm;
            var (x, z) = (end.XCm + ((end.XCm - inner.XCm) * Past), end.ZCm + ((end.ZCm - inner.ZCm) * Past));
            Assert.All(Enumerable.Range(0, 1001), i =>
            {
                var share = i / 1000.0;
                Assert.True(Apart(Silo.XCm + ((x - Silo.XCm) * share), Silo.ZCm + ((z - Silo.ZCm) * share), end.XCm, end.ZCm) > heard);
                Assert.True(Apart(gate.XCm + ((x - gate.XCm) * share), gate.ZCm + ((z - gate.ZCm) * share), end.XCm, end.ZCm) > heard);
            });
            var round = Apart(Silo.XCm, Silo.ZCm, x, z) + Apart(x, z, gate.XCm, gate.ZCm) - Apart(Silo.XCm, Silo.ZCm, gate.XCm, gate.ZCm);
            Assert.InRange(round / walk, 165, 195);
        }
    }

    [Theory]
    [InlineData(10, 0)]
    [InlineData(11, 1)]
    [InlineData(24, 14)]
    [InlineData(25, 0)]
    public void EachHasANumber(byte id, int number) => Assert.Equal(number, BuoyLine.NumberOf(id));
}
