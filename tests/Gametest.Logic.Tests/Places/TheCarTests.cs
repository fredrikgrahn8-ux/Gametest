using Gametest.Logic.Places;

namespace Gametest.Logic.Tests.Places;

public class TheCarTests
{
    private static readonly FightPlace Car = TheCar.Place;

    [Fact]
    public void ItsMiddleIsTheFrozenOneAndItsEdgeIs36MetresOut() =>
        Assert.Equal((-136_707, -40_336, 3_600), (Car.XCm, Car.ZCm, Car.EdgeCm));

    // In centimetres from the middle: x, z, wide along x, deep along z, high.
    [Fact]
    public void ItIsTheThirteen()
    {
        (string, int, int, int, int, int, Cover)[] thirteen =
        [
            ("K1", -500, 1_400, 800, 420, 340, Cover.Solid),
            ("K2", 500, -1_500, 800, 420, 340, Cover.Solid),
            ("M", 0, 0, 120, 320, 125, Cover.Solid),
            ("W1", -1_250, -100, 120, 240, 110, Cover.Thin),
            ("E1", 1_250, 100, 120, 240, 110, Cover.Thin),
            ("N1", 700, 1_000, 300, 80, 115, Cover.Thin),
            ("S1", -700, -1_000, 300, 80, 115, Cover.Thin),
            ("B1", 1_900, 1_400, 240, 120, 110, Cover.Thin),
            ("B2", -1_900, -1_400, 240, 120, 110, Cover.Thin),
            ("NW", -2_100, 800, 120, 240, 110, Cover.Thin),
            ("SE", 2_100, -800, 120, 240, 110, Cover.Thin),
            ("N2", 400, 2_500, 240, 120, 110, Cover.Thin),
            ("S2", -400, -2_500, 240, 120, 110, Cover.Thin),
        ];
        Assert.Equal(thirteen, Car.Things.Select(FromTheMiddle));
    }

    [Fact]
    public void EveryRuleHolds() =>
        Assert.Empty(PlaceRules.All.SelectMany(rule => rule.Value(Car).Select(fault => $"{rule.Key}: {fault}")));

    [Fact]
    public void TheSpotsAre27Metres70Apart()
    {
        Assert.Equal((Car.XCm - 1_380, Car.ZCm - 100), Car.A);
        Assert.Equal((Car.XCm + 1_380, Car.ZCm + 100), Car.B);
        Assert.InRange((int)Math.Sqrt(Math.Pow(Car.B.XCm - Car.A.XCm, 2) + Math.Pow(Car.B.ZCm - Car.A.ZCm, 2)), 2_766, 2_768);
    }

    // Neither side has the better end. The two halves lie as they fell, and one of them a metre further out.
    [Fact]
    public void ItIsTheSameTurnedHalfAround()
    {
        var things = Car.Things.Select(FromTheMiddle).ToList();
        Assert.Equal(13, things.Count);
        foreach (var thing in things.Where(t => t.Name is not ("K1" or "K2")))
        {
            Assert.Contains(things, t => (t with { Name = thing.Name }) == (thing with { XCm = -thing.XCm, ZCm = -thing.ZCm }));
        }

        var (one, other) = (things.Single(t => t.Name == "K1"), things.Single(t => t.Name == "K2"));
        Assert.Equal((one.WideCm, one.DeepCm, one.HighCm, one.Cover), (other.WideCm, other.DeepCm, other.HighCm, other.Cover));
        Assert.True(Math.Sqrt(Math.Pow(one.XCm + other.XCm, 2) + Math.Pow(one.ZCm + other.ZCm, 2)) <= 100);
    }

    private static (string Name, int XCm, int ZCm, int WideCm, int DeepCm, int HighCm, Cover Cover) FromTheMiddle(StandingThing thing)
    {
        var on = thing.Solid.On;
        return (thing.Name, ((on.MinXCm + on.MaxXCm) / 2) - Car.XCm, ((on.MinZCm + on.MaxZCm) / 2) - Car.ZCm,
            on.MaxXCm - on.MinXCm, on.MaxZCm - on.MinZCm, thing.Solid.HeightCm, thing.Cover);
    }
}
