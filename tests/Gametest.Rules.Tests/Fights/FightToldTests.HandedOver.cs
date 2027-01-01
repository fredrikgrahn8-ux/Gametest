using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Rules.Protocol;
using MessagePack;

namespace Gametest.Rules.Tests.Fights;

// Whoever goes from one server to another in the turns in which a shot is told: he is told of each shot once all the same, by the one
// or the other, and what it did as soon as it is known where he is.
public partial class FightToldTests
{
    // One fires at two over the line. Whoever of the four is handed over, so many turns after the shot, is told once: he who fired and he
    // who stands beside him go east, and he who is hit and he who stands beside him go west.
    [Theory]
    [InlineData(One, 0)]
    [InlineData(One, 1)]
    [InlineData(One, 2)]
    [InlineData(One, 3)]
    [InlineData(Three, 0)]
    [InlineData(Three, 1)]
    [InlineData(Three, 2)]
    [InlineData(Three, 3)]
    [InlineData(Two, 0)]
    [InlineData(Two, 1)]
    [InlineData(Two, 2)]
    [InlineData(Four, 0)]
    [InlineData(Four, 1)]
    [InlineData(Four, 2)]
    public void WhoIsHandedOverAfterAShotIsToldOfItOnce(int who, int turnsAfter)
    {
        foreach (var (first, isLate, heldFor) in from first in (int[])[West, East] from isLate in (bool[])[false, true] from heldFor in (uint[])[0, 1, 7] select (first, isLate, heldFor))
        {
            var world = OverTheBorder();
            world.Order = [first, 3 - first];
            world.IsLate = _ => isLate;
            world.HeldFor = heldFor;
            var fired = world.Turn + 1;
            world[West].Press(One, Burst, 1, fired);
            world.Goes = id => id == who && world.Turn == fired + turnsAfter && world.HandOvers.Count == 0;
            world.Run(20);

            var it = $"{first} first, late {isLate}, held for {heldFor}";
            Assert.Equal((it, 1, who), (it, world.HandOvers.Count, world.HandOvers[0].Player));
            if (world.Told.Count == 0)
            {
                // He was on his way before it could be fired.
                Assert.Equal((Two, 0, East), (who, turnsAfter, first));
                continue;
            }

            var shot = Assert.Single(world.Told).Shot;
            Assert.Equal(fired, shot.Turn);
            var heft = world.TakenBy(Two).Contains(shot) ? Hit : None;
            Assert.True(heft == Hit || (who, turnsAfter) == (Two, 0), $"{it}: it was not taken");
            foreach (var player in Enumerable.Range(One, 4))
            {
                // One who is on his way himself is not seen, so his shot may then be heard.
                var heard = world.HeardBy.Count(h => h.Player == player);
                Assert.True(heard == 0 || (who == One && player != One), $"{it}: player {player} hears it");
                var told = Assert.Single(world.SeenBy, s => s.Player == player);

                // Nor is he who is hit then, by those on the side he goes to, for as long as his hand-over is held: they are told of the shot without him.
                var knowsHim = player is One or Two || world.InSightOf[(told.Turn, player)].Contains(Two);
                Assert.True(knowsHim || (who == Two && heldFor > 0), $"{it}: player {player} does not see him");
                var shown = new ToldShot(heard == 0 ? One : 0, knowsHim ? Two : 0, Burst, knowsHim ? heft : None, told.Shot.Ago);
                Assert.Equal((it, player, shown, fired), (it, player, told.Shot, told.FiredIn));
            }
        }
    }

    // It stands behind half of the car and sees neither: it hears the shot, once, wherever it is when that is told.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void WhoIsHandedOverAndDoesNotSeeHimHearsItOnce(int turnsAfter)
    {
        var half = Middle("K1");
        foreach (var isLate in (bool[])[false, true])
        {
            var world = new TwoServers(Ours, () => new Cell { Fight = World(Ours), Car = true }) { AllAreNear = true, Order = [West, East], IsLate = _ => isLate };
            world[West].Join(One, By(half, -1_000, 0), "abc");
            world[East].Join(Two, By(half, -1_000, -1_500), "abc");
            world[West].Join(Three, By(half, 700, 300), "abc");
            world.Run(Seen);
            Assert.Equal(Two, world[West].Mark(One, world.Turn));
            world.Run(FullOnStill);
            var fired = world.Turn + 1;
            world[West].Press(One, Burst, 1, fired);
            world.Goes = id => id == Three && world.Turn == fired + turnsAfter && world.HandOvers.Count == 0;
            world.Run(12);

            Assert.Single(world.HandOvers);
            Assert.Single(world.Felt);
            Assert.Equal([One, Two], world.SeenBy.Select(s => s.Player).Order());
            Assert.Equal([Three], world.HeardBy.Select(h => h.Player));
        }
    }

    // Four who walk over the line and back while they fire at each other, with copies a turn late or not and hand-overs held for a while:
    // each is told of each shot once, seen or heard, of his own with what it did, and of no harm that nobody took. One who is on his way is
    // not seen on the side he goes to until he has come there, and then not named there either.
    [Fact]
    public void WhoWalksOverTheLineIsToldOfEveryShotOnce()
    {
        const int turnsAWay = 30;
        var (own, over, taken, named, unnamed) = (0, 0, 0, 0, 0);
        for (var seed = 0; seed < 10; seed++)
        {
            var random = new Random(seed);
            var figures = Ours with { SuitTenths = 90_000 };
            var world = new TwoServers(figures) { Walks = true };
            int[] all = [One, Two, Three, Four];
            all.ToList().ForEach(id => world[id % 2 == 1 ? West : East].Join(id, Now(id), "abc"));
            world.IsLate = _ => random.Next(3) == 0;
            world.Acts = server =>
            {
                foreach (var id in all)
                {
                    if (world[server].Update(id, new PlayerState(2 * world.Turn, Now(id))) == UpdateResult.Ignored)
                    {
                        continue;
                    }

                    world[server].Mark(id, world.Turn);
                    world[server].Press(id, Burst, 1, world.Turn);
                }
            };
            for (var turn = 0; turn < 600; turn++)
            {
                world.Order = random.Next(2) == 0 ? [West, East] : [East, West];
                world.HeldFor = seed % 2 == 1 && random.Next(4) == 0 ? (uint)random.Next(4) : 0;
                world.Run(1);
            }

            world.Acts = null;
            world.HeldFor = 0;
            world.Run(12);

            var harms = all.SelectMany(world.TakenBy).ToHashSet();
            var isTold = world.SeenBy.ToLookup(s => (s.Player, s.Shot.Shooter, s.FiredIn));
            foreach (var (_, shot) in world.Told)
            {
                foreach (var player in all)
                {
                    var told = isTold[(player, shot.Who, shot.Turn)].ToList();
                    Assert.True(told.Count == 1 || (told.Count == 0 && player != shot.Who), $"seed {seed}: player {player} is told of {shot} {told.Count} times");
                    foreach (var t in told)
                    {
                        var knowsHim = player == shot.Who || player == shot.At || world.InSightOf[(t.Turn, player)].Contains(shot.At);
                        var what = knowsHim ? (shot.At, harms.Contains(shot) ? shot.Heft : None) : (0, None);
                        Assert.Equal((seed, player, shot, what), (seed, player, shot, (t.Shot.Target, t.Shot.Heft)));
                        (named, unnamed) = (named + (knowsHim ? 1 : 0), unnamed + (knowsHim ? 0 : 1));
                    }
                }

                own++;
                over += world.OwnTargets.Contains(shot) ? 0 : 1;
                taken += harms.Contains(shot) ? 1 : 0;
            }

            Assert.All(all, p => Assert.Equal((seed, p, world.Told.Count), (seed, p, world.SeenBy.Count(s => s.Player == p && s.Shot.Shooter != 0) + world.HeardBy.Count(h => h.Player == p))));
            Assert.All(world.SeenBy.Where(s => s.Shot.Shooter == 0), s => Assert.Contains(harms, h => h.At == s.Shot.Target && h.Turn == s.FiredIn && h.Heft == s.Shot.Heft));

            State Now(int id)
            {
                var step = (int)((world.Turn + (uint)(id * 11)) % (2 * turnsAWay));
                var x = (step < turnsAWay ? step : (2 * turnsAWay) - step) * 40;
                return new(id % 2 == 1 ? -600 + x : 600 - x, id * 300, 0);
            }
        }

        Assert.True(named > 50 * unnamed, $"{unnamed} of {named + unnamed} are told of no target, where all stand in the open");
        Assert.True(over > 1_500 && own - over > 500 && taken < own, $"hardly tried: {own} shots, {over} over the line, {taken} taken");
    }

    // Forty about the car, any of whom goes to the other server now and then. One shot in eight turns, so that each can be asked about.
    [Fact]
    public void WhoIsHandedOverIsToldOfEveryShotInExactlyOneWay()
    {
        const int people = 40;
        var middle = Middle("M");
        var figures = Ours with { SuitTenths = 90_000, PressKeptTurns = 0 };
        var random = new Random(4);
        var world = new TwoServers(figures, () => new Cell { Fight = World(figures), Car = true }) { AllAreNear = true };
        var at = Enumerable.Range(1, people).ToDictionary(id => id, id => By(middle, random.Next(-3_000, 3_000), random.Next(-3_000, 3_000)));
        foreach (var (id, place) in at)
        {
            world[id % 2 == 0 ? East : West].Join(id, place, "abc");
        }

        world.Run(Seen);
        world.IsLate = _ => random.Next(3) == 0;
        world.Goes = _ => random.Next(12) == 0;
        var shooter = 0;
        world.Acts = server =>
        {
            foreach (var id in at.Keys.Where(id => world[server].SaveOf(id) is not null))
            {
                world[server].Mark(id, world.Turn);
                if (id == shooter)
                {
                    world[server].Press(id, Burst, 1, world.Turn);
                }
            }
        };
        for (var turn = 0; turn < 1_600; turn++)
        {
            world.Order = random.Next(2) == 0 ? [West, East] : [East, West];
            shooter = turn % 8 == 0 ? random.Next(1, people + 1) : 0;
            world.Run(1);
        }

        world.Goes = _ => false;
        world.Run(8);
        Assert.True(world.Told.Count > 80 && world.HandOvers.Count > 4_000, $"only {world.Told.Count} shots and {world.HandOvers.Count} hand-overs");
        var (bySight, byEar) = (0, 0);
        foreach (var (_, shot) in world.Told)
        {
            foreach (var player in at.Keys)
            {
                var saw = world.SeenBy.Count(s => s.Player == player && s.Shot.Shooter == shot.Who && s.FiredIn == shot.Turn);
                var heard = world.HeardBy.Count(h => h.Player == player && h.Turn >= shot.Turn && h.Turn < shot.Turn + 8);
                Assert.True(saw + heard == 1, $"player {player} saw {shot} {saw} times and heard it {heard} times");
                (bySight, byEar) = (bySight + saw, byEar + heard);
            }
        }

        Assert.True(bySight > 1_000 && byEar > 500, $"hardly tried: {bySight} by sight and {byEar} by ear");
    }

    // What he brings is told when nobody has said what it did after two turns, and it is not kept for ever.
    [Fact]
    public void WhatHeBringsIsToldAndThenForgotten()
    {
        var from = New(default(State));
        Run(from, 1, 10);
        from.TakeShots([new FightShot(9, 4, 10, 77, 0, Burst, None)], 11);
        from.RunFight(11);
        var handOver = from.Release(One)!;

        var to = New();
        Run(to, 1, 10);
        to.Adopt(handOver);
        to.SetShadows(2, [new Other(9, new(1_000, 0, 0)), new Other(77, new(0, 1_000, 0))], 11);
        Run(to, 11);
        Assert.Empty(Told(to));
        to.SetShadows(2, [new Other(9, new(1_000, 0, 0)), new Other(77, new(0, 1_000, 0))], 12);
        Run(to, 12);
        Assert.Equal([(One, 12u, new ToldShot(9, 77, Burst, None, 2))], Told(to));

        // It goes along once more as one that he has been told of, and nothing of it is left when it is old.
        Run(to, 13);
        Assert.Empty(Told(to));
        var again = to.Release(One)!;
        Assert.Equal((0, new ShotKey(9, 10)), (again.Shots!.NotTold.Length, Assert.Single(again.Shots.Told)));
        to.Adopt(again);
        Run(to, 14, 50);
        var last = to.Release(One)!.Shots!;
        Assert.Equal((0, 0), (last.NotTold.Length, last.Told.Length));

        // Nor does the server itself keep what it told: whoever is on his way so long that it is old has missed nothing.
        to.HearFrom(2, [new LoudSound((byte)LoudKind.Shot, 1_000, 0, 64, 9)], 65);
        to.TakeShots([new FightShot(9, 5, 64, 77, 0, Burst, Hit)], 65);
        Run(to, 65);
        to.HeardToSend(65);
        var missed = handOver with { Shots = new(0, [], []) };
        to.Adopt(missed);
        to.SetShadows(2, [new Other(9, new(1_000, 0, 0)), new Other(77, new(0, 1_000, 0))], 66);
        Run(to, 66);
        Assert.Equal([(One, 66u, new ToldShot(9, 77, Burst, Hit, 2))], Told(to));
        to.Release(One);
        Run(to, 67, 50);
        to.Adopt(missed);
        to.SetShadows(2, [new Other(9, new(1_000, 0, 0)), new Other(77, new(0, 1_000, 0))], 117);
        Run(to, 117);
        Assert.Empty(Told(to));
        Assert.Empty(to.HeardToSend(117));
    }

    // He is let go after the fight of a turn. What that turn tells he has not been told yet before the tick, and has after it; and so
    // with a shot that is only heard there, of which the server can say no more than whether it is done with.
    [Fact]
    public void WhatHeHasBeenToldOfIsSaidByTheTurnHeIsLetGoIn()
    {
        var shot = new FightShot(9, 4, 10, 77, 0, Burst, Hit);
        var before = Comes();
        var handOver = before.Release(One)!;
        Assert.Equal(new ShotsBrought(7, [shot], []), handOver.Shots);

        var after = Comes();
        after.Tick(11);
        after.HeardToSend(11);
        Assert.Equal(new ShotsBrought(7, [], [new(9, 10), new(8, 10)]), after.Release(One)!.Shots);

        // What it did he brings himself, also to a server that has heard nothing of it.
        var to = New();
        Run(to, 1, 10);
        to.Adopt(handOver);
        to.SetShadows(2, [new Other(9, new(1_000, 0, 0)), new Other(77, new(0, 1_000, 0))], 11);
        Run(to, 11);
        Assert.Equal([(One, 11u, new ToldShot(9, 77, Burst, Hit, 1))], Told(to));

        // Where he does not see the one who was hit he is told without him, by what he brings as by anything else.
        to = New();
        Run(to, 1, 10);
        to.Adopt(handOver);
        to.SetShadows(2, [new Other(9, new(1_000, 0, 0))], 11);
        Run(to, 11);
        Assert.Equal([(One, 11u, new ToldShot(9, 0, Burst, None, 1))], Told(to));

        Cell Comes()
        {
            var cell = New(default(State));
            Run(cell, 1, 10);
            cell.HearFrom(3, [new LoudSound((byte)LoudKind.Shot, 40_000, 0, 10, 8)], 11);
            cell.TakeShots([shot], 11);
            cell.RunFight(11);
            return cell;
        }
    }

    [Fact]
    public void AHandOverKeepsWhatHeHasBeenToldOfAndAnOldOneHasNone()
    {
        var waits = new FightShot(9, 4, 10, 77, 0, Burst, None);
        var handOver = new HandOver(One, new State(1, 2, 3), 4, Shots: new(8, [waits, waits with { Turn = 11, Heft = Hit }], [new(9, 9), new(8, 10)]));
        Assert.Equal(handOver, Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(handOver)));
        Assert.NotEqual(handOver, handOver with { Shots = new(8, [waits], [new(9, 9), new(8, 10)]) });

        var fields = (object[])MessagePackSerializer.Deserialize<object>(Codec.EncodeInternal(handOver))!;
        Assert.Equal(27, fields.Length);
        Assert.Null(Codec.DecodeInternal<HandOver>(MessagePackSerializer.Serialize<object>(fields[..26])).Shots);

        // The harm goes to the server of the one who is hit and never along with somebody else.
        Assert.Null(Codec.TryDecodeInternal<HandOver>(Codec.EncodeInternal(handOver with { Shots = new(8, [waits with { HarmTenths = 310 }], []) })));
        Assert.Null(Codec.TryDecodeInternal<HandOver>(Codec.EncodeInternal(handOver with { Shots = new(8, [], [new(0, 9)]) })));

        // A saved one has none, so nothing of it is told the next evening; nor has one in a world without a fight.
        var cell = New(default(State));
        Run(cell, 1, 2);
        Assert.Null(cell.SaveOf(One)!.Shots);
        Assert.NotNull(cell.Release(One)!.Shots);
        Assert.Null(Place(new Cell(), default(State)).Release(One)!.Shots);
    }

    // One who stands near the one who fires, and not near the one who is hit, has it from the server of the latter.
    [Fact]
    public void TheWordGoesToThoseNearTheShooterToo()
    {
        var his = New(default(State));
        his.NeighboursNear = at => new HashSet<int> { at.XCm < -5_000 ? 4 : 1 };
        Run(his, 1, 10);
        his.HearFrom(1, [new LoudSound((byte)LoudKind.Shot, -9_000, 0, 10, 9)], 11);
        var shot = new FightShot(9, 1, 10, One, 310, Burst, Hit);
        his.TakeShots([shot], 11);
        Run(his, 11);
        var word = shot with { HarmTenths = 0 };
        Assert.Equal([word, word], his.ShotsFor(1).Concat(his.ShotsFor(4)));
    }
}
