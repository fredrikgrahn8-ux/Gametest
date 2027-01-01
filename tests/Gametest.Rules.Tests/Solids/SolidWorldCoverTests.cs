using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Places;
using Gametest.Logic.Work;
using Gametest.Rules.Solids;

namespace Gametest.Rules.Tests.Solids;

// What a world answers of a line between two is what the one rule says of all that stands there: that it asks only the few things the line comes near changes nothing.
public class SolidWorldCoverTests
{
    private static readonly SolidWorld All = SolidWorld.Of(silo: true, outpost: true, car: true);
    private static readonly FightPlace Car = TheCar.Place;

    // In the world's own order, and without what hides nobody.
    private static readonly Solid[] Hiding =
    [
        .. new Solid[][] { [new Solid(Silo.Solid, Silo.HeightCm)], [.. OutpostSolids.All], [.. Car.Things.Select(t => t.Solid)] }
            .SelectMany(place => place.Where(s => SolidWorld.Hides(s, place))),
    ];

    [Fact]
    public void WhatHidesHasItsNumber()
    {
        Assert.Equal(Hiding, All.Hiding);
        Assert.True(Hiding.Length < All.Obstacles.Count, "no post is left out");
        Assert.Equal(["K1", "K2", "M"], SolidWorld.Of(false, false, true).Hiding.Select((s, i) => (s, i)).Where(t => t.s.By == Cover.Solid).Select(t => Car.Things[t.i].Name).Order());
    }

    // Two and two near a place, up to 60 m apart, some of them close to a thing, and some that go from the one place toward the other.
    [Theory]
    [InlineData(150, 75, 1)]
    [InlineData(130, 60, 2)]
    [InlineData(500, 200, 3)]
    [InlineData(0, 0, 4)]
    public void AskingTheGridIsAskingEachThing(int nearCm, int cornerCm, int seed)
    {
        var reach = new CoverReach(nearCm, cornerCm);
        var random = new Random(seed);
        (int X, int Z, int Far)[] places = [(Car.XCm, Car.ZCm, 3_600), (Car.XCm, Car.ZCm, 3_600), (Outpost.XCm, Outpost.ZCm, Outpost.RadiusCm), (Silo.XCm, Silo.ZCm, 1_500)];
        var told = new int[4];
        var things = new HashSet<int>();
        for (var i = 0; i < 10_000; i++)
        {
            var (x, z, far) = places[random.Next(places.Length)];
            var (fromX, fromZ) = Spot(x, z, far);
            var (toX, toZ) = random.Next(20) == 0 ? (random.Next(-CoarseMap.HalfSizeCm, CoarseMap.HalfSizeCm), random.Next(-CoarseMap.HalfSizeCm, CoarseMap.HalfSizeCm))
                : random.Next(10) == 0 ? (fromX, z + random.Next(-far, far))
                : Spot(x, z, far);
            var ground = random.Next(2) == 0 ? Ground.SmallWorld : null;
            var expected = CoverRule.Between(ground, fromX, fromZ, toX, toZ, Hiding, reach);
            Assert.Equal((i, expected), (i, All.Between(ground, fromX, fromZ, toX, toZ, reach)));
            Assert.Equal((i, expected.By == Covered.Hidden), (i, All.Hides(ground, fromX, fromZ, toX, toZ, reach)));
            told[(int)expected.By]++;
            things.Add(expected.Thing);
        }

        Assert.All(told[..(nearCm == 0 ? 1 : 4)], count => Assert.True(count > 20, string.Join(" ", told)));
        Assert.True(things.Count > 40, $"{things.Count}");

        (int X, int Z) Spot(int x, int z, int far)
        {
            if (random.Next(2) == 0)
            {
                return (x + random.Next(-far, far + 1), z + random.Next(-far, far + 1));
            }

            Obstacle[] near = [.. Hiding.Select(s => s.On).Where(o => Math.Abs(o.MinXCm - x) < far + 600 && Math.Abs(o.MinZCm - z) < far + 600)];
            var on = near[random.Next(near.Length)];
            return (random.Next(on.MinXCm - 150, on.MaxXCm + 151), random.Next(on.MinZCm - 150, on.MaxZCm + 151));
        }
    }

    // What the line does not meet, but comes near, is handed over as well: whoever looks past a corner is moved aside, and may meet it there. So
    // these go from close to one thing's corner past the corner of another, of the same place or of one far off, or past all that stands there.
    [Theory]
    [InlineData(150, 75, 5)]
    [InlineData(500, 200, 6)]
    public void WhatALineOnlyComesNearIsAskedToo(int nearCm, int cornerCm, int seed)
    {
        var reach = new CoverReach(nearCm, cornerCm);
        var random = new Random(seed);
        Obstacle[][] places =
        [
            [Silo.Solid],
            [.. OutpostSolids.All.Where(s => SolidWorld.Hides(s, OutpostSolids.All)).Select(s => s.On)],
            [.. Car.Things.Select(t => t.Solid.On)],
        ];
        Obstacle[][] corners = [.. places.Select(p => p.Append(new(p.Min(o => o.MinXCm), p.Min(o => o.MinZCm), p.Max(o => o.MaxXCm), p.Max(o => o.MaxZCm))).ToArray())];
        for (var i = 0; i < 40_000; i++)
        {
            var one = places[random.Next(places.Length)];
            var other = random.Next(2) == 0 ? one : corners[random.Next(corners.Length)];
            var (fromX, fromZ) = Corner(one[random.Next(one.Length)], nearCm);
            var (pastX, pastZ) = Corner(random.Next(2) == 0 ? other[^1] : other[random.Next(other.Length)], cornerCm + 5);
            var on = 1 + (random.NextDouble() / 5);
            var (toX, toZ) = (fromX + (int)((pastX - fromX) * on), fromZ + (int)((pastZ - fromZ) * on));
            Assert.Equal((i, CoverRule.Between(null, fromX, fromZ, toX, toZ, Hiding, reach)), (i, All.Between(null, fromX, fromZ, toX, toZ, reach)));
        }

        (int X, int Z) Corner(Obstacle on, int within) =>
            ((random.Next(2) == 0 ? on.MinXCm : on.MaxXCm) + random.Next(-within, within + 1), (random.Next(2) == 0 ? on.MinZCm : on.MaxZCm) + random.Next(-within, within + 1));
    }

    [Fact]
    public void WhereNothingStandsTheGroundIsAskedAlone()
    {
        var empty = SolidWorld.Of(false, false);
        Assert.Equal(Stood.Nothing, empty.Between(null, 0, 0, 5_000, 0, new(150, 75)));
        var hidden = empty.Between(Hill, -2_000, 0, 2_000, 0, new(150, 75));
        Assert.Equal((Covered.Hidden, Stood.Ground), (hidden.By, hidden.Thing));
        Assert.True(empty.Hides(Hill, 2_000, 0, -2_000, 0, new(150, 75)));
    }

    [Fact]
    public void NothingIsAllocated()
    {
        var ground = Ground.SmallWorld;
        Asked();
        var before = GC.GetAllocatedBytesForCurrentThread();
        Asked();
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

        void Asked()
        {
            for (var i = 0; i < 5_000; i++)
            {
                var (x, z) = i % 2 == 0 ? (Car.XCm, Car.ZCm) : (Outpost.XCm, Outpost.ZCm);
                var (fromX, fromZ, toX, toZ) = (x - 3_000 + (i % 71 * 80), z - 3_000, x + 3_000 - (i % 53 * 100), z + 3_000);
                _ = All.Between(ground, fromX, fromZ, toX, toZ, new(150, 75));
                _ = All.Hides(ground, fromX, fromZ, toX, toZ, new(150, 75));
            }
        }
    }

    // Four metres high along x = 0, and level ground from eight metres on either side of it.
    internal static Ground Hill { get; } = new(CoarseMap.FromGrid((i, _) => i == 250 ? 1_400 : 1_000), 1, 0);
}
