using Gametest.Logic.Places;

namespace Gametest.Logic.Tests.Places;

/// <summary>What stands between two, among things and on ground of the test's own.</summary>
public class CoverRuleTests
{
    private const int Edge = CoarseMap.HalfSizeCm;

    // The number that is told for the ground.
    private const int TheGround = -2;

    private static readonly CoverReach Reach = new(150, 75);

    // The one shoots along x, from the west at the one in the east.
    private static readonly Solid ThinPlate = new(new Obstacle(2_000, -100, 2_020, 100), 110, Cover.Thin);
    private static readonly Solid SolidShoe = new(new Obstacle(1_950, -100, 1_990, 100), 120);
    private static readonly Solid Hull = new(new Obstacle(1_000, -400, 1_200, 400), 300);

    [Fact]
    public void AThingIsSolidIfNothingElseIsSaid() => Assert.Equal(Cover.Solid, new Solid(ThinPlate.On, 110).By);

    [Fact]
    public void TheLeastOfTwoCounts()
    {
        Assert.Equal(Covered.Thin, Between(null, (0, 0), (2_080, 0), ThinPlate).By);
        var stood = Between(null, (0, 0), (2_080, 0), ThinPlate, SolidShoe);
        Assert.Equal((Covered.Solid, 1), (stood.By, stood.Thing));
        stood = Between(null, (0, 0), (2_080, 0), SolidShoe, ThinPlate);
        Assert.Equal((Covered.Solid, 0), (stood.By, stood.Thing));

        // Also when the line meets it last.
        var behind = new Solid(new Obstacle(2_030, -100, 2_050, 100), 120);
        stood = Between(null, (0, 0), (2_080, 0), ThinPlate, behind);
        Assert.Equal((Covered.Solid, 1), (stood.By, stood.Thing));
    }

    [Fact]
    public void WhatIsHiddenByOneIsHidden()
    {
        var stood = Between(null, (0, 0), (2_080, 0), ThinPlate, Hull);
        Assert.Equal((Covered.Hidden, 1), (stood.By, stood.Thing));
        Assert.Equal(Covered.Hidden, Between(null, (2_080, 0), (0, 0), ThinPlate, Hull).By);
    }

    // Past one hull he would be seen, but another stands beside it.
    [Fact]
    public void ACornerWithAnotherHullBesideItIsNoCorner()
    {
        var beside = new Solid(new Obstacle(1_000, 420, 1_200, 900), 300);
        Assert.Equal(Covered.Open, Between(null, (900, 380), (3_000, 380), Hull).By);
        Assert.Equal(Covered.Solid, Between(null, (3_000, 380), (900, 380), Hull).By);
        Assert.Equal(Covered.Hidden, Between(null, (900, 380), (3_000, 380), Hull, beside).By);
        Assert.Equal(Covered.Hidden, Between(null, (3_000, 380), (900, 380), Hull, beside).By);
    }

    // Each stands at the corner of a hull of his own, and both hulls hide: each has what his own gives.
    [Fact]
    public void EachAtACornerOfHisOwnHasItsCover()
    {
        var thin = new Solid(new Obstacle(2_700, -400, 2_900, 400), 300, Cover.Thin);
        Assert.Equal(Covered.Thin, Between(null, (900, 380), (3_000, 380), Hull, thin).By);
        Assert.Equal(Covered.Solid, Between(null, (3_000, 380), (900, 380), Hull, thin).By);
    }

    // Two behind each other, and only at the first is there anybody at the corner.
    [Fact]
    public void ACornerOfOneIsNoCornerOfTheOther()
    {
        var farther = new Solid(new Obstacle(1_800, -400, 2_000, 400), 300);
        Assert.Equal(Covered.Hidden, Between(null, (900, 380), (3_000, 380), Hull, farther).By);
        Assert.Equal(Covered.Hidden, Between(null, (3_000, 380), (900, 380), Hull, farther).By);
    }

    // A wall 20 cm thick and 6 m long. He stands beside it, a metre from its north end, and the line meets the south end of it.
    // 75 cm toward the wall is on the other side of it, where all is free. But nobody steps through a wall.
    [Fact]
    public void AsideIsNeverThroughAWall()
    {
        var wall = new Solid(new Obstacle(0, 0, 20, 600), 300);
        Assert.Equal(Covered.Hidden, Between(null, (-100, -1_000), (60, 500), wall).By);
        Assert.Equal(Covered.Hidden, Between(null, (60, 500), (-100, -1_000), wall).By);

        // At the south end itself, where the line meets it, he is at a corner.
        Assert.Equal(Covered.Solid, Between(null, (-1_000, -300), (60, 40), wall).By);
        Assert.Equal(Covered.Open, Between(null, (60, 40), (-1_000, -300), wall).By);
    }

    // The same among many: whoever is seen past something is seen by going aside, along, and aside again, past all that stands there.
    [Fact]
    public void AsideIsAWayRoundWhateverStandsThere()
    {
        var random = new Random(20_261_230);
        var seen = 0;
        for (var place = 0; place < 100; place++)
        {
            var things = Enumerable.Range(0, 12).Select(_ => Any(random, 1_500, 10, 100, 400)).ToArray();
            for (var pair = 0; pair < 500; pair++)
            {
                var (one, other) = (Spot(random, 2_000), Spot(random, 2_000));
                if (things.All(t => Sightline.PassesBothWays(null, one.X, one.Z, other.X, other.Z, t.On, t.HeightCm, false))
                    || Between(null, one, other, things).By == Covered.Hidden)
                {
                    continue;
                }

                seen++;
                Assert.True(
                    Aside(one, other, 1).Concat(Aside(one, other, -1)).Any(way => way.All(leg => things.All(t => IsFree(leg, t)))),
                    $"{one} {other} in place {place}");
            }
        }

        Assert.True(seen > 500, $"{seen}");

        static IEnumerable<IEnumerable<(double X, double Z, double ToX, double ToZ, bool Along)>> Aside((int X, int Z) one, (int X, int Z) other, int side)
        {
            double x = other.X - one.X, z = other.Z - one.Z;
            var far = side * Reach.CornerCm / Math.Sqrt((x * x) + (z * z));
            var (moveX, moveZ) = (-z * far, x * far);
            yield return
            [
                (one.X, one.Z, one.X + moveX, one.Z + moveZ, false),
                (one.X + moveX, one.Z + moveZ, other.X + moveX, other.Z + moveZ, true),
                (other.X + moveX, other.Z + moveZ, other.X, other.Z, false),
            ];
        }

        // In steps of a centimetre and a half, on level ground. The lower of the two lines is 150 cm high at an end and 175 in the middle.
        static bool IsFree((double X, double Z, double ToX, double ToZ, bool Along) leg, Solid thing)
        {
            var steps = (int)(Math.Sqrt(Math.Pow(leg.ToX - leg.X, 2) + Math.Pow(leg.ToZ - leg.Z, 2)) / 1.5) + 1;
            for (var step = 0; step <= steps; step++)
            {
                var share = (double)step / steps;
                var high = leg.Along ? 150 + (50 * Math.Min(share, 1 - share)) : 150;
                var (x, z) = (leg.X + ((leg.ToX - leg.X) * share), leg.Z + ((leg.ToZ - leg.Z) * share));
                if (high < thing.HeightCm - 0.5 && x > thing.On.MinXCm + 0.5 && x < thing.On.MaxXCm - 0.5 && z > thing.On.MinZCm + 0.5 && z < thing.On.MaxZCm - 0.5)
                {
                    return false;
                }
            }

            return true;
        }
    }

    [Fact]
    public void WhatTookItAndWhereIsTold()
    {
        Assert.Equal(new Stood(Covered.Open, -1, 1), Between(null, (0, 0), (2_000, 500)));

        // The first of two that hide, seen from the one who shoots.
        var farther = new Solid(new Obstacle(1_600, -400, 1_800, 400), 300);
        var stood = Between(null, (0, 0), (2_000, 0), farther, Hull);
        Assert.Equal((Covered.Hidden, 1), (stood.By, stood.Thing));
        Assert.Equal(0.5, stood.At, 9);
        stood = Between(null, (2_000, 0), (0, 0), farther, Hull);
        Assert.Equal((Covered.Hidden, 0), (stood.By, stood.Thing));
        Assert.Equal(0.1, stood.At, 9);

        // Of two alike the first as well.
        var near = new Solid(new Obstacle(1_900, -100, 1_940, 100), 110, Cover.Thin);
        stood = Between(null, (0, 0), (2_040, 0), ThinPlate, near);
        Assert.Equal((Covered.Thin, 1), (stood.By, stood.Thing));
        Assert.Equal(1_900 / 2_040.0, stood.At, 9);
    }

    // The hull is the second of the things, and its near side is another from each end.
    [Theory]
    [InlineData(3_000, 900, 1_800 / 2_100.0)]
    [InlineData(0, 1_300, 1_000 / 1_300.0)]
    public void AtACornerTheHullIsToldAndWhereTheLineMeetsIt(int fromX, int toX, double at)
    {
        var elsewhere = new Solid(new Obstacle(5_000, 0, 5_100, 100), 300);
        var stood = Between(null, (fromX, 380), (toX, 380), elsewhere, Hull);
        Assert.Equal((Covered.Solid, 1), (stood.By, stood.Thing));
        Assert.Equal(at, stood.At, 9);
    }

    // Both ask the same line, to the last decimal: it is laid from the one with the smaller x, also for the one who asks from the other end.
    [Fact]
    public void TheLineIsLaidFromTheSameEndWhoeverAsks()
    {
        var random = new Random(31);
        var hidden = 0;
        for (var pair = 0; pair < 2_000; pair++)
        {
            var (west, east) = ((random.Next(-500, 900), random.Next(-600, 600)), (random.Next(1_300, 3_000), random.Next(-600, 600)));
            var (there, back) = (Between(null, west, east, Hull), Between(null, east, west, Hull));
            if (there.By != Covered.Hidden)
            {
                continue;
            }

            hidden++;
            var (enter, leave) = Hull.On.Crossed(west.Item1, west.Item2, east.Item1, east.Item2)!.Value;
            Assert.Equal((enter, 1 - leave), (there.At, back.At));
        }

        Assert.True(hidden > 500, $"{hidden}");
    }

    // On the one side of the wall the way round is free, on the other something stands close beside it. The one in the south is
    // 95 cm from the corner on the free side. The one in the north is 153 cm from his there, and 147 from the one on the other side.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void ACornerOnTheSideThatIsNoWayRoundIsOfNoUse(int east)
    {
        Solid[] things = [High(0, 0, 135, 800), High(140, 300, 300, 500)];
        var (south, north) = ((74 * east, -60), (74 * east, 934));
        Assert.Equal(new Stood(Covered.Open, -1, 1), Between(null, south, north, things));
        var stood = Between(null, north, south, things);
        Assert.Equal((Covered.Solid, 0), (stood.By, stood.Thing));

        Solid High(int fromX, int fromZ, int toX, int toZ) =>
            new(new Obstacle(Math.Min(fromX * east, toX * east), fromZ, Math.Max(fromX * east, toX * east), toZ), 300);
    }

    // It is how near one stands that counts, to the side of it, and slantwise to its corner.
    [Fact]
    public void NearIsToTheNearestOfIt()
    {
        var crate = new Solid(new Obstacle(0, 0, 200, 200), 110, Cover.Thin);
        Assert.Equal(Covered.Thin, Between(null, (-900, -900), (290, 320), crate).By);
        Assert.Equal(Covered.Open, Between(null, (-900, -900), (291, 320), crate).By);
        Assert.Equal(Covered.Thin, Between(null, (1_100, 1_100), (-90, -120), crate).By);
        Assert.Equal(Covered.Open, Between(null, (1_100, 1_100), (-91, -120), crate).By);
    }

    [Fact]
    public void ARidgeHidesBothWaysAndHasNoCorner()
    {
        // Level ground but for one line of grid points, 8 m from the west edge. The lines are at 175 there.
        var (west, east) = ((-Edge, 0), (-Edge + 1_600, 0));
        var high = Ridge(176);
        Assert.Equal(new Stood(Covered.Hidden, TheGround, 0.5), Between(high, west, east));
        Assert.Equal(new Stood(Covered.Hidden, TheGround, 0.5), Between(high, east, west));
        Assert.Equal(Covered.Open, Between(Ridge(175), west, east).By);
        Assert.Equal(Covered.Open, Between(Ridge(175), east, west).By);

        // Nearer the one in the west: at 183 on his line and at 167 on the other's.
        east = (-Edge + 2_400, 0);
        var between = Ridge(175);
        Assert.True(Sightline.Clear(between, west.Item1, 0, east.Item1, 0));
        Assert.False(Sightline.Clear(between, east.Item1, 0, west.Item1, 0));
        Assert.Equal((Covered.Hidden, TheGround), Place(Between(between, west, east)));
        Assert.Equal((Covered.Hidden, TheGround), Place(Between(between, east, west)));
        Assert.Equal(1 / 3.0, Between(between, west, east).At, 9);
        Assert.Equal(2 / 3.0, Between(between, east, west).At, 9);

        static (Covered, int) Place(Stood stood) => (stood.By, stood.Thing);
    }

    [Fact]
    public void OverARidgeHiddenIsHiddenBothWays()
    {
        // A rise of 1 to 4 m along its length, slantwise over the grid, from nothing 14 m on the one side to nothing 14 m on the other.
        var ground = new Ground(
            CoarseMap.FromGrid((i, j) =>
            {
                double x = (i - 250) * CoarseMap.StepCm, z = (j - 250) * CoarseMap.StepCm;
                var (across, along) = ((0.8 * x) - (0.6 * z), (0.6 * x) + (0.8 * z));
                var top = 250 + (150 * Math.Clamp(along / 6_000, -1, 1));
                return (int)(top * Math.Max(0, 1 - (Math.Abs(across) / 1_400)));
            }),
            1, 0);
        var random = new Random(30_122_026);
        var hidden = 0;
        for (var pair = 0; pair < 20_000; pair++)
        {
            var (one, other) = (Spot(random, 4_000), Spot(random, 4_000));
            var (there, back) = (Between(ground, one, other), Between(ground, other, one));
            Assert.True(there.By == back.By, $"{one} {other}: {there}, {back}");
            if (there.By != Covered.Hidden)
            {
                continue;
            }

            hidden++;
            Assert.Equal((TheGround, TheGround), (there.Thing, back.Thing));
            Assert.InRange(there.At + back.At, 0.01, 1 + 1e-9);
        }

        Assert.True(hidden > 2_000, $"{hidden}");
    }

    // The ground is higher than the line at the first three of the five places where it is asked.
    [Fact]
    public void TheGroundStopsAtTheFirstPlaceFromTheOneWhoAsks()
    {
        var ground = new Ground(CoarseMap.FromGrid((i, _) => i == 1 ? 400 : 0), 1, 0);
        Assert.Equal(400 / 2_100.0, Sightline.GroundStopsAt(ground, -Edge, 0, -Edge + 2_100, 0)!.Value, 9);
        Assert.Equal(1 - (1_200 / 2_100.0), Sightline.GroundStopsAt(ground, -Edge + 2_100, 0, -Edge, 0)!.Value, 9);

        // The same along z, where neither x is the smaller.
        var turned = new Ground(CoarseMap.FromGrid((_, j) => j == 1 ? 400 : 0), 1, 0);
        Assert.Equal(400 / 2_100.0, Sightline.GroundStopsAt(turned, 0, -Edge, 0, -Edge + 2_100)!.Value, 9);
        Assert.Equal(1 - (1_200 / 2_100.0), Sightline.GroundStopsAt(turned, 0, -Edge + 2_100, 0, -Edge)!.Value, 9);

        Assert.Null(Sightline.GroundStopsAt(ground, 0, 0, 2_100, 0));
        Assert.Throws<ArgumentNullException>(() => Sightline.GroundStopsAt(null!, 0, 0, 1, 1));
    }

    // From the end that the walk begins at it finds something exactly when one of the two lines is not clear.
    [Fact]
    public void TheGroundStopsWhereEitherOfTheTwoIsNotClear()
    {
        var random = new Random(400);
        var hill = Ground.SmallWorld;
        var stopped = 0;
        for (var pair = 0; pair < 5_000; pair++)
        {
            // A whole number of samples, along x and along z in turn: then it is the same places from both ends.
            var length = Sightline.StepCm * random.Next(1, 60);
            var (x, z) = (random.Next(90_000, 150_000 - length), random.Next(-100_000, 100_000));
            var (toX, toZ) = pair % 2 == 0 ? (x + length, z) : (x, z + length);
            var clear = Sightline.Clear(hill, x, z, toX, toZ) && Sightline.Clear(hill, toX, toZ, x, z);
            Assert.Equal(clear, Sightline.GroundStopsAt(hill, x, z, toX, toZ) is null);
            stopped += clear ? 0 : 1;
        }

        Assert.InRange(stopped, 100, 4_900);
    }

    // A sample under both lines is passed over early. That changes nothing: here each sample is held against both lines, on the real
    // ground, from both ends, and as near to each other as two who fight and as far off as a hill hides.
    [Fact]
    public void WhatCannotStopTheLineIsPassedOverAndTheAnswerIsTheSame()
    {
        var random = new Random(150);
        var hill = Ground.SmallWorld;
        var (stopped, clear) = (0, 0);
        for (var pair = 0; pair < 40_000; pair++)
        {
            var far = pair % 2 == 0 ? 6_000 : 30_000;
            var (x, z) = (random.Next(-CoarseMap.HalfSizeCm, CoarseMap.HalfSizeCm + 1), random.Next(-CoarseMap.HalfSizeCm, CoarseMap.HalfSizeCm + 1));
            var toX = Math.Clamp(pair % 10 == 0 ? x : x + random.Next(-far, far + 1), -CoarseMap.HalfSizeCm, CoarseMap.HalfSizeCm);
            var toZ = Math.Clamp(z + random.Next(-far, far + 1), -CoarseMap.HalfSizeCm, CoarseMap.HalfSizeCm);
            var there = Sightline.GroundStopsAt(hill, x, z, toX, toZ);
            Assert.Equal((pair, EachSampleAsked(hill, x, z, toX, toZ)), (pair, there));
            Assert.Equal((pair, EachSampleAsked(hill, toX, toZ, x, z)), (pair, Sightline.GroundStopsAt(hill, toX, toZ, x, z)));
            (stopped, clear) = there is null ? (stopped, clear + 1) : (stopped + 1, clear);
        }

        Assert.True(stopped > 2_000 && clear > 2_000, $"{stopped} {clear}");
    }

    [Fact]
    public void BehindALowThingOnTheOtherSideOfARidge()
    {
        var plate = new Solid(new Obstacle(-Edge + 1_500, -100, -Edge + 1_520, 100), 110, Cover.Thin);
        var (west, east) = ((-Edge, 0), (-Edge + 1_600, 0));
        var stood = Between(Ridge(175), west, east, plate);
        Assert.Equal((Covered.Thin, 0), (stood.By, stood.Thing));
        stood = Between(Ridge(176), west, east, plate);
        Assert.Equal((Covered.Hidden, TheGround), (stood.By, stood.Thing));
    }

    // One line passes only if the thing is passed from the one end and from the other.
    [Fact]
    public void BothWaysIsTheOneAndTheOther()
    {
        var random = new Random(150);
        var (oneAlone, inside) = (0, 0);
        for (var pair = 0; pair < 20_000; pair++)
        {
            var thing = Any(random, 200, 50, 140, 210);
            var (one, other) = (Spot(random, 800), Spot(random, 800));
            var there = Sightline.Passes(null, one.X, one.Z, other.X, other.Z, thing.On, thing.HeightCm);
            var back = Sightline.Passes(null, other.X, other.Z, one.X, one.Z, thing.On, thing.HeightCm);
            Assert.Equal(there && back, BothWays(one, other, thing, false));
            oneAlone += there == back ? 0 : 1;

            // With the ends counted it is the same, but for one who stands inside. The lower line is 150 cm high at an end.
            if (!thing.On.Contains(one.X, one.Z) && !thing.On.Contains(other.X, other.Z))
            {
                Assert.Equal(there && back, BothWays(one, other, thing, true));
            }
            else if (thing.HeightCm > 175 && one != other)
            {
                inside++;
                Assert.True(there && back);
                Assert.False(BothWays(one, other, thing, true) && thing.On.Crossed(one.X, one.Z, other.X, other.Z) is not null);
            }
        }

        Assert.True(oneAlone > 100 && inside > 100, $"{oneAlone} {inside}");

        // Over something low the line goes above the end too.
        Assert.True(BothWays((10, 10), (900, 10), new Solid(new Obstacle(0, 0, 200, 200), 150), true));
        Assert.False(BothWays((10, 10), (900, 10), new Solid(new Obstacle(0, 0, 200, 200), 151), true));

        static bool BothWays((int X, int Z) one, (int X, int Z) other, Solid thing, bool endsInside) =>
            Sightline.PassesBothWays(null, one.X, one.Z, other.X, other.Z, thing.On, thing.HeightCm, endsInside);
    }

    [Fact]
    public void TwoAtTheSameSpotAreInTheOpen()
    {
        Assert.Equal(Covered.Open, Between(null, (900, 0), (900, 0), Hull).By);
        Assert.Equal(Covered.Open, Between(null, (1_100, 0), (1_100, 0), Hull).By);
    }

    // At the very edge of the world aside may be outside it, and that is no fault.
    [Fact]
    public void AtTheEdgeOfTheWorldItAnswersToo()
    {
        var hull = new Solid(new Obstacle(-Edge + 800, -Edge + 20, -Edge + 1_000, -Edge + 500), 300);
        var level = Ridge(0);
        Assert.Equal(Covered.Solid, Between(level, (-Edge + 3_000, -Edge + 40), (-Edge + 740, -Edge + 40), hull).By);
        Assert.Equal(Covered.Open, Between(level, (-Edge + 740, -Edge + 40), (-Edge + 3_000, -Edge + 40), hull).By);
    }

    [Fact]
    public void NothingIsAllocated()
    {
        var ground = Ground.SmallWorld;
        Solid[] things = [Hull, SolidShoe, ThinPlate];
        Asked();
        var before = GC.GetAllocatedBytesForCurrentThread();
        Asked();
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

        // Open, thin, hidden, and at a corner.
        void Asked()
        {
            for (var z = 0; z < 600; z += 20)
            {
                CoverRule.Between(ground, 900, z, 3_000, z, things, Reach);
                CoverRule.Between(ground, 2_080, z, 0, z, things, Reach);
            }
        }
    }

    private static Stood Between(Ground? ground, (int X, int Z) from, (int X, int Z) to, params Solid[] things) =>
        CoverRule.Between(ground, from.X, from.Z, to.X, to.Z, things, Reach);

    // What Sightline.GroundStopsAt says, with no sample passed over: each against the line of the one's eyes and that of the other's.
    private static double? EachSampleAsked(Ground ground, int fromXCm, int fromZCm, int toXCm, int toZCm)
    {
        if (fromXCm > toXCm || (fromXCm == toXCm && fromZCm > toZCm))
        {
            var stops = Stops(toXCm, toZCm, fromXCm, fromZCm).ToList();
            return stops.Count == 0 ? null : 1 - stops[^1];
        }

        return Stops(fromXCm, fromZCm, toXCm, toZCm).Select(share => (double?)share).FirstOrDefault();

        IEnumerable<double> Stops(int x, int z, int farX, int farZ)
        {
            long hereCm = ground.CoarseHeightCm(x, z), thereCm = ground.CoarseHeightCm(farX, farZ);
            long dx = farX - x, dz = farZ - z;
            var length = (long)Math.Round(Math.Sqrt((double)((dx * dx) + (dz * dz))), MidpointRounding.AwayFromZero);
            for (long along = Sightline.StepCm; along < length; along += Sightline.StepCm)
            {
                var heightCm = ground.CoarseHeightCm((int)(x + Part(dx, along)), (int)(z + Part(dz, along)));
                if (heightCm > hereCm + 200 + Part(thereCm + 150 - hereCm - 200, along) || heightCm > thereCm + 200 + Part(hereCm + 150 - thereCm - 200, length - along))
                {
                    yield return (double)along / length;
                }
            }

            // To the nearest whole centimetre, and a half away from nought.
            long Part(long whole, long part) => (long)Math.Round((decimal)whole * part / length, MidpointRounding.AwayFromZero);
        }
    }

    private static Ground Ridge(int heightCm) => new(CoarseMap.FromGrid((i, _) => i == 1 ? heightCm : 0), 1, 0);

    private static (int X, int Z) Spot(Random random, int withinCm) =>
        (random.Next(-withinCm, withinCm + 1), random.Next(-withinCm, withinCm + 1));

    // Of any size up to 4 m, with its south-west corner somewhere within so far of the middle.
    private static Solid Any(Random random, int withinCm, int leastCm, int lowCm, int highCm)
    {
        var (x, z) = Spot(random, withinCm);
        return new(
            new Obstacle(x, z, x + random.Next(leastCm, 401), z + random.Next(leastCm, 401)), random.Next(lowCm, highCm + 1),
            random.Next(2) == 0 ? Cover.Thin : Cover.Solid);
    }
}
