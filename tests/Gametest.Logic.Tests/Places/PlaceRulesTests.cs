using Gametest.Logic.Places;

namespace Gametest.Logic.Tests.Places;

/// <summary>Each rule of a good place is red on the Car with one fault planted in it, so that none is green for nothing.</summary>
public class PlaceRulesTests
{
    private static readonly FightPlace Car = TheCar.Place;

    // What is planted, the rule that must say so, words that it must say it with, and the change itself. Centimetres from the middle.
    private static readonly (string Fault, string Rule, string Says, Func<FightPlace> Planted)[] Faults =
    [
        ("B is 31 m from A", nameof(PlaceRules.SpotsApart), "A and B are 3100 cm apart", () => Car with { B = (Car.A.XCm + 3_100, Car.A.ZCm) }),
        ("B is 19 m from A", nameof(PlaceRules.SpotsApart), "A and B are 1900 cm apart", () => Car with { B = (Car.A.XCm + 1_900, Car.A.ZCm) }),
        ("a half hides A from B", nameof(PlaceRules.SpotsApart), "K1, 340 cm high, hides", () => Moved("K1", 0, 0)),

        ("W1 is 170 cm high", nameof(PlaceRules.NoHalfHeights), "W1 is 170 cm high", () => High("W1", 170)),

        ("M is away", nameof(PlaceRules.SomethingSolidInTheMiddle), "in the middle", () => Without("M")),
        ("M is thin", nameof(PlaceRules.SomethingSolidInTheMiddle), "in the middle", () => Covering("M", Cover.Thin)),
        ("M is 135 cm high", nameof(PlaceRules.SomethingSolidInTheMiddle), "M is 135 cm high", () => High("M", 135)),
        ("M is 50 cm wide", nameof(PlaceRules.SomethingSolidInTheMiddle), "M is 125 cm high, 5", () => Placed("M", 0, 0, 50, 50)),
        ("M is 15.2 m from A", nameof(PlaceRules.SomethingSolidInTheMiddle), "1520 and 1180 cm from A and B", () => Placed("M", 170, 0, 60, 320)),
        ("M is 4.4 m nearer B", nameof(PlaceRules.SomethingSolidInTheMiddle), "1480 and 1040 cm from A and B", () => Placed("M", 220, 0, 240, 320)),

        ("W1 is away", nameof(PlaceRules.ThinAtHand), "A has nothing thin", () => Without("W1")),
        ("E1 is solid", nameof(PlaceRules.ThinAtHand), "B has nothing thin", () => Covering("E1", Cover.Solid)),
        ("W1 is 90 cm high", nameof(PlaceRules.ThinAtHand), "A has nothing thin", () => High("W1", 90)),

        ("K1 is between the spots", nameof(PlaceRules.NothingHighBetween), "K1 is 340 cm high", () => Moved("K1", 0, 0)),

        ("a crate 170 cm high is 1 m before A", nameof(PlaceRules.WhoSeesIsSeen), "crate, 170 cm high,", () => With(Crate(-1_220, -100, 120, 240, 170))),
        ("S2 is 170 cm high", nameof(PlaceRules.WhoSeesIsSeen), "S2, 170 cm high,", () => High("S2", 170)),

        ("K2 is 8 m from B", nameof(PlaceRules.NothingSolidAtHand), "K2 is 800 cm from B", () => Moved("K2", 1_380, 100 - 800 - 210)),

        ("M is 5 m from W1", nameof(PlaceRules.OpenGroundToCross), "M is 500 cm from W1", () => Moved("M", -1_190 + 500 + 60, 0)),

        ("B1 is solid", nameof(PlaceRules.ThinOutermost), "B1 is solid", () => Covering("B1", Cover.Solid)),
        ("NW is 12.8 m out", nameof(PlaceRules.ThinOutermost), "toward -x and +z", () => Moved("NW", -1_000, 800)),

        ("N1 is on K1", nameof(PlaceRules.NothingOverlaps), "K1 and N1 are 0 cm apart", () => Moved("N1", -500, 1_400)),
        ("N2 is 1 m from K1", nameof(PlaceRules.NothingOverlaps), "K1 and N2 are 100 cm apart", () => Moved("N2", -500, 1_610 + 100 + 60)),
        ("S2 is over the edge", nameof(PlaceRules.NothingOverlaps), "S2 reaches", () => Moved("S2", 0, -3_560)),
    ];

    /// <summary>The faults, by what is planted.</summary>
    public static TheoryData<string> Planted => [.. Faults.Select(f => f.Fault)];

    [Theory]
    [MemberData(nameof(Planted))]
    public void APlantedFaultIsSeen(string fault)
    {
        var (_, rule, says, planted) = Faults.Single(f => f.Fault == fault);
        Assert.Contains(PlaceRules.All[rule](planted()), said => said.Contains(says, StringComparison.Ordinal));
    }

    [Fact]
    public void ThereAreTenRulesAndEachHasItsFault()
    {
        Assert.Equal(10, PlaceRules.All.Count);
        Assert.Equal(PlaceRules.All.Keys, Faults.Select(f => f.Rule).Distinct());
    }

    private static FightPlace Without(string name) => Car with { Things = [.. Car.Things.Where(t => t != Named(name))] };

    private static FightPlace With(StandingThing thing) => Car with { Things = [.. Car.Things, thing] };

    private static FightPlace High(string name, int heightCm) => Changed(name, t => t with { Solid = t.Solid with { HeightCm = heightCm } });

    private static FightPlace Covering(string name, Cover cover) => Changed(name, t => t with { Solid = t.Solid with { By = cover } });

    private static FightPlace Moved(string name, int xCm, int zCm)
    {
        var on = Named(name).Solid.On;
        return Placed(name, xCm, zCm, on.MaxXCm - on.MinXCm, on.MaxZCm - on.MinZCm);
    }

    private static FightPlace Placed(string name, int xCm, int zCm, int wideCm, int deepCm) =>
        Changed(name, t => t with { Solid = Crate(xCm, zCm, wideCm, deepCm, t.Solid.HeightCm).Solid with { By = t.Cover } });

    private static FightPlace Changed(string name, Func<StandingThing, StandingThing> change)
    {
        var changed = Named(name);
        return Car with { Things = [.. Car.Things.Select(t => t == changed ? change(t) : t)] };
    }

    private static StandingThing Named(string name) => Car.Things.Single(t => t.Name == name);

    private static StandingThing Crate(int xCm, int zCm, int wideCm, int deepCm, int highCm) =>
        new("crate", new Solid(
            new Obstacle(
                Car.XCm + xCm - (wideCm / 2), Car.ZCm + zCm - (deepCm / 2), Car.XCm + xCm + (wideCm / 2), Car.ZCm + zCm + (deepCm / 2)),
            highCm, Cover.Thin));
}
