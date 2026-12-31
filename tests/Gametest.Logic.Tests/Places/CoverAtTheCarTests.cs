using Gametest.Logic.Places;

namespace Gametest.Logic.Tests.Places;

/// <summary>
/// What stands between two at the Car. Places are in centimetres from its middle: on level ground, or on the small world's own.
/// </summary>
public class CoverAtTheCarTests
{
    private static readonly CoverReach Reach = new(150, 75);
    private static readonly FightPlace Car = TheCar.Place;
    private static readonly Ground Land = Ground.SmallWorld;
    private static readonly Solid[] InTheWorld = [.. Car.Things.Select(t => t.Solid)];
    private static readonly Solid[] OnTheLevel = [.. InTheWorld.Select(s => Moved(s, -Car.XCm, -Car.ZCm))];

    /// <summary>The names of the eleven that one sees over.</summary>
    public static TheoryData<string> Low => [.. Car.Things.Select(t => t.Name).Where(n => n is not ("K1" or "K2"))];

    // The two halves and the brake shoe are solid, and all the cargo is thin.
    [Fact]
    public void EachThingCoversByTheKindItsListSays() =>
        Assert.Equal(["K1", "K2", "M"], Car.Things.Where(t => t.Solid.By == Cover.Solid).Select(t => t.Name).Order());

    [Theory]
    [InlineData(600, -100, -1_370, -100, Covered.Thin, "W1")]
    [InlineData(-1_370, -100, 600, -100, Covered.Open, null)]
    [InlineData(1_800, 0, -120, 0, Covered.Solid, "M")]
    [InlineData(-120, 0, 1_800, 0, Covered.Open, null)]
    public void WhatStandsCloseInFrontCoversByItsKind(int fromX, int fromZ, int toX, int toZ, Covered by, string? thing)
    {
        var stood = Between(fromX, fromZ, toX, toZ);
        Assert.Equal((by, thing), (stood.By, stood.Thing < 0 ? null : Car.Things[stood.Thing].Name));
    }

    [Theory]
    [InlineData(600, -100, -1_460, Covered.Thin)]
    [InlineData(600, -100, -1_461, Covered.Open)]
    [InlineData(1_800, 0, -210, Covered.Solid)]
    [InlineData(1_800, 0, -211, Covered.Open)]
    public void TooFarBehindItIsNoCover(int fromX, int z, int toX, Covered by) =>
        Assert.Equal(by, Between(fromX, z, toX, z).By);

    [Fact]
    public void ComeUpToItAndItIsNoUse()
    {
        for (var x = 800; x > 60; x--)
        {
            Assert.Equal(x >= 211 ? Covered.Solid : Covered.Open, Between(x, 0, -120, 0).By);
        }
    }

    [Fact]
    public void TwoAtTheSameLowThingAreBothInTheOpen() => AssertBothWays(Covered.Open, 120, 60, -120, -60);

    [Fact]
    public void AHullHidesBothWays() => AssertBothWays(Covered.Hidden, -500, 2_600, -500, 1_130);

    [Theory]
    [InlineData(1_200, Covered.Open, Covered.Open)]
    [InlineData(1_210, Covered.Solid, Covered.Open)]
    [InlineData(1_250, Covered.Solid, Covered.Open)]
    [InlineData(1_290, Covered.Solid, Covered.Open)]
    [InlineData(1_291, Covered.Hidden, Covered.Hidden)]
    public void AtTheCornerHeSeesAllAndIsHitByAPart(int z, Covered at, Covered back)
    {
        Assert.Equal(at, Between(1_000, 600, -960, z).By);
        Assert.Equal(back, Between(-960, z, 1_000, 600).By);
    }

    // 75 cm to the south the way is free there too, but the corner that it goes past is six metres from him.
    [Fact]
    public void ACornerFartherOffIsNoCorner()
    {
        Assert.Equal(Covered.Open, Between(-4_000, 1_500, -310, 1_130).By);
        AssertBothWays(Covered.Hidden, -4_000, 1_500, -280, 1_130);
    }

    // Aside of him there is inside the hull.
    [Fact]
    public void NobodySeesThroughTheHullAtItsFarEnd()
    {
        AssertBothWays(Covered.Hidden, -1_300, 1_900, -170, 1_160);
        AssertBothWays(Covered.Hidden, -4_000, 1_500, -230, 1_130);
    }

    [Fact]
    public void WhoIsSeenPastAHullIsSeenByALineThatCrossesNone()
    {
        var random = new Random(75);
        var seen = 0;
        for (var pair = 0; pair < 100_000; pair++)
        {
            var (one, other) = (SpotAtAHull(random), Spot(random));
            if (!IsStopped(null, OnTheLevel, one, other) || Between(one.X, one.Z, other.X, other.Z).By == Covered.Hidden)
            {
                continue;
            }

            seen++;
            Assert.True(CrossesNone(one, other, 75) || CrossesNone(one, other, -75), $"{one} {other}");
        }

        Assert.True(seen > 1_000, $"{seen}");

        // In steps of a centimetre along the line, moved so far to its side. Half a centimetre inside is a touch.
        static bool CrossesNone((int X, int Z) one, (int X, int Z) other, double asideCm)
        {
            double wayX = other.X - one.X, wayZ = other.Z - one.Z;
            var length = Math.Sqrt((wayX * wayX) + (wayZ * wayZ));
            for (var along = 0.0; along <= length; along++)
            {
                var x = one.X + (((wayX * along) - (wayZ * asideCm)) / length);
                var z = one.Z + (((wayZ * along) + (wayX * asideCm)) / length);
                foreach (var (on, high, _) in OnTheLevel)
                {
                    // Nobody's line is lower than 150 cm on level ground, and here nothing is between that and 200.
                    if (high > 150 && x > on.MinXCm + 0.5 && x < on.MaxXCm - 0.5 && z > on.MinZCm + 0.5 && z < on.MaxZCm - 0.5)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }

    [Fact]
    public void AtTheCarTheGroundPartsNobodyWhoFights()
    {
        var random = new Random(36);
        List<string> parted = [];
        for (var pair = 0; pair < 20_000; pair++)
        {
            var (one, other) = (Spot(random), Spot(random));
            if (OnTheGround([], one, other).Thing == -2)
            {
                parted.Add($"{one} {other}");
            }
        }

        Assert.True(parted.Count == 0, $"{parted.Count}: {string.Join("; ", parted.Take(20))}");
    }

    [Fact]
    public void TwoRoundTheSameCornerAreBothInTheOpen()
    {
        Assert.True(IsStopped(null, OnTheLevel, (-960, 1_240), (-800, 1_130)));
        AssertBothWays(Covered.Open, -960, 1_240, -800, 1_130);
    }

    [Fact]
    public void WhoeverStandsInsideItIsNotHidden()
    {
        AssertBothWays(Covered.Open, -500, 2_600, -500, 1_400);
        AssertBothWays(Covered.Open, -300, 1_300, -500, 1_400);

        // But he is no way round for the other half: from inside the one it hides him as from anywhere.
        AssertBothWays(Covered.Hidden, -500, 1_400, 500, -1_800);
    }

    [Fact]
    public void OnGivenPlacesHiddenIsHiddenBothWays()
    {
        var random = new Random(100_000);
        var (hidden, corners) = (0, 0);
        for (var pair = 0; pair < 50_000; pair++)
        {
            Ask(InTheWorld, SpotAtAHull(random), Spot(random));
        }

        for (var place = 0; place < 50; place++)
        {
            var twelve = Enumerable.Range(0, 12).Select(_ => Any(random)).ToArray();
            for (var pair = 0; pair < 1_000; pair++)
            {
                Ask(twelve, Spot(random), Spot(random));
            }
        }

        Assert.True(hidden > 10_000 && corners > 1_000, $"{hidden} {corners}");

        void Ask(Solid[] things, (int X, int Z) one, (int X, int Z) other)
        {
            var (there, back) = (OnTheGround(things, one, other), OnTheGround(things, other, one));
            Assert.True((there.By == Covered.Hidden) == (back.By == Covered.Hidden), $"{one} {other}: {there}, {back}");
            hidden += there.By == Covered.Hidden ? 1 : 0;
            corners += there.By != Covered.Hidden && IsStopped(Land, things, InWorld(one), InWorld(other)) ? 1 : 0;
        }

        static Solid Any(Random random)
        {
            var (x, z) = InWorld((random.Next(-2_000, 1_601), random.Next(-2_000, 1_601)));
            return new(
                new Obstacle(x, z, x + random.Next(50, 401), z + random.Next(50, 401)), random.Next(50, 401),
                random.Next(2) == 0 ? Cover.Thin : Cover.Solid);
        }
    }

    [Theory]
    [MemberData(nameof(Low))]
    public void OnTheRealGroundEachLowThingIsSeenOver(string name)
    {
        var thing = Car.Things.Single(t => t.Name == name).Solid;
        foreach (var (spot, way) in SpotsBeside(Moved(thing, -Car.XCm, -Car.ZCm).On))
        {
            foreach (var off in new[] { 500, 1_500, 4_000 })
            {
                var from = (spot.X + (off * way.X), spot.Z + (off * way.Z));
                Assert.False(IsHiddenByIt(from, spot), $"{name}: {spot} from {from}");
                Assert.False(IsHiddenByIt(spot, from), $"{name}: {from} from {spot}");

                // And it is seen over, not past a corner that is close by.
                var ((oneX, oneZ), (otherX, otherZ)) = (InWorld(from), InWorld(spot));
                Assert.True(Sightline.PassesBothWays(Land, oneX, oneZ, otherX, otherZ, thing.On, thing.HeightCm, endsInside: false), $"{name}: {spot} from {from}");
            }
        }

        bool IsHiddenByIt((int, int) from, (int, int) to) => OnTheGround([thing], from, to) is { By: Covered.Hidden, Thing: 0 };
    }

    [Fact]
    public void EachSpotBesideAThingCoversAsTheThingSays()
    {
        var spots = 0;
        foreach (var (thing, number) in OnTheLevel.Select((t, i) => (t, i)))
        {
            var says = thing.HeightCm > 200 ? Covered.Hidden : thing.By == Cover.Thin ? Covered.Thin : Covered.Solid;
            foreach (var (spot, way) in SpotsBeside(thing.On))
            {
                spots++;
                var stood = Between(spot.X + (1_500 * way.X), spot.Z + (1_500 * way.Z), spot.X, spot.Z);
                Assert.True((says, number) == (stood.By, stood.Thing), $"{Car.Things[number].Name}, {spot}: {stood}");
            }
        }

        Assert.Equal(52, spots);
    }

    [Fact]
    public void OtherFiguresGiveOtherPlaces()
    {
        var closer = new CoverReach(100, 30);
        Assert.Equal(Covered.Thin, At(600, -100, -1_410, -100));
        Assert.Equal(Covered.Open, At(600, -100, -1_411, -100));
        Assert.Equal(Covered.Solid, At(1_000, 600, -960, 1_241));
        Assert.Equal(Covered.Hidden, At(1_000, 600, -960, 1_242));

        Covered At(int fromX, int fromZ, int toX, int toZ) => CoverRule.Between(null, fromX, fromZ, toX, toZ, OnTheLevel, closer).By;
    }

    private static Stood Between(int fromX, int fromZ, int toX, int toZ) =>
        CoverRule.Between(null, fromX, fromZ, toX, toZ, OnTheLevel, Reach);

    private static void AssertBothWays(Covered by, int x, int z, int otherX, int otherZ) =>
        Assert.Equal((by, by), (Between(x, z, otherX, otherZ).By, Between(otherX, otherZ, x, z).By));

    private static Stood OnTheGround(Solid[] things, (int, int) from, (int, int) to)
    {
        var ((fromX, fromZ), (toX, toZ)) = (InWorld(from), InWorld(to));
        return CoverRule.Between(Land, fromX, fromZ, toX, toZ, things, Reach);
    }

    // By today's own line, from the one or from the other.
    private static bool IsStopped(Ground? ground, Solid[] things, (int X, int Z) one, (int X, int Z) other) => things.Any(t =>
        !Sightline.Passes(ground, one.X, one.Z, other.X, other.Z, t.On, t.HeightCm)
        || !Sightline.Passes(ground, other.X, other.Z, one.X, one.Z, t.On, t.HeightCm));

    // 60 cm out from the middle of each side, and which way it is from there straight across the thing.
    private static IEnumerable<((int X, int Z) Spot, (int X, int Z) Way)> SpotsBeside(Obstacle on)
    {
        var (x, z) = ((on.MinXCm + on.MaxXCm) / 2, (on.MinZCm + on.MaxZCm) / 2);
        return [((on.MinXCm - 60, z), (1, 0)), ((on.MaxXCm + 60, z), (-1, 0)), ((x, on.MinZCm - 60), (0, 1)), ((x, on.MaxZCm + 60), (0, -1))];
    }

    // Anywhere within 36 m of the middle.
    private static (int X, int Z) Spot(Random random)
    {
        while (true)
        {
            var (x, z) = (random.Next(-Car.EdgeCm, Car.EdgeCm + 1), random.Next(-Car.EdgeCm, Car.EdgeCm + 1));
            if ((x * x) + (z * z) <= Car.EdgeCm * Car.EdgeCm)
            {
                return (x, z);
            }
        }
    }

    // Within 2 m of one of the two halves: there the corners are.
    private static (int X, int Z) SpotAtAHull(Random random)
    {
        var on = OnTheLevel[random.Next(2)].On;
        return (random.Next(on.MinXCm - 200, on.MaxXCm + 201), random.Next(on.MinZCm - 200, on.MaxZCm + 201));
    }

    private static (int X, int Z) InWorld((int X, int Z) spot) => (Car.XCm + spot.X, Car.ZCm + spot.Z);

    private static Solid Moved(Solid solid, int xCm, int zCm)
    {
        var on = solid.On;
        return solid with { On = new Obstacle(on.MinXCm + xCm, on.MinZCm + zCm, on.MaxXCm + xCm, on.MaxZCm + zCm) };
    }
}
