using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;
using static Gametest.Rules.Tests.Fights.CellWatchTests;

namespace Gametest.Rules.Tests.Fights;

/// <summary>
/// The one who keeps watch gets behind something in a cell, and comes round one who does: by steps that the cell judges as anybody's, on the ground, at the car's
/// own things and spots. Places are in centimetres from the car's middle, and the figures are the tests' own.
/// </summary>
public class CellWatchCoverTests
{
    private const int Player = 1;
    private const int LooksBefore = 4;
    private const int Rests = 120;
    private const int Sits = 120;

    private static readonly OpponentCoverFigures Cover = new()
    {
        HurtPercent = 15,
        HurtOverTurns = 50,
        BeyondCm = 1_100,
        WithinCm = 1_400,
        LooksBeforeTurns = LooksBefore,
        StaysTurns = 60,
        DrivenOutTurns = 25,
        RestsTurns = Rests,
        SitsTurns = Sits,
    };

    // A short shot takes 105 thousandths of his suit, or 70 of 100 of that behind a thin thing: two of them in the open hurt him enough.
    private static readonly FightFigures Figures = AsPlanned with { Opponent = AsPlanned.Opponent! with { Cover = Cover } };
    private static readonly WatchWorld World = new(TheCar.Watch, TheCar.Spots);

    private static readonly State InTheYard = FromTheMiddle(-300, 100);
    private static readonly State AtTheShoe = FromTheMiddle(-120, 0);
    private static readonly (int XCm, int ZCm) E1 = TheCar.Spots.Where(s => s.Name == "E1").Select(s => (s.XCm, s.ZCm)).Single();

    // From the look to the spot, from the north of the first leg: nine metres.
    [Fact]
    public void HeGetsThereByOrdinarySteps()
    {
        var watch = RunsForE1(Figures);
        var (from, paces, steps, was) = (watch.Him, new List<Pace>(), new List<int>(), watch.Him);
        while (At(watch.Him) != E1)
        {
            watch.Run(1);
            steps.Add(Cell.DistanceCm(was, watch.Him));
            was = watch.Him;
            Assert.Equal((watch.Turn, 0), (watch.Turn, watch.Raised));
            if (watch.Turn % Buoy.DecideEveryTurns == 0)
            {
                var copy = watch.Cell.Copies.Single(c => c.PlayerId == Watch.Id);
                paces.Add(copy.Strolls ? Pace.Stroll : (Pace)copy.Pace);
            }

            Assert.True(steps.Count < 40, "He never gets there.");
        }

        Assert.InRange(Cell.DistanceCm(from, watch.Him), 600, 1_000);

        // He turns first, and the last step is as long as it needs to be.
        Assert.All(steps.Skip(3).SkipLast(1), way => Assert.InRange(way, 32, 68));
        Assert.InRange(steps.Skip(3).SkipLast(1).Average(), 44, 52);
        Assert.Contains(Pace.Walk, paces);
        Assert.All(paces.Skip(1).SkipLast(1), pace => Assert.Equal(Pace.Walk, pace));
        Assert.DoesNotContain(watch.Said, s => s.Did == WatchDid.Refused);

        // There he stands, and has the weapon up again at the one who is in the yard.
        watch.Run(20, () => Assert.Equal((watch.Turn, E1), (watch.Turn, At(watch.Him))));
        Assert.Equal(Player, watch.Raised);
        Assert.InRange(Math.Abs(Turned(watch.Him.HeadingCentiDegrees + 9_000)), 0, 200);
    }

    [Theory]
    [InlineData(40, 490, 500)]
    [InlineData(4, 230, 268)]
    public void SkippedTurnsTakeHimNoFartherThanTheSpot(int leftOut, int leastCm, int mostCm)
    {
        var watch = RunsForE1(Figures);
        watch.Run(LooksBefore + 3);
        var was = watch.Him;
        Assert.InRange(Away(was, E1), 400, 1_000);
        watch.Turn += (uint)leftOut;
        watch.Run(1);
        Assert.InRange(Cell.DistanceCm(was, watch.Him), leastCm, mostCm);
        for (var left = Away(watch.Him, E1); left > 0; left = Away(watch.Him, E1))
        {
            was = watch.Him;
            watch.Run(1);
            Assert.Equal(Away(was, E1), Cell.DistanceCm(was, watch.Him) + Away(watch.Him, E1), 1.0);
            Assert.True(watch.Turn < Start + 1_000);
        }

        // And with as many left out a step before it he is there, and no farther.
        watch = RunsForE1(Figures);
        while (Away(watch.Him, E1) > 200)
        {
            watch.Run(1);
        }

        Assert.NotEqual(E1, At(watch.Him));
        watch.Turn += (uint)leftOut;
        watch.Run(1);
        Assert.Equal(E1, At(watch.Him));
        watch.Run(5, () => Assert.Equal(E1, At(watch.Him)));
        Assert.DoesNotContain(watch.Said, s => s.Did == WatchDid.Refused);
    }

    // The long burst is begun when he looks at the spot, and strikes him when he runs.
    [Fact]
    public void SlowedHeWalksTheRest()
    {
        var watch = RunsForE1(WithHeavy(Figures, h => h with { OnlyWalksTurns = 200 }));
        watch.Acts = null;
        FightsBack(watch, Player, Watch.Id, every: 1, Heavy);
        while (!watch.Events.Exists(e => e is { Kind: FightEventKind.Went, Ability: FightAbility.CoveringFire, At: Watch.Id, HarmTenths: > 0 }))
        {
            Assert.NotEqual(E1, At(watch.Him));
            watch.Run(1);
        }

        watch.Acts = null;
        var (was, steps) = (watch.Him, new List<int>());
        Assert.InRange(Away(was, E1), 200, 900);
        while (At(watch.Him) != E1)
        {
            watch.Run(1);
            steps.Add(Cell.DistanceCm(was, watch.Him));
            was = watch.Him;
            Assert.True(watch.Cell.Copies.Single(c => c.PlayerId == Watch.Id).Strolls);
            Assert.True(steps.Count < 100, "He never gets there.");
        }

        Assert.All(steps.SkipLast(1), way => Assert.InRange(way, 10, 24));
        Assert.True(steps.Count > 10);
        Assert.DoesNotContain(watch.Said, s => s.Did is WatchDid.Refused or WatchDid.Stuck);
    }

    // What his messages say that he has lost he is told once, in all and as late as what he sees.
    [Fact]
    public void HisHurtIsNotLostWhenTurnsAre()
    {
        const int Late = 12;
        var (eyes, self) = (new WatchEyes(Late), default(OpponentSelf));
        foreach (var (turn, you) in new (uint, You)[] { (1, new(93, 0, 7)), (2, new(93, 0, 0)), (3, new(87, 0, 6)), (4, new(87, 0, 0)), (5, new(0, 0, 4)), (6, new(0, 0, 1)), (7, new(0, 0, 0)), (8, new(0, 0, 1)) })
        {
            eyes.Take(new(turn, [], you));
        }

        Assert.Equal((0, false), Told(Late));
        Assert.Equal((13, true), Told(4 + Late));
        Assert.Equal((0, false), Told(4 + Late));

        // When the suit is gone, or goes with it, any hit is all of it.
        Assert.Equal((100, true), Told(5 + Late));
        Assert.Equal((100, true), Told(6 + Late));
        Assert.Equal((0, false), Told(7 + Late));
        Assert.Equal((100, true), Told(8 + Late));

        (int, bool) Told(uint turn) => eyes.Now(turn, self) is var sees ? (sees.HitPercent, sees.IsHit) : default;
    }

    // What the file lets through a thin thing of what hits him in the open; and from behind his back all of it.
    [Fact]
    public void TheHitThatCoverTookIsLess()
    {
        var watch = AtE1(Figures with { Opponent = Figures.Opponent! with { Cover = Cover with { StaysTurns = 200 } } });
        Assert.Equal(Hit(Figures.ThinLets), HitBy(watch, Player));
        watch.Joins(2, _ => FromTheMiddle(3_100, 100));
        Assert.Equal(Hit(1_000), HitBy(watch, 2));
        Assert.Equal(E1, At(watch.Him));
        Assert.Equal(Hit(Figures.ThinLets), HitBy(watch, Player));

        static int Hit(int perMille) => Figures.Of(FightAbility.ControlledBurst)!.HarmTenths * perMille / 1_000;

        static int HitBy(Steered watch, int player)
        {
            var had = HimIn(watch.Cell).SuitTenths;
            for (var i = 0; HimIn(watch.Cell).SuitTenths == had; i++)
            {
                // With a whole lock.
                Assert.True(i < 60, "Nobody hits him.");
                watch.Cell.Mark(player, watch.Turn + 1, Watch.Id);
                if (watch.Cell.FighterOf(player)!.Lock == FightLock.Full)
                {
                    watch.Cell.Press(player, Burst, 1, watch.Turn + 1);
                }

                watch.Run(1);
            }

            return had - HimIn(watch.Cell).SuitTenths;
        }
    }

    // He is the one server's, and all the ground that he walks and runs on is the other's, as where the line goes between his round and the spot. The
    // one he fights is there too.
    [Fact]
    public void FromHisSpotHeFightsOverTheLine()
    {
        const int West = TwoServers.West;
        const int East = TwoServers.East;
        var world = new TwoServers(
            Figures,
            () => new Cell(Ground.SmallWorld) { Car = true, Fight = new(Figures, TwoServers.Seed, "{}"), Trial = new(new TrialRules(60, 100), _ => World.FirstPost), Watch = World },
            -125_000)
        {
            Walks = true,
            AllAreNear = true,
        };
        world[West].Join(Player, InTheYard, "abc", 1);
        var said = new List<(uint Turn, WatchSaid Said)>();
        world.Acts = server =>
        {
            world[server].KeepWatch(world.Turn, server == East);
            if (server == East)
            {
                world[East].Steer(world.Turn);
                said.AddRange(world[East].WatchToLog().Select(s => (world.Turn, s)));
            }
            else if (world.Turn > TwoServers.Start + 20)
            {
                world[West].Mark(Player, world.Turn, Watch.Id);
                if (world.Turn % 12 == 0)
                {
                    world[West].Press(Player, Burst, 1, world.Turn);
                }
            }
        };

        var there = 0;
        var counts = new List<int>();
        for (var i = 0; i < 300; i++)
        {
            world.Run(1);
            Assert.Equal((i, East), (i, world.ServerOf(Watch.Id)));
            counts.Add(world.StateOf(Player).Others.Count(o => o.PlayerId == Watch.Id));
            there += At(HimOn(world[East])) == E1 ? 1 : 0;
        }

        Assert.Empty(world.HandOvers);
        Assert.True(counts.Skip(5).All(c => c == 1), string.Join("", counts));
        Assert.Contains(said, s => s.Said == new WatchSaid(WatchDid.TakesCover, Player, At: "E1"));
        Assert.DoesNotContain(said, s => s.Said.Did is WatchDid.Refused or WatchDid.Stuck);
        Assert.InRange(there, Cover.StaysTurns, 2 * Cover.StaysTurns);

        // From there he fires over it, and what he is fired at from over there is what a thin thing lets through.
        var stands = said.First(s => s.Said.Did == WatchDid.TakesCover).Turn;
        var hits = world.Felt.Count(f => f is { Server: East, Shot: { Who: Player, HarmTenths: 147 } });
        Assert.InRange(hits, 2, 10);
        Assert.Contains(said, s => s.Turn > stands + 20 && s.Turn < stands + 60 && s.Said is { Did: WatchDid.Presses, Ability: FightAbility.ControlledBurst });
        Assert.Contains(world.Felt, f => f is { Server: West, Shot: { Who: Watch.Id, At: Player, HarmTenths: > 0 } });
    }

    // The map gives his post away while he runs, and then gives it back: he is whole, at his first post, and has no spot in mind, nor any that he has left.
    [Fact]
    public void WhoGivesHimAwayMidWayGetsHimNew()
    {
        var watch = RunsForE1(Figures);
        watch.Run(LooksBefore + 6);
        Assert.True(Away(watch.Him, E1) > 100);
        watch.Acts = null;
        watch.IsHis = false;
        watch.Run(5, () => Assert.DoesNotContain(watch.Cell.Members, m => m.PlayerId == Watch.Id));
        Assert.DoesNotContain(watch.Said, s => s.Did is WatchDid.LeavesCover);

        watch.IsHis = true;
        watch.Run(40, () => Assert.Equal(At(World.FirstPost), At(watch.Him)));
        Assert.Equal(Figures.SuitTenths, HimIn(watch.Cell).SuitTenths);
        Assert.Single(watch.Said, s => s.Did == WatchDid.TakesCover);

        // One who had left a spot would not go for one again so soon.
        var born = watch.Turn - 40;
        HurtsHim(watch, atLeastZCm: 300);
        Assert.True(watch.Turn < born + Rests, $"{watch.Turn - born}");
    }

    // The log: where he goes, and why the weapon is down. He stands there his time, and goes back; or one comes round it and he is driven out.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheLogTellsWhereHeTakesCover(bool isDrivenOut)
    {
        var watch = AtE1(Figures with { Opponent = Figures.Opponent! with { Cover = Cover with { StaysTurns = isDrivenOut ? 200 : 60 } } }, turn => isDrivenOut ? turn + 5 : uint.MaxValue);
        var took = watch.Said.Single(s => s.Did == WatchDid.TakesCover).Turn;
        while (watch.Said.All(s => s.Did != WatchDid.LeavesCover))
        {
            watch.Run(1);
            Assert.True(watch.Turn < took + 200);
        }

        watch.Run(Cover.DrivenOutTurns + 5);
        var fight = watch.Log.Where(l => l.Turn >= took && l.Said.Did is not (WatchDid.Presses or WatchDid.AtPost)).Select(l => l.Said.Line()).ToList();
        string[] takes = ["lowers the weapon, from player 1", "takes cover at E1", "raises the weapon at player 1"];
        Assert.Equal(isDrivenOut ? [.. takes, "lowers the weapon, from player 1", "leaves cover at E1", "raises the weapon at player 1"] : [.. takes, "leaves cover at E1"], fight);

        // He is on his round again.
        watch.Run(20);
        Assert.InRange(Away(watch.Him, RoundWalk.At(TheCar.Watch, RoundWalk.Nearest(TheCar.Watch, watch.Him.XCm, watch.Him.ZCm))), 0, 1);
        Assert.DoesNotContain(watch.Said, s => s.Did is WatchDid.Refused or WatchDid.Stuck);
    }

    // When nobody is there to fight any more he goes back from the spot without a stop, though the nearest place of his round is never quite straight ahead of him.
    [Fact]
    public void AfterTheFightHeGoesBackWithoutAStop()
    {
        var watch = AtE1(Figures with { Opponent = Figures.Opponent! with { GivesUpTurns = 20 } });
        watch.Acts = null;
        watch.Leaves(Player);
        while (watch.Said.All(s => s.Did != WatchDid.GivesUp))
        {
            watch.Run(1);
        }

        Assert.Equal(WatchDid.LeavesCover, watch.Said.Last(s => s.Did is WatchDid.LeavesCover or WatchDid.TakesCover).Did);
        var (was, ways) = (watch.Him, new List<int>());
        watch.Run(80, () =>
        {
            ways.Add(Cell.DistanceCm(was, watch.Him));
            was = watch.Him;
        });
        var going = ways.SkipWhile(w => w == 0).TakeWhile(w => w > 0).ToList();
        Assert.True(going.Sum() >= 50, string.Join(", ", ways));
        Assert.DoesNotContain(watch.Said, s => s.Did is WatchDid.Refused or WatchDid.Stuck);
    }

    // A spot with a crate on the way to it, which no spot of the car has: he comes up to the crate, is refused there, and lets it be after a second.
    [Fact]
    public void WhoIsRefusedOnTheWayToASpotGivesItUp()
    {
        var (xCm, zCm) = At(FromTheMiddle(1_130, -40));
        var watch = RunsForE1(Figures, new(TheCar.Watch, [new("E1", xCm, zCm, [0])]), fromZCm: 100, toZCm: 560, window: _ => FromTheMiddle(3_100, 700));
        var took = watch.Turn;
        while (watch.Said.All(s => s.Did != WatchDid.Stuck))
        {
            watch.Run(1);
            Assert.True(watch.Turn < took + 60, $"{watch.Him.XCm - TheCar.Watch.MiddleXCm}, {ZOf(watch.Him)}: {string.Join("; ", watch.Log.Select(l => $"{l.Turn} {l.Said.Line()}"))}");
        }

        Assert.Equal("gets nowhere on the way to E1", watch.Log[^1].Said.Line());
        Assert.InRange(watch.Said.Count(s => s.Did == WatchDid.Refused), 1, 2);
        Assert.DoesNotContain(watch.Said, s => s.Did == WatchDid.LeavesCover);
        watch.Run(60);
        Assert.Equal(Player, watch.Raised);
        Assert.InRange(Away(watch.Him, RoundWalk.At(TheCar.Watch, RoundWalk.Nearest(TheCar.Watch, watch.Him.XCm, watch.Him.ZCm))), 0, 1);
    }

    // One sits at the brake shoe, and he runs round to where it stands in the open.
    [Fact]
    public void HeComesRoundWhoSits()
    {
        var watch = InAFight(Figures, AtTheShoe);
        while (watch.Said.All(s => s.Did != WatchDid.ComesRound))
        {
            watch.Run(1);
            Assert.True(watch.Turn < Start + 400, "He never comes.");
        }

        Assert.Equal((WatchDid.ComesRound, Player, "comes round player 1, who stays behind something"), (watch.Said[^1].Did, watch.Said[^1].Whom, watch.Log[^1].Said.Line()));
        Assert.Equal(0, watch.Raised);
        var (was, steps) = (watch.Him, new List<int>());
        while (watch.Raised == 0)
        {
            watch.Run(1);
            steps.Add(Cell.DistanceCm(was, watch.Him));
            was = watch.Him;
            Assert.True(steps.Count < 130, "He never gets there.");
        }

        Assert.True(steps.Count > 15, string.Join(", ", steps));
        Assert.All(steps.Skip(3).SkipLast(1), way => Assert.InRange(way, 5, 68));
        Assert.Equal(Covered.Open, FromHim(watch, AtTheShoe));

        // There he goes to and fro where it stands in the open, and sets out no more.
        watch.Run(300, () => Assert.Equal((watch.Turn, Covered.Open), (watch.Turn, FromHim(watch, AtTheShoe))));
        Assert.Single(watch.Said, s => s.Did == WatchDid.ComesRound);
        Assert.DoesNotContain(watch.Said, s => s.Did is WatchDid.Refused or WatchDid.Stuck);
    }

    // What he sees is old, also whether the other is hidden from him. One who stands at a corner of the hull and takes a step there may make him look for it
    // at a run a time or two, and then he has it before him: he does not go to and fro there without an end. He is so far on his round
    // when it joins. By the game's own figures, and with suits that last.
    [Theory]
    [InlineData(0, -976, 1_206, -1_020, 1_295)]
    [InlineData(700, -976, 1_206, -1_020, 1_295)]
    [InlineData(4_000, 976, -1_306, 1_020, -1_395)]
    [InlineData(7_000, 976, -1_306, 1_020, -1_395)]
    public void AStepAtACornerDoesNotKeepHimRunning(int startCm, int fromXCm, int fromZCm, int toXCm, int toZCm)
    {
        var figures = FightFile.Parse(ClientProject.RepoFile("cluster", "fight.json")) with { SuitTenths = 100_000, HarmVariesPerMille = 0 };
        var steps = uint.MaxValue;
        var watch = new Steered(figures, World);
        for (var gone = 0; gone < startCm;)
        {
            var stood = watch.Him;
            watch.Run(1);
            gone += Cell.DistanceCm(stood, watch.Him);
        }

        watch.Joins(Player, turn =>
        {
            var share = turn < steps ? 0 : Math.Min(1, (turn - steps) / 12.0);
            return FromTheMiddle(fromXCm + (int)((toXCm - fromXCm) * share), fromZCm + (int)((toZCm - fromZCm) * share));
        });
        watch.Run(700);
        Assert.Equal(Player, watch.Raised);
        steps = watch.Turn + 1;
        var (looks, slow, open, was) = (0, 0, 0, watch.Him);
        watch.Run(1_000, () =>
        {
            var isFast = Cell.DistanceCm(was, watch.Him) > 24;
            looks += isFast && slow >= 5 ? 1 : 0;
            (slow, was) = (isFast ? 0 : slow + 1, watch.Him);
        });
        Assert.InRange(looks, 1, 2);
        watch.Run(1_000, () =>
        {
            Assert.Equal((watch.Turn, Player), (watch.Turn, watch.Raised));
            Assert.InRange(Cell.DistanceCm(was, watch.Him), 0, 24);
            was = watch.Him;
            open += FromHim(watch, FromTheMiddle(toXCm, toZCm)) == Covered.Open ? 1 : 0;
        });
        Assert.Equal(1_000, open);
        Assert.DoesNotContain(watch.Said, s => s.Did is WatchDid.Refused or WatchDid.Stuck);
    }

    // Where a place from which it stands in the open is a few steps off he walks there. The weapon stays up, and the lock that he has by the rules is never
    // less for it: he fires on the way or as soon as he is there.
    [Fact]
    public void AFewStepsRoundHeKeepsHisLock()
    {
        var at = (X: -120.0, Z: 0.0);
        var to = at;
        var watch = InAFight(Figures with { SuitTenths = 60_000 }, _ =>
        {
            // At a creep, from one place beside the shoe to another.
            var (dx, dz) = (to.X - at.X, to.Z - at.Z);
            var left = Math.Sqrt((dx * dx) + (dz * dz));
            at = left <= 15 ? to : (at.X + (dx * 15 / left), at.Z + (dz * 15 / left));
            return FromTheMiddle((int)Math.Round(at.X), (int)Math.Round(at.Z));
        });
        while (watch.Said.All(s => s.Did != WatchDid.ComesRound) || watch.Raised == 0)
        {
            watch.Run(1);
        }

        // It goes a metre or so, so that it has its place still and is covered again from where he is.
        var stands = new[] { (-120, -100), (-120, 0), (-120, 100), (-120, -60) };
        var (seen, came) = (0, watch.Said.Count(s => s.Did == WatchDid.ComesRound));
        for (var i = 0; i < 40 && seen == 0; i++)
        {
            to = stands[i % stands.Length];
            for (var turn = 0; turn < 400 && seen == 0; turn++)
            {
                watch.Run(1);
                var now = watch.Said.Count(s => s.Did == WatchDid.ComesRound);
                seen = now > came && watch.Raised == Player ? now : 0;
                came = now;
            }
        }

        Assert.True(seen > 0, "He never walks.");
        var (since, had, pressed) = (watch.Turn, HimIn(watch.Cell).Lock, watch.Presses.Count);
        watch.Run(40, () =>
        {
            Assert.Equal((watch.Turn, Player, true), (watch.Turn, HimIn(watch.Cell).Marked, HimIn(watch.Cell).Lock >= had));
            had = HimIn(watch.Cell).Lock;
        });
        Assert.Equal(FightLock.Full, had);
        Assert.True(watch.Presses.Count > pressed);
        Assert.DoesNotContain(watch.Said, s => s.Turn >= since && s.Did is WatchDid.Lowers or WatchDid.Refused);
    }

    // A round that no step leads on along at one place, where a crate stands across it: on his way round to one who sits he is refused there. When he has got
    // nowhere for as long as he looks for one in vain, he has the weapon up again.
    [Fact]
    public void WhoIsRefusedOnTheWayRoundGivesItUp()
    {
        // As the car's own round, but that it goes in over the yard after the first leg, straight through the cargo N1.
        var corners = TheCar.Watch.Corners.ToArray();
        (corners[1], corners[2]) = (At(FromTheMiddle(1_300, 1_000)), At(FromTheMiddle(150, 1_000)));
        var watch = InAFight(Figures with { SuitTenths = 60_000 }, AtTheShoe, new(new WatchRound(TheCar.Watch.MiddleXCm, TheCar.Watch.MiddleZCm, corners), TheCar.Spots));
        while (watch.Said.All(s => s.Did != WatchDid.Stuck))
        {
            watch.Run(1);
            Assert.True(watch.Turn < Start + 1_000, $"{watch.Him.XCm - TheCar.Watch.MiddleXCm}, {ZOf(watch.Him)}: {string.Join("; ", watch.Log.Select(l => $"{l.Turn} {l.Said.Line()}"))}");
        }

        var (set, refused, stuck) = (Turn(WatchDid.ComesRound), Turn(WatchDid.Refused), watch.Turn);
        Assert.True(set < refused);
        Assert.InRange(stuck - refused, (uint)Figures.Opponent!.GivesUpTurns - 1, (uint)Figures.Opponent.GivesUpTurns + 2);
        Assert.Equal("gets nowhere, and gives it up", watch.Log[^1].Said.Line());
        Assert.Equal(Player, watch.Raised);

        uint Turn(WatchDid did) => watch.Said.First(s => s.Did == did).Turn;
    }

    // He in a fight with one who stands there and hits him once, by which it begins.
    private static Steered InAFight(FightFigures figures, State stands, WatchWorld? world = null) => InAFight(figures, _ => stands, world);

    private static Steered InAFight(FightFigures figures, Func<uint, State> window, WatchWorld? world = null)
    {
        var watch = new Steered(figures, world ?? World);
        watch.Joins(Player, window);
        FightsBack(watch, Player, Watch.Id, every: 1);
        while (watch.Said.All(s => s.Did != WatchDid.Fights))
        {
            watch.Run(1);
            if (watch.Events.Count > 0)
            {
                watch.Acts = null;
            }

            Assert.True(watch.Turn < Start + 100, "There is no fight.");
        }

        return watch;
    }

    // And he is so far north on his first leg, going north, when he is hurt: the turn is the one in which he begins to look at the spot.
    private static Steered RunsForE1(FightFigures figures, WatchWorld? world = null, int fromZCm = 700, int toZCm = 1_100, Func<uint, State>? window = null)
    {
        var watch = InAFight(figures, window ?? (_ => InTheYard), world);
        while (ZOf(watch.Him) < fromZCm)
        {
            watch.Run(1);
            Assert.True(watch.Turn < Start + 400, "He never goes.");
        }

        HurtsHim(watch, fromZCm);
        Assert.InRange(ZOf(watch.Him), fromZCm, toZCm);
        return watch;
    }

    // Fired at till he looks at the spot.
    private static void HurtsHim(Steered watch, int atLeastZCm)
    {
        watch.Acts = null;
        FightsBack(watch, Player, Watch.Id, every: 1);
        var before = watch.Said.Count;
        while (watch.Said.Skip(before).All(s => s.Did != WatchDid.TakesCover))
        {
            watch.Run(1);
            Assert.True(watch.Turn < Start + 1_000, $"He never looks: {watch.Him}.");
        }

        Assert.Equal("takes cover at E1", watch.Log[^1].Said.Line());
        Assert.True(ZOf(watch.Him) >= atLeastZCm);
        watch.Acts = null;
    }

    // He stands at E1, and has had time to see it. After a turn that is said the player goes round it, by the south, at a jog.
    private static Steered AtE1(FightFigures figures, Func<uint, uint>? goesRoundAfter = null)
    {
        var goes = uint.MaxValue;
        var watch = RunsForE1(figures, window: turn =>
        {
            (int X, int Z)[] way = [(-300, 100), (-300, -700), (800, -900), (1_900, -500), (2_600, 100)];
            var left = turn < goes ? 0 : (turn - goes) * 40.0;
            for (var i = 1; i < way.Length; i++)
            {
                var (dx, dz) = ((double)way[i].X - way[i - 1].X, (double)way[i].Z - way[i - 1].Z);
                var length = Math.Sqrt((dx * dx) + (dz * dz));
                if (left < length)
                {
                    return FromTheMiddle(way[i - 1].X + (int)(dx * left / length), way[i - 1].Z + (int)(dz * left / length));
                }

                left -= length;
            }

            return FromTheMiddle(way[^1].X, way[^1].Z);
        });
        while (At(watch.Him) != E1)
        {
            watch.Run(1);
            Assert.True(watch.Turn < Start + 1_000, "He never gets there.");
        }

        goes = goesRoundAfter?.Invoke(watch.Turn) ?? uint.MaxValue;
        return watch;
    }

    private static (int XCm, int ZCm) At(State at) => (at.XCm, at.ZCm);

    private static State HimOn(Cell cell) => cell.Members.SingleOrDefault(m => m.PlayerId == Watch.Id).State;

    private static int ZOf(State at) => at.ZCm - TheCar.Watch.MiddleZCm;

    private static double Away(State from, (int XCm, int ZCm) to) => Math.Sqrt(Math.Pow(from.XCm - to.XCm, 2) + Math.Pow(from.ZCm - to.ZCm, 2));

    private static int Turned(int centiDegrees) => Heading.Normalise(centiDegrees);

    private static Covered FromHim(Steered watch, State at) => CoverRule.Between(
        Ground.SmallWorld, watch.Him.XCm, watch.Him.ZCm, at.XCm, at.ZCm, [.. TheCar.Place.Things.Select(t => t.Solid)], Figures.Reach).By;
}
