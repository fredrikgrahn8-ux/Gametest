using Gametest.Logic;
using Gametest.Logic.Places;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;

namespace Gametest.Rules.Tests.Solids;

// The fallen car's thirteen things are solid to the server: to steps, to sight and to shots. Where they stand is asked of the
// one list there is of them, never written here.
public class CellCarTests
{
    private const int BodyCm = (int)SolidGuard.BodyRadiusCm;

    private static readonly FightPlace Car = TheCar.Place;
    private static readonly SolidWorld WithCar = SolidWorld.Of(false, false, true);
    private static readonly Preset FightCar = Preset.Parse(ClientProject.RepoFile("cluster", "presets", "fight-car.json"));

    [Fact]
    public void OneIsSeenOverTheBrakeShoeAndNotThroughAHalf()
    {
        var (a, b) = (Stand(Car.A), Stand(Car.B));
        Assert.NotNull(Named("M").Crossed(a.XCm, a.ZCm, b.XCm, b.ZCm));
        var cell = World(true, a, b);
        TickThrough(cell, 1, 40);
        Assert.Equal([2], OthersOf(cell, 1, 41));
        Assert.Equal([1], OthersOf(cell, 2, 41));

        // As far from A as B is, behind the half. The way there goes round what stands between, and there it says that it stands
        // still: one who walks is heard through the half.
        var half = Named("K1");
        var behind = Beyond(a, half, Cell.DistanceCm(a, b));
        var turn = Walk(cell, 2, 60, b, b with { ZCm = half.MaxZCm + 400 }, behind);
        Assert.Equal(UpdateResult.Updated, cell.Update(2, new PlayerState(turn * 3 / 4, behind)));
        TickThrough(cell, turn, turn + 60);
        Assert.Empty(OthersOf(cell, 1, turn + 61));
        Assert.Empty(OthersOf(cell, 2, turn + 61));

        var open = World(false, a, behind);
        TickThrough(open, 1, 40);
        Assert.Equal([2], OthersOf(open, 1, 41));
    }

    // From just outside the middle of each side, a metre in: past the far side of none of them.
    [Fact]
    public void NobodyWalksThroughAnyOfTheThirteen()
    {
        Assert.Equal(13, Car.Things.Count);
        foreach (var thing in Car.Things)
        {
            var on = thing.Solid.On;
            var (x, z) = Middle(on);
            (State From, State To)[] steps =
            [
                (At(on.MinXCm - BodyCm, z), At(on.MinXCm - BodyCm + 100, z)),
                (At(on.MaxXCm + BodyCm, z), At(on.MaxXCm + BodyCm - 100, z)),
                (At(x, on.MinZCm - BodyCm), At(x, on.MinZCm - BodyCm + 100)),
                (At(x, on.MaxZCm + BodyCm), At(x, on.MaxZCm + BodyCm - 100)),
            ];
            foreach (var (from, to) in steps)
            {
                var cell = World(true, from);
                cell.Tick(10);
                Assert.True(cell.Update(1, new PlayerState(10, to), out var refusal) == UpdateResult.Refused, $"{thing.Name}: {from} to {to}");
                Assert.Equal((StepVerdict.Blocked, from), (refusal!.Verdict, refusal.PutBack!.State));
            }
        }
    }

    // The own body at a run, sixty frames a second: from eight sides straight at each thing's middle and at each of its corners.
    [Fact]
    public void NobodyGetsStuckRoundTheCar()
    {
        const double stepCm = 12;
        var stopped = 0;
        foreach (var thing in Car.Things)
        {
            var on = thing.Solid.On;
            foreach (var (goalX, goalZ) in new[] { Middle(on), (on.MinXCm, on.MinZCm), (on.MinXCm, on.MaxZCm), (on.MaxXCm, on.MinZCm), (on.MaxXCm, on.MaxZCm) })
            {
                for (var side = 0; side < 8; side++)
                {
                    var (sin, cos) = Math.SinCos(side * Math.PI / 4);
                    var (dx, dz) = (stepCm * cos, stepCm * sin);
                    var steps = Enumerable.Range(25, 200).First(n => !IsInWay(goalX - (n * dx), goalZ - (n * dz)));
                    var (x, z) = (goalX - (steps * dx), goalZ - (steps * dz));
                    for (var i = 0; i < steps + 20; i++)
                    {
                        var (nextX, nextZ) = SolidGuard.Keep(WithCar.Obstacles, x, z, x + dx, z + dz);
                        var says = $"{thing.Name}, side {side}, at ({nextX - Car.XCm:0.0}, {nextZ - Car.ZCm:0.0}) from the middle";
                        Assert.False(IsInWay(nextX, nextZ), $"{says}: inside");
                        Assert.True(IsAllowed(x, z, nextX, nextZ), $"{says}: the server refuses it");
                        stopped += nextX == x && nextZ == z ? 1 : 0;

                        var back = SolidGuard.Keep(WithCar.Obstacles, nextX, nextZ, nextX - dx, nextZ - dz);
                        Assert.True(back == (nextX - dx, nextZ - dz) && IsAllowed(nextX, nextZ, back.X, back.Z), $"{says}: stuck");
                        (x, z) = (nextX, nextZ);
                    }
                }
            }
        }

        Assert.NotEqual(0, stopped);
    }

    // Today's shot: whole over the brake shoe, nothing through a half. A lock on one behind a half is kept and stands still.
    [Fact]
    public void AShotStopsAtAHalfAndGoesOverTheBrakeShoe()
    {
        var over = World(true, Stand(Car.A), Stand(Car.B));
        TickThrough(over, 1, 20);
        Assert.Equal(2, over.Mark(1, over.Turn));
        TickThrough(over, 21, 230);
        Assert.Equal(AimedShot.MaxDamage, over.Fire(1)!.Damage);
        Assert.Equal(100 - AimedShot.MaxDamage, over.SaveOf(2)!.Suit);

        // Two past the half's end, one on each side of it, step in behind it.
        var half = Named("K1");
        State[] places = [At(half.MinXCm - 60, half.MinZCm - 80), At(half.MinXCm - 60, half.MaxZCm + 80)];
        var cell = World(true, places);
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        TickThrough(cell, 1, 100);
        Assert.Equal(UpdateResult.Updated, cell.Update(1, new PlayerState(100, places[0] with { XCm = half.MinXCm + 100 })));
        Assert.Equal(UpdateResult.Updated, cell.Update(2, new PlayerState(100, places[1] with { XCm = half.MinXCm + 100 })));
        cell.Tick(101);
        var before = LockOf(cell, 1);
        TickThrough(cell, 102, 160);
        Assert.Equal((2, before), (cell.Copies.Single(c => c.PlayerId == 1).LockTarget, LockOf(cell, 1)));
        Assert.InRange(AimedShot.Damage(before), 1, AimedShot.MaxDamage - 1);

        var shot = cell.Fire(1);
        Assert.NotNull(shot);
        Assert.Equal((0, 100), (shot.Damage, cell.SaveOf(2)!.Suit));
    }

    [Fact]
    public void TheHalfStandsBetweenTheTwoStarts()
    {
        var (one, other) = (FightCar.PlaceFor(0), FightCar.PlaceFor(1));
        foreach (var (from, to) in new[] { (one, other), (other, one) })
        {
            Assert.True(WithCar.Between(Ground.SmallWorld, from.XCm, from.ZCm, to.XCm, to.ZCm));
            Assert.All(
                Car.Things.Where(t => t.Name != "K1"),
                t => Assert.True(Sightline.Passes(Ground.SmallWorld, from.XCm, from.ZCm, to.XCm, to.ZCm, t.Solid.On, t.Solid.HeightCm), t.Name));
        }
    }

    // Both run to and fro over two metres at their starts. Each hears the other through the half and may mark it, and has nothing of it.
    [Fact]
    public void WhoRunsAtTheStartIsHeardAndNotHit()
    {
        Assert.All(RunAtTheStarts(true), side =>
        {
            Assert.True(side.Marked);
            Assert.Equal(0, side.MostLock);
            Assert.NotEmpty(side.Hits);
            Assert.All(side.Hits, damage => Assert.Equal(0, damage));
        });

        Assert.All(RunAtTheStarts(false), side => Assert.True(side.Marked && side.MostLock > 0 && side.Hits.Exists(damage => damage > 0)));
    }

    [Fact]
    public void AThirdPlayerStandsFree()
    {
        for (var join = 0; join < 4; join++)
        {
            var place = FightCar.PlaceFor(join);
            Assert.False(IsInWay(place.XCm, place.ZCm), $"join {join} at {place}");
            Assert.True(Ground.SmallWorld.Passable(place.XCm, place.ZCm), $"join {join} at {place}");
        }
    }

    // Each looks at the place. TheCarOnTheGroundTests walks the ground from these same two starts: whoever moves them moves them there too.
    [Fact]
    public void TheStartsAreOutsideTheEdge()
    {
        Assert.Equal(2, FightCar.Places.Count);
        Assert.All(FightCar.Places, p => Assert.InRange(Cell.DistanceCm(p, At(Car.XCm, Car.ZCm)), Math.Max(4_500, Car.EdgeCm), 5_500));
        Assert.Equal([new State(-4_800, 1_400, 9_000), new State(4_800, 1_400, -9_000)], FightCar.Places.Select(p => p with { XCm = p.XCm - Car.XCm, ZCm = p.ZCm - Car.ZCm }));
    }

    [Fact]
    public void AWorldWithoutTheCarIsAsBefore()
    {
        foreach (var (silo, outpost) in new[] { (false, false), (true, false), (false, true), (true, true) })
        {
            var before = SolidWorld.Of(silo, outpost);
            Assert.Same(before, SolidWorld.Of(silo, outpost, false));
            Assert.DoesNotContain(before.Obstacles, o => Car.Things.Any(t => t.Solid.On == o));
        }

        Assert.Empty(SolidWorld.Of(false, false).Obstacles);
        Assert.False(new Cell().Join(1, At(0, 0), "abc").Car);
    }

    [Fact]
    public void AWorldWithTheCarHasItBesideWhatElseItHas()
    {
        foreach (var (silo, outpost) in new[] { (false, false), (true, false), (false, true), (true, true) })
        {
            var world = SolidWorld.Of(silo, outpost, true);
            Assert.Equal([.. SolidWorld.Of(silo, outpost).Obstacles, .. Car.Things.Select(t => t.Solid.On)], world.Obstacles);
            Assert.Same(world, SolidWorld.Of(silo, outpost, true));
        }
    }

    [Fact]
    public void TheWelcomeSaysThatTheCarIsThere() => Assert.True(new Cell { Car = true }.Join(1, At(0, 0), "abc").Car);

    // No other test sees it: without this line the preset says that the car is there, and the world has none.
    [Fact]
    public void TheCellServerGivesItsCellThePresetsCar() =>
        Assert.Contains("Car = preset.Car,", ClientProject.RepoFile("src", "Gametest.CellServer", "Program.cs"), StringComparison.Ordinal);

    // A hundred turns of the server, with three states sent in four of them, as a client does. For each of the two: whether it got a
    // mark on the other, how good its lock on it ever was, and what each of its shots did.
    private static (bool Marked, int MostLock, List<int> Hits)[] RunAtTheStarts(bool car)
    {
        State[] starts = [FightCar.PlaceFor(0), FightCar.PlaceFor(1)];
        var cell = World(car, starts);
        var sent = 0u;
        (bool Marked, int MostLock, List<int> Hits)[] sides = [(false, 0, []), (false, 0, [])];
        for (var turn = 1u; turn <= 100; turn++)
        {
            if (turn * 3 / 4 is var now && now != sent)
            {
                sent = now;
                var out50 = (int)Math.Min(now % 8, 8 - (now % 8));
                for (var i = 0; i < 2; i++)
                {
                    var place = starts[i] with { XCm = starts[i].XCm + ((i == 0 ? 50 : -50) * out50) };
                    Assert.Equal(UpdateResult.Updated, cell.Update(i + 1, new PlayerState(now, place)));
                }
            }

            cell.Tick(turn);
            for (var i = 0; i < 2; i++)
            {
                sides[i].Marked |= cell.Mark(i + 1, cell.Turn) == 2 - i;
                sides[i].MostLock = Math.Max(sides[i].MostLock, LockOf(cell, i + 1));
                if (cell.Fire(i + 1) is { } shot)
                {
                    sides[i].Hits.Add(shot.Damage);
                }
            }
        }

        return sides;
    }

    private static State At(int xCm, int zCm) => new(xCm, zCm, 0);

    private static State Stand((int XCm, int ZCm) at) => At(at.XCm, at.ZCm);

    private static Obstacle Named(string name) => Car.Things.Single(t => t.Name == name).Solid.On;

    private static (int X, int Z) Middle(Obstacle on) => ((on.MinXCm + on.MaxXCm) / 2, (on.MinZCm + on.MaxZCm) / 2);

    // The place so far from another, on the line through a thing's middle.
    private static State Beyond(State from, Obstacle thing, int farCm)
    {
        var (x, z) = Middle(thing);
        var share = farCm / (double)Cell.DistanceCm(from, At(x, z));
        return At(from.XCm + (int)Math.Round((x - from.XCm) * share), from.ZCm + (int)Math.Round((z - from.ZCm) * share));
    }

    // Nearer to a thing than a body is wide; a hair is let go for the rounding.
    private static bool IsInWay(double x, double z) => Car.Things.Select(t => t.Solid.On).Any(o =>
        x > o.MinXCm - BodyCm + 1e-6 && x < o.MaxXCm + BodyCm - 1e-6 && z > o.MinZCm - BodyCm + 1e-6 && z < o.MaxZCm + BodyCm - 1e-6);

    private static bool IsAllowed(double fromX, double fromZ, double toX, double toZ) => StepGuard.Allows(
        Ground.SmallWorld, (int)Math.Round(fromX), (int)Math.Round(fromZ), (int)Math.Round(toX), (int)Math.Round(toZ), WithCar.Obstacles);

    private static Cell World(bool car, params State[] places)
    {
        var cell = new Cell(Ground.SmallWorld) { Car = car };
        cell.SetDay(WorldClock.Start(FightCar.Clock, 0), 0);
        for (var i = 0; i < places.Length; i++)
        {
            cell.Join(i + 1, places[i], "abc");
        }

        return cell;
    }

    private static int LockOf(Cell cell, int id) => cell.Copies.Single(c => c.PlayerId == id).LockQuality;

    private static int[] OthersOf(Cell cell, int id, uint turn) =>
        [.. cell.Tick(turn).Single(t => t.PlayerId == id).Message.Others.Select(o => o.PlayerId)];

    private static void TickThrough(Cell cell, uint from, uint to)
    {
        for (var turn = from; turn <= to; turn++)
        {
            cell.Tick(turn);
        }
    }

    // In straight lines from point to point, at most a metre and a half every ten turns. The turn it comes to the last in.
    private static uint Walk(Cell cell, int id, uint turn, params State[] points)
    {
        for (var i = 1; i < points.Length; i++)
        {
            var (from, to) = (points[i - 1], points[i]);
            var steps = (Cell.DistanceCm(from, to) + 149) / 150;
            for (var step = 1; step <= steps; step++, turn += 10)
            {
                TickThrough(cell, turn - 9, turn);
                var here = At(from.XCm + ((to.XCm - from.XCm) * step / steps), from.ZCm + ((to.ZCm - from.ZCm) * step / steps));
                Assert.Equal(UpdateResult.Updated, cell.Update(id, new PlayerState(turn * 3 / 4, here)));
            }
        }

        return turn;
    }
}
