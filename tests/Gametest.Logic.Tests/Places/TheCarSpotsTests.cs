using System.Globalization;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Places;
using Xunit.Abstractions;

namespace Gametest.Logic.Tests.Places;

/// <summary>
/// The ten spots at the Car that one who keeps watch can get behind: where they stand, that the straight ways from his round
/// to them and back are clear on the small world's own ground, and what they cover from. Sight is asked on level ground.
/// </summary>
public class TheCarSpotsTests(ITestOutputHelper output)
{
    private const int OutCm = 60;

    private static readonly bool[] BothWays = [false, true];
    private static readonly int[] FarOffCm = [1_200, 1_800, 2_400];

    private static readonly CoverReach Reach = new(150, 75);
    private static readonly FightPlace Car = TheCar.Place;
    private static readonly Ground Land = Ground.SmallWorld;
    private static readonly Solid[] Solids = [.. Car.Things.Select(t => t.Solid)];
    private static readonly Obstacle[] Obstacles = [.. Solids.Select(s => s.On)];

    // From the middle, in centimetres.
    private static readonly (string Name, int XCm, int ZCm, int[] Legs)[] Planned =
    [
        ("E1", 1_370, 100, [0, 7]),
        ("W1", -1_370, -100, [3, 4]),
        ("N1", 700, 1_100, [1]),
        ("S1", -700, -1_100, [5]),
        ("N2", 400, 2_380, [0, 1, 2]),
        ("S2", -400, -2_380, [4, 5, 6]),
        ("B1", 1_720, 1_400, [0, 1, 7]),
        ("B2", -1_720, -1_400, [3, 4, 5]),
        ("NW", -1_980, 800, [3, 4]),
        ("SE", 1_980, -800, [0, 7]),
    ];

    /// <summary>The names of the ten.</summary>
    public static TheoryData<string> Names => [.. Planned.Select(p => p.Name)];

    [Fact]
    public void ThereAreTenAndTheyStandWhereThePlanSays()
    {
        Assert.Equal(10, TheCar.Spots.Count);
        Assert.Equal(Planned.Select(p => (p.Name, Car.XCm + p.XCm, Car.ZCm + p.ZCm)), TheCar.Spots.Select(s => (s.Name, s.XCm, s.ZCm)));
        Assert.Equal(Planned.Select(p => p.Legs), TheCar.Spots.Select(s => s.Legs));
        Assert.Equal((-135_337, -40_236), At(Named("E1")));
        Assert.Equal((-138_687, -39_536), At(Named("NW")));
    }

    [Fact]
    public void EachStandsSixtyCentimetresFromItsThing()
    {
        Assert.NotEmpty(TheCar.Spots);
        foreach (var spot in TheCar.Spots)
        {
            Assert.Equal(OutCm, AwayCm(ThingAt(spot).On, spot.XCm, spot.ZCm));
            Assert.All(
                Car.Things.Where(t => t.Name != spot.Name),
                other => Assert.True(AwayCm(other.Solid.On, spot.XCm, spot.ZCm) >= 800, $"{spot.Name}: {other.Name}"));
        }
    }

    [Fact]
    public void EveryWayThereAndBackIsClear()
    {
        var ways = Ways().ToList();
        Assert.NotEmpty(ways);
        var faults =
            from way in ways
            from back in BothWays
            from step in back ? JoggedWay.Steps(way.To, way.From) : JoggedWay.Steps(way.From, way.To)
            let verdict = StepCheck.Check(
                Land, step.From.XCm, step.From.ZCm, step.To.XCm, step.To.ZCm, 1, JoggedWay.ClientTurnsPerSecond, FootSpeeds.WalkCmPerSecond, Obstacles)
            where verdict != StepVerdict.Taken
            select $"{way.Spot} and leg {way.Leg}{(back ? ", back" : "")}, {step.From} to {step.To}: {verdict}";
        Assert.Empty(faults);
    }

    // Driven out he runs from where he stands, which may be a little beside the spot, to an end of any leg that it serves.
    [Fact]
    public void EveryWayToTheEndOfALegIsClearFromBesideTheSpotToo()
    {
        const int beside = OpponentCover.ThereCm;
        var corners = TheCar.Watch.Corners;
        var ways =
            (from spot in TheCar.Spots
             from end in spot.Legs.SelectMany(leg => new[] { leg, (leg + 1) % corners.Count }).Distinct()
             from x in new[] { -beside, 0, beside }
             from z in new[] { -beside, 0, beside }
             select (spot.Name, End: end, From: (XCm: spot.XCm + x, ZCm: spot.ZCm + z))).ToList();
        Assert.Equal(32 * 9, ways.Count);
        var faults =
            from way in ways
            from step in JoggedWay.Steps(way.From, corners[way.End])
            let verdict = StepCheck.Check(
                Land, step.From.XCm, step.From.ZCm, step.To.XCm, step.To.ZCm, 1, JoggedWay.ClientTurnsPerSecond, FootSpeeds.WalkCmPerSecond, Obstacles)
            where verdict != StepVerdict.Taken
            select $"{way.Name} to corner {way.End} from {way.From}, {step.From} to {step.To}: {verdict}";
        Assert.Empty(faults);
    }

    [Fact]
    public void NoWayComesNearerThanHalfAMetre()
    {
        var nearest = Ways()
            .GroupBy(way => (way.Spot, way.Leg))
            .Select(ways => (ways.Key.Spot, ways.Key.Leg, Least: ways.Select(NearestOn).MinBy(n => n.Cm)))
            .ToList();
        Assert.NotEmpty(nearest);
        foreach (var (spot, leg, least) in nearest)
        {
            output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{spot} and leg {leg}: nearest {least.Thing} at {least.Cm:0.0} cm"));
        }

        Assert.All(nearest, n => Assert.True(n.Least.Cm >= 50, $"{n.Spot} and leg {n.Leg}: {n.Least.Thing} at {n.Least.Cm:0.0} cm"));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void ItCoversFromTheOtherSideOfItsThing(string name)
    {
        var spot = Named(name);
        var on = ThingAt(spot).On;

        // The step from him to the side of his thing, and the same way on until it is 15 m.
        var (acrossX, acrossZ) = (Math.Clamp(spot.XCm, on.MinXCm, on.MaxXCm) - spot.XCm, Math.Clamp(spot.ZCm, on.MinZCm, on.MaxZCm) - spot.ZCm);
        const int times = 1_500 / OutCm;
        Assert.Equal(Covered.Thin, CoveredFrom(spot.XCm + (acrossX * times), spot.ZCm + (acrossZ * times), spot));
        Assert.Equal(Covered.Open, CoveredFrom(spot.XCm - (acrossX * times), spot.ZCm - (acrossZ * times), spot));
    }

    [Fact]
    public void FromMostPlacesHeStandsInTheOpen()
    {
        Assert.NotEmpty(TheCar.Spots);
        foreach (var spot in TheCar.Spots)
        {
            var seen = PlacesAround(spot).Select(p => CoveredFrom(p.XCm, p.ZCm, spot)).ToList();
            var (open, thin, solid, hidden) = (Share(Covered.Open), Share(Covered.Thin), Share(Covered.Solid), Share(Covered.Hidden));
            var says = string.Create(
                CultureInfo.InvariantCulture,
                $"{spot.Name}: of {seen.Count} places {open:0} % open, {thin:0} % thin, {solid:0} % solid, {hidden:0} % hidden");
            output.WriteLine(says);
            Assert.True(open >= 50 && solid == 0 && hidden <= 15, says);

            double Share(Covered by) => 100.0 * seen.Count(s => s == by) / seen.Count;
        }
    }

    [Fact]
    public void TheBrakeShoeIsNotHis()
    {
        var shoe = Car.Things.Single(t => t.Name == "M").Solid.On;
        Assert.NotEmpty(TheCar.Spots);
        Assert.All(TheCar.Spots, spot => Assert.True(AwayCm(shoe, spot.XCm, spot.ZCm) > 300, spot.Name));
    }

    // From each half metre of each of a spot's legs, and from both ends of the leg.
    private static IEnumerable<(string Spot, int Leg, (int XCm, int ZCm) From, (int XCm, int ZCm) To)> Ways() =>
        from spot in TheCar.Spots
        from leg in spot.Legs
        from place in PlacesOn(leg)
        select (spot.Name, leg, place, At(spot));

    private static IEnumerable<(int XCm, int ZCm)> PlacesOn(int leg)
    {
        var corners = TheCar.Watch.Corners;
        var (from, to) = (corners[leg], corners[(leg + 1) % corners.Count]);
        var lengthCm = LengthCm(from, to);
        for (var cm = 0; cm < lengthCm; cm += 50)
        {
            yield return RoundWalk.At(TheCar.Watch, new(leg, cm));
        }

        yield return to;
    }

    // The nearest that a way comes to any thing, asked at least each centimetre of it.
    private static (double Cm, string Thing) NearestOn((string Spot, int Leg, (int XCm, int ZCm) From, (int XCm, int ZCm) To) way)
    {
        var parts = (int)Math.Ceiling(LengthCm(way.From, way.To));
        var least = (Cm: double.MaxValue, Thing: "");
        for (var part = 0; part <= parts; part++)
        {
            var x = way.From.XCm + ((double)(way.To.XCm - way.From.XCm) * part / parts);
            var z = way.From.ZCm + ((double)(way.To.ZCm - way.From.ZCm) * part / parts);
            foreach (var thing in Car.Things)
            {
                var cm = AwayCm(thing.Solid.On, x, z);
                least = cm < least.Cm ? (cm, thing.Name) : least;
            }
        }

        return least;
    }

    // 72 ways round at 12, 18 and 24 m: those inside the place where a body can stand.
    private static IEnumerable<(int XCm, int ZCm)> PlacesAround(CoverSpot spot) =>
        from offCm in FarOffCm
        from way in Enumerable.Range(0, 72)
        let turned = Math.SinCos(way * 5 * Math.PI / 180)
        let at = (XCm: spot.XCm + Whole(offCm * turned.Cos), ZCm: spot.ZCm + Whole(offCm * turned.Sin))
        where LengthCm(at, (Car.XCm, Car.ZCm)) <= Car.EdgeCm && Obstacles.All(thing => AwayCm(thing, at.XCm, at.ZCm) >= 30)
        select at;

    private static Covered CoveredFrom(int xCm, int zCm, CoverSpot spot) =>
        CoverRule.Between(null, xCm, zCm, spot.XCm, spot.ZCm, Solids, Reach).By;

    private static CoverSpot Named(string name) => TheCar.Spots.Single(s => s.Name == name);

    private static (int XCm, int ZCm) At(CoverSpot spot) => (spot.XCm, spot.ZCm);

    private static Solid ThingAt(CoverSpot spot) => Car.Things.Single(t => t.Name == spot.Name).Solid;

    private static int Whole(double cm) => (int)Math.Round(cm, MidpointRounding.AwayFromZero);

    private static double AwayCm(Obstacle on, double xCm, double zCm) =>
        Length(xCm - Math.Clamp(xCm, on.MinXCm, on.MaxXCm), zCm - Math.Clamp(zCm, on.MinZCm, on.MaxZCm));

    private static double LengthCm((int XCm, int ZCm) from, (int XCm, int ZCm) to) => Length(to.XCm - from.XCm, to.ZCm - from.ZCm);

    private static double Length(double xCm, double zCm) => Math.Sqrt((xCm * xCm) + (zCm * zCm));
}
