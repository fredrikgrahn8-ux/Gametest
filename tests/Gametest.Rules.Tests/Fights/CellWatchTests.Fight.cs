using System.Reflection;
using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// He fights in a cell, by the keys that everybody has. The figures are those that the plan gives his mind, and else the tests' own; he and
// whoever he meets bear a good deal more where a test asks for a long fight.
public partial class CellWatchTests
{
    internal const byte Heavy = (byte)FightAbility.CoveringFire;

    private static FightFigures Sturdy => AsPlanned with { SuitTenths = 60_000 };

    // In the open in the east, inside what he keeps, some 18 m from the leg that he walks first.
    private static State InTheOpen => FromTheMiddle(3_200, 900);

    // The whole of a fight is what it would be if a person stood where he stands, had the same one marked and pressed the same keys in the same
    // turns: harm, heat, lock, pause and aim, of both. That person is in another world, and there nobody keeps watch.
    [Fact]
    public void HeFiresByTheSamePressAsAnybody()
    {
        const int Person = 10;
        var watch = new Steered(AsPlanned) { Strolls = true };
        var twin = new Steered(AsPlanned) { Strolls = true, IsHis = false };
        watch.Joins(1, _ => InTheOpen);
        twin.Joins(1, _ => InTheOpen);
        twin.Joins(Person, _ => watch.Him);
        for (var i = 0; i < 5; i++)
        {
            watch.Run(1);
            twin.Run(1);
        }

        FightsBack(watch, 1, Watch.Id, every: 25);
        FightsBack(twin, 1, Person, every: 25);
        twin.Acts += () =>
        {
            if (HimIn(watch.Cell).Marked is { } marked)
            {
                twin.Cell.Mark(Person, twin.Turn, marked);
            }
            else
            {
                twin.Cell.ClearMark(Person);
            }

            foreach (var (_, ability, number) in watch.Presses.Where(p => p.Turn == twin.Turn))
            {
                twin.Cell.Press(Person, (byte)ability, number, twin.Turn);
            }
        };

        while (!watch.Events.Exists(e => e.Kind == FightEventKind.Fell))
        {
            watch.Run(1);
            twin.Run(1);
            Assert.Equal((watch.Turn, Of(HimIn(watch.Cell))), (twin.Turn, Of(twin.Cell.FighterOf(Person)!)));
            Assert.Equal((watch.Turn, Of(watch.Cell.FighterOf(1)!)), (twin.Turn, Of(twin.Cell.FighterOf(1)!)));
            Assert.True(watch.Turn < Start + 900, "Nobody falls.");
        }

        var his = watch.Events.Where(e => e.Who == Watch.Id).ToList();
        Assert.Equal(his, twin.Events.Where(e => e.Who == Person).Select(e => e with { Who = Watch.Id }));
        Assert.Contains(his, e => e is { Kind: FightEventKind.Went, Ability: FightAbility.ControlledBurst, At: 1, HarmTenths: > 0 });
        Assert.Contains(his, e => e is { Kind: FightEventKind.Went, Ability: FightAbility.CoveringFire, At: 1, HarmTenths: > 0 });

        static object Of(Fighter he) => (
            (he.SuitTenths, he.BodyTenths, he.Heat, he.Lock, he.Marked is null, he.ActsFrom),
            (he.ShowsUntil, he.OnlyWalksUntil, he.Aims, he.AimsFrom, he.GoesAt, he.ReadyFrom(FightAbility.CoveringFire)));
    }

    // Whoever is marked is told by the message that everybody gets: when the shot goes, and that it is at them. He has gone until he stops, and
    // stands from then until it has gone.
    [Fact]
    public void HisHeavyIsSeenBeforeItComes()
    {
        var watch = new Steered(WithHeavy(Sturdy, h => h with { AimTurns = 12 }));
        watch.Joins(1, _ => InTheOpen);
        var (places, told) = (new Dictionary<uint, State>(), new Dictionary<uint, Other>());
        while (watch.Presses.Count(p => p.Ability == FightAbility.CoveringFire) < 3 || watch.Turn < watch.Presses[^1].Turn + 14)
        {
            watch.Run(1);
            places[watch.Turn] = watch.Him;
            told[watch.Turn] = OthersOf(watch.States, 1).Single(o => o.PlayerId == Watch.Id);
            Assert.True(watch.Turn < Start + 1_500);
        }

        Assert.DoesNotContain(watch.Events, e => e.Kind is FightEventKind.Broke or FightEventKind.Stopped);
        foreach (var (turn, _, _) in watch.Presses.Where(p => p.Ability == FightAbility.CoveringFire))
        {
            var goes = turn + 12;
            Assert.Single(watch.Events, e => e.Turn == goes && e is { Who: Watch.Id, Kind: FightEventKind.Went, Ability: FightAbility.CoveringFire });
            for (var i = turn; i < goes; i++)
            {
                Assert.Equal((i, goes, true), (i, told[i].AimGoesAt, told[i].AimsAtYou));
            }

            Assert.Equal((0u, false), (told[goes].AimGoesAt, told[goes].AimsAtYou));
            Assert.Single(Places(goes - 20, goes));
            Assert.InRange(Places(goes - 31, goes - 21).Count, 9, 11);
            Assert.NotEqual(places[goes], places[goes + 1]);
        }

        HashSet<(int, int)> Places(uint from, uint to) => [.. places.Where(p => p.Key >= from && p.Key <= to).Select(p => (p.Value.XCm, p.Value.ZCm))];
    }

    // Ten who go round at each their own pace and distance, and press as each thinks fit: in and out of what hides them.
    [Theory]
    [InlineData(0, 10, Burst)]
    [InlineData(5, 13, Burst)]
    [InlineData(15, 16, Burst)]
    [InlineData(17, 60, Burst)]
    [InlineData(30, 10, Burst)]
    [InlineData(50, 25, Burst)]
    [InlineData(-15, 40, Burst)]
    [InlineData(-50, 10, Burst)]
    [InlineData(0, 70, Heavy)]
    [InlineData(-30, 1_000, Burst)]
    public void HisPressesAreHardlyEverRefused(int cmATurn, int every, byte ability)
    {
        var watch = new Steered(Sturdy);
        var (outCm, wayCm) = (2_600 + (Math.Abs(cmATurn) * 10), 0);
        watch.Joins(1, turn =>
        {
            // One who is slowed goes at a walk.
            wayCm += watch.Cell.FighterOf(1)?.OnlyWalks(turn) == true ? Math.Clamp(cmATurn, -11, 11) : cmATurn;
            var angle = (double)wayCm / outCm;
            return FromTheMiddle((int)Math.Round(Math.Cos(angle) * outCm), (int)Math.Round(Math.Sin(angle) * outCm));
        });
        FightsBack(watch, 1, Watch.Id, every, ability);
        watch.Run(600);

        Assert.InRange(watch.Presses.Count, 2, 20);
        Assert.All(watch.Answers, a => Assert.True((FightRefusal)a.Answer.Why is FightRefusal.None or FightRefusal.Stopped or FightRefusal.Broke or FightRefusal.NobodyMarked, $"{a}"));
        Assert.InRange(watch.Answers.Count(a => a.Answer.Why != 0), 0, 2);
        Assert.DoesNotContain(watch.Said, s => s.Did == WatchDid.Refused);

        // He numbers them from 1, and each is answered.
        Assert.Equal(Enumerable.Range(1, watch.Presses.Count), watch.Presses.Select(p => (int)p.Number));
        Assert.Equal(Enumerable.Range(1, watch.Presses.Count), watch.Answers.Where(a => a.Answer.Number != 0).Select(a => (int)a.Answer.Number));
    }

    // Three of a player's to one of his: he waits his own time after the pause that all have. Before the long one he stands besides, and
    // after it he waits from when it has gone.
    [Fact]
    public void HeWaitsLongerThanTheRulesAsk()
    {
        var watch = new Steered(Sturdy);
        watch.Joins(1, _ => InTheOpen);
        watch.Run(900);

        var waits = watch.Presses.Zip(watch.Presses.Skip(1)).Select(p => (From: p.First.Ability, To: p.Second.Ability, Turns: (int)(p.Second.Turn - p.First.Turn))).ToList();
        var aim = Sturdy.Of(FightAbility.CoveringFire)!.AimTurns;
        var (pause, own, stands) = (Sturdy.PauseTurns, Sturdy.Opponent!.WaitsTurns, Sturdy.Opponent.StandsBeforeAimTurns);
        Assert.Equal((10, 24, 8, 6), (pause, own, stands, aim));
        Assert.Equal([pause + own], Between(FightAbility.ControlledBurst, FightAbility.ControlledBurst));
        Assert.Equal([pause + own + stands], Between(FightAbility.ControlledBurst, FightAbility.CoveringFire));
        Assert.Equal([aim + pause + own], Between(FightAbility.CoveringFire, FightAbility.ControlledBurst));
        Assert.All(watch.Answers, a => Assert.Equal(0, a.Answer.Why));

        IEnumerable<int> Between(FightAbility from, FightAbility to) => waits.Where(w => (w.From, w.To) == (from, to)).Select(w => w.Turns).Distinct();
    }

    // By figures where his own wait for the next long one is over before the rules have it ready.
    [Fact]
    public void HeWaitsForTheHeavyToBeReady()
    {
        var watch = new Steered(WithHeavy(Sturdy, h => h with { RecoveryTurns = 230 }));
        watch.Joins(1, _ => InTheOpen);
        watch.Run(800);

        Assert.True(Sturdy.Opponent!.HeavyEveryTurns < 200);
        var heavies = watch.Presses.Where(p => p.Ability == FightAbility.CoveringFire).Select(p => p.Turn).ToList();
        Assert.True(heavies.Count >= 3, $"{heavies.Count}");
        Assert.All(heavies.Zip(heavies.Skip(1)), h => Assert.InRange(h.Second - h.First, 230u, 280u));
        Assert.All(watch.Answers, a => Assert.Equal(0, a.Answer.Why));
    }

    // While he warns one, another hits him and is gone before he has seen it. He fights that one, whom he can not mark, and no longer means the first:
    // he lowers the weapon in the turn that he turns to the other, and fires at nobody.
    [Fact]
    public void WhoIsWarnedIsNotShotAtForAnother()
    {
        var watch = new Steered(Sturdy);
        watch.Joins(2, _ => InTheOpen);
        while (watch.Raised != 2)
        {
            watch.Run(1);
            Assert.True(watch.Turn < Start + 100);
        }

        watch.Run(8);
        watch.Joins(1, _ => InTheOpen with { ZCm = InTheOpen.ZCm + 400 });
        FightsBack(watch, 1, Watch.Id, every: 1);
        while (!watch.Events.Exists(e => e is { Who: 1, Kind: FightEventKind.Went, HarmTenths: > 0 }))
        {
            watch.Run(1);
            Assert.DoesNotContain(watch.Said, s => s.Did == WatchDid.Fights);
        }

        watch.Run(6);
        watch.Acts = null;
        watch.Leaves(1);
        watch.Run(50);
        Assert.Equal([1], watch.Said.Where(s => s.Did == WatchDid.Fights).Select(s => s.Whom));
        var fights = watch.Said.Single(s => s.Did == WatchDid.Fights).Turn;
        Assert.Equal([(WatchDid.Raises, 2), (WatchDid.Lowers, 2)], RaisesAndLowers(watch).Select(s => (s.Did, s.Whom)));
        Assert.Equal(fights, RaisesAndLowers(watch)[1].Turn);
        Assert.Equal((null, 0), (HimIn(watch.Cell).Marked, HimIn(watch.Cell).Lock));
        Assert.Empty(watch.Presses);

        // When he has looked for the one who left and given up, and has the first before him again, that one is marked and warned as at first.
        while (watch.Raised != 2)
        {
            watch.Run(1);
            Assert.True(watch.Turn < fights + 1_300);
        }

        Assert.True(watch.Turn > watch.Said.Single(s => s.Did == WatchDid.GivesUp).Turn);
        Assert.Equal(3, RaisesAndLowers(watch).Count);
        Assert.Empty(watch.Presses);
    }

    // The same when the other is in his sight and just out of reach of a mark. In reach again, that one is marked, with a lock from nothing.
    [Fact]
    public void WhoCanNotBeMarkedLeavesNobodyMarked()
    {
        var watch = new Steered(Sturdy);
        var awayCm = 7_500;
        watch.Joins(1, _ => Post with { XCm = Post.XCm + awayCm });
        watch.Joins(2, _ => InTheOpen);
        watch.Acts = () => watch.Cell.Mark(1, watch.Turn, Watch.Id);
        while (awayCm < SensorLock.MarkRangeCm - 20)
        {
            watch.Run(1);
            awayCm += 48;
        }

        FightsBack(watch, 1, Watch.Id, every: 1);
        while (!watch.Events.Exists(e => e is { Who: 1, Kind: FightEventKind.Went, HarmTenths: > 0 }))
        {
            watch.Run(1);
            Assert.True(watch.Turn < Start + 100);
        }

        Assert.Equal((2, 2), (watch.Raised, HimIn(watch.Cell).Marked));

        (watch.Acts, awayCm) = (null, SensorLock.MarkRangeCm + 30);
        watch.Run(Sturdy.Opponent!.SeesLateTurns);
        Assert.Equal((WatchDid.Fights, 1), watch.Said.Where(s => s.Did == WatchDid.Fights).Select(s => (s.Did, s.Whom)).Single());
        Assert.Contains(watch.Cell.WatchSees!.Others, o => o.PlayerId == 1);
        Assert.Equal((watch.Turn, WatchDid.Lowers, 2), RaisesAndLowers(watch)[^1]);
        Assert.Null(HimIn(watch.Cell).Marked);

        awayCm = SensorLock.MarkRangeCm - 30;
        watch.Run(1);
        Assert.Equal((watch.Turn, WatchDid.Raises, 1), RaisesAndLowers(watch)[^1]);
        Assert.Equal(0, HimIn(watch.Cell).Lock);
        Assert.Empty(watch.Presses);
    }

    private static List<(uint Turn, WatchDid Did, int Whom)> RaisesAndLowers(Steered watch) => [.. watch.Said.Where(s => s.Did is WatchDid.Raises or WatchDid.Lowers)];

    // One he fights goes outside and is let go of, now and then in the middle of an aim, and another stands inside. That one is not shot at with the aim
    // that was for the first: the shot comes to nothing, and the other is marked then, and warned as any.
    [Fact]
    public void AnAimForOneIsNotForTheNext()
    {
        var held = 0;
        for (var before = 160; before < 210; before += 2)
        {
            var watch = new Steered(WithHeavy(Sturdy, h => h with { AimTurns = 12 }));
            var goes = uint.MaxValue;
            watch.Joins(1, turn => FromTheMiddle(3_480 + (turn < goes ? 0 : 10 * (int)Math.Min(turn - goes, 3)), 900));
            Until(WatchDid.Fights, 1, 200);
            watch.Joins(2, _ => InTheOpen);
            watch.Run(before);
            goes = watch.Turn;
            var letsGo = Until(WatchDid.GivesUp, 1, 100);
            var isHeld = HimIn(watch.Cell).GoesAt != 0;
            held += isHeld ? 1 : 0;

            var raises = Until(WatchDid.Raises, 2, 100);
            Assert.InRange(raises - letsGo, isHeld ? 2u : 1u, 12u);
            var fights = Until(WatchDid.Fights, 2, 100);
            Assert.True(fights >= raises + 50, $"{before}: {raises}, {fights}");
            Assert.DoesNotContain(watch.Events, e => e.Who == Watch.Id && (e.Kind == FightEventKind.BeganOver || (e.At == 2 && e.Turn < fights)));
            Assert.Equal(isHeld ? 1 : 0, watch.Events.Count(e => e is { Who: Watch.Id, Kind: FightEventKind.Stopped } && e.Turn >= letsGo));

            uint Until(WatchDid did, int whom, int turns)
            {
                for (var i = 0; i < turns && !watch.Said.Exists(s => (s.Did, s.Whom) == (did, whom)); i++)
                {
                    watch.Run(1);
                }

                return watch.Said.First(s => (s.Did, s.Whom) == (did, whom)).Turn;
            }
        }

        Assert.InRange(held, 3, 9);
    }

    // Five seconds without a turn, now and then in a fight.
    [Fact]
    public void AStallGivesHimNoExtraPress()
    {
        var (went, late) = (0, 0);
        for (var before = 60; before < 200; before += 3)
        {
            var watch = new Steered(Sturdy);
            watch.Joins(1, _ => InTheOpen);
            FightsBack(watch, 1, Watch.Id, every: 20);
            watch.Run(before);
            watch.Turn += 50;
            var stall = watch.Turn;
            watch.Run(10);

            // Nor when the long one that he took aim for before it goes after it.
            var pressed = watch.Presses.Count(p => p.Turn > stall);
            var isLate = watch.Events.Exists(e => e.Turn == stall + 1 && e is { Who: Watch.Id, Kind: FightEventKind.Went, Ability: FightAbility.CoveringFire });
            Assert.InRange(pressed, 0, isLate ? 0 : 1);
            late += isLate ? 1 : 0;
            Assert.DoesNotContain(watch.Said, s => s.Did == WatchDid.Refused);
            went += pressed;
        }

        Assert.InRange(went, 20, 47);
        Assert.InRange(late, 1, 5);
    }

    [Fact]
    public void HeMovesInAFight()
    {
        var watch = new Steered(Sturdy);
        watch.Joins(1, _ => InTheOpen);
        FightsBack(watch, 1, Watch.Id, every: 12);
        while (watch.Said.All(s => s.Did != WatchDid.Fights))
        {
            watch.Run(1);
            Assert.True(watch.Turn < Start + 100);
        }

        var (was, moves, facesAway) = (watch.Him, 0, 0);
        watch.Run(600, () =>
        {
            var him = watch.Him;
            var way = Cell.DistanceCm(was, him);
            Assert.InRange(way, 0, 24);
            moves += way > 0 ? 1 : 0;

            // He goes along the leg, to and fro, and faces the other all the while.
            var towards = Math.Atan2(InTheOpen.XCm - was.XCm, was.ZCm - InTheOpen.ZCm) * 18_000 / Math.PI;
            facesAway += Math.Abs(Between((int)towards, him.HeadingCentiDegrees)) > 1_500 ? 1 : 0;
            Assert.InRange(him.XCm - TheCar.Watch.MiddleXCm, 1_270, 1_460);
            Assert.InRange(him.ZCm - TheCar.Watch.MiddleZCm, 90, 1_810);
            was = him;
        });

        Assert.InRange(moves, 300, 600);
        Assert.InRange(facesAway, 0, 10);
        Assert.DoesNotContain(watch.Said, s => s.Did is WatchDid.Refused or WatchDid.GivesUp);
        Assert.True(watch.Said.Count(s => s.Did == WatchDid.AtPost) >= 2);
    }

    // From where nobody is warned, 60 m from the middle.
    [Fact]
    public void HeAnswersOneWhoFiresFromOutside()
    {
        var watch = new Steered(Sturdy);
        watch.Joins(1, _ => FromTheMiddle(6_000, 100));
        watch.Run(20);
        FightsBack(watch, 1, Watch.Id, every: 12);
        watch.Run(300);

        var hit = watch.Events.First(e => e is { Kind: FightEventKind.Went, At: Watch.Id }).Turn;
        var late = (uint)Sturdy.Opponent!.SeesLateTurns;
        Assert.Equal((hit + late, 1), Turn(WatchDid.Fights));
        Assert.Equal((hit + late, 1), Turn(WatchDid.Raises));
        Assert.True(watch.Presses.Count >= 4);
        Assert.Contains(watch.Events, e => e is { Who: Watch.Id, At: 1, HarmTenths: > 0 });
        Assert.DoesNotContain(watch.Said, s => s.Did == WatchDid.GivesUp);

        (uint, int) Turn(WatchDid did) => watch.Said.Where(s => s.Did == did).Select(s => (s.Turn, s.Whom)).First();
    }

    // Whoever he has locked goes in behind a half of the car and stays there. The lock stands for as long as the file says and is then gone, and from when he
    // can know that nobody is to be seen he presses nothing. The mark he keeps.
    [Fact]
    public void WhoStaysBehindTheCarIsLockedNoLongerAndNotFiredAt()
    {
        var (watch, goes) = (new Steered(Sturdy), uint.MaxValue);
        watch.Joins(1, turn => FromTheMiddle(1_100 - (turn < goes ? 0 : (int)Math.Min(turn - goes, 16) * 45), -1_900));
        while (watch.Presses.Count < 2 || HimIn(watch.Cell).Lock < FightLock.Full)
        {
            watch.Run(1);
            Assert.True(watch.Turn < Start + 300, "He never fires.");
        }

        goes = watch.Turn + 1;
        while (HimIn(watch.Cell).HiddenSince == 0)
        {
            watch.Run(1);
            Assert.True(watch.Turn < goes + 20, "The other is never hidden.");
        }

        var (since, had) = (HimIn(watch.Cell).HiddenSince, HimIn(watch.Cell).Lock);
        var (kept, late) = ((uint)Sturdy.LockKeptTurns, (uint)Sturdy.Opponent!.SeesLateTurns);
        Assert.True(had > 0 && kept > late);
        watch.Run((int)kept + 20, () => Assert.Equal(
            (watch.Turn, since, watch.Turn < since + kept ? had : 0, 1),
            (watch.Turn, HimIn(watch.Cell).HiddenSince, HimIn(watch.Cell).Lock, HimIn(watch.Cell).Marked)));
        Assert.DoesNotContain(watch.Presses, p => p.Turn > since + late);
        Assert.DoesNotContain(watch.Events, e => e.Turn >= since && e is { Who: Watch.Id, HarmTenths: > 0 });
    }

    // The long burst slows him as anybody. The other has gone when it has hit, and he goes to look: at the calm walk for as long as he can only
    // walk, and then at a jog.
    [Fact]
    public void HitByALongBurstHeOnlyWalks()
    {
        var watch = new Steered(WithHeavy(Sturdy, h => h with { OnlyWalksTurns = 100 }));
        watch.Joins(1, _ => InTheOpen);
        FightsBack(watch, 1, Watch.Id, every: 60, Heavy);
        while (!watch.Events.Exists(e => e is { Who: 1, Kind: FightEventKind.Went, HarmTenths: > 0 }))
        {
            watch.Run(1);
            Assert.True(watch.Turn < Start + 400);
        }

        var hit = watch.Turn;
        watch.Acts = null;
        watch.Leaves(1);
        var (was, slow, fast) = (watch.Him, new List<int>(), new List<int>());
        var saysThatHeStrolls = new List<bool>();
        watch.Run(150, () =>
        {
            saysThatHeStrolls.Add(watch.Cell.Copies.Single(c => c.PlayerId == Watch.Id).Strolls);
            (HimIn(watch.Cell).OnlyWalks(watch.Turn) ? slow : fast).Add(Cell.DistanceCm(was, watch.Him));
            was = watch.Him;
        });

        Assert.Equal(99, slow.Count);
        Assert.All(slow, way => Assert.InRange(way, 0, 24));
        Assert.True(slow.Skip(50).Count(way => way > 0) > 45);
        Assert.InRange(fast.Skip(2).Average(), 44, 52);
        Assert.All(saysThatHeStrolls[..99], says => Assert.True(says));
        Assert.All(saysThatHeStrolls[101..], says => Assert.False(says));
        Assert.Equal(hit + 100, HimIn(watch.Cell).OnlyWalksUntil);
        Assert.DoesNotContain(watch.Said, s => s.Did == WatchDid.Refused);
    }

    // Whoever he fights goes away, and he goes all the way round to find them, either way, also when turns are left out: the step after those is the
    // longest that he takes, and goes past a corner.
    [Theory]
    [InlineData(2_900, 1_700, 0)]
    [InlineData(2_900, 1_700, 5)]
    [InlineData(2_900, 1_700, 40)]
    [InlineData(2_600, -1_400, 0)]
    [InlineData(2_600, -1_400, 5)]
    [InlineData(2_600, -1_400, 40)]
    public void NoStepOfASearchIsRefused(int xCm, int zCm, int leftOut)
    {
        var watch = new Steered(Sturdy with { Opponent = Sturdy.Opponent! with { GivesUpTurns = 20_000 } });
        watch.Joins(1, _ => FromTheMiddle(xCm, zCm));
        FightsBack(watch, 1, Watch.Id, every: 12);
        watch.Run(110);
        Assert.Contains(watch.Said, s => s.Did == WatchDid.Fights);
        watch.Acts = null;
        watch.Leaves(1);
        watch.Run(50);

        var (was, legs, longest) = (watch.Him, new HashSet<int>(), 0);
        for (var i = 0; i < 500; i++)
        {
            watch.Turn += i % 7 == 0 ? (uint)leftOut : 0;
            watch.Run(1);
            longest = Math.Max(longest, Cell.DistanceCm(was, watch.Him));
            was = watch.Him;
            legs.Add(RoundWalk.Nearest(TheCar.Watch, was.XCm, was.ZCm).Leg);
        }

        Assert.Equal(8, legs.Count);
        Assert.InRange(longest, 48, leftOut == 0 ? 68 : leftOut == 5 ? 305 : 505);
        Assert.DoesNotContain(watch.Said, s => s.Did is WatchDid.Refused or WatchDid.GivesUp);
        Assert.Contains(watch.Said, s => s.Did == WatchDid.AtPost);
    }

    // One he has felled stands up at the start and waits there, outside, for as long as it likes. He raises the weapon when it comes in again.
    [Fact]
    public void AfterAFallItIsQuiet()
    {
        var watch = new Steered(AsPlanned);
        var (hasFallen, comesIn) = (false, uint.MaxValue);
        watch.Joins(1, turn =>
        {
            hasFallen |= watch.Cell.FighterOf(1)?.IsDown == true;
            return !hasFallen ? FromTheMiddle(2_250, 100)
                : turn < comesIn ? AtTheStart
                : AtTheStart with { XCm = AtTheStart.XCm + (50 * (int)Math.Min(turn - comesIn, 40)) };
        });
        while (!hasFallen)
        {
            watch.Run(1);
            Assert.True(watch.Turn < Start + 900, "Nobody falls.");
        }

        var fell = watch.Turn;
        watch.Run(1_300);
        Assert.Contains(watch.Said, s => s is { Did: WatchDid.Quiet, Whom: 1 } && s.Turn >= fell);
        Assert.All(watch.Said.Where(s => s.Turn > fell), s => Assert.True(s.Did is not (WatchDid.Raises or WatchDid.Fights or WatchDid.Presses), $"{s}"));

        // He has gone past there and seen them, so that they are somebody who comes in as at first.
        comesIn = watch.Turn + 1;
        while (watch.Raised != 1)
        {
            watch.Run(1);
            Assert.True(watch.Turn < comesIn + 1_300, "He lets them be for good.");
        }
    }

    // One he has felled in the south runs straight back in from the west, behind him, and stands five metres from him. He has not seen it outside, and it
    // does nothing: when the quiet is over he warns it as at first. The quiet is as long here as it takes to run all the way to him, and some seconds more.
    [Fact]
    public void WhoComesBackUnseenIsWarnedWhenTheQuietIsOver()
    {
        const int Quiet = 240;
        var watch = new Steered(AsPlanned with { Opponent = AsPlanned.Opponent! with { QuietTurns = Quiet } });
        var (fell, at) = (0u, FromTheMiddle(-200, -4_200));
        watch.Joins(1, turn =>
        {
            // It goes in when he comes by, and stays till it falls.
            at = fell == 0 ? RoundWalk.Nearest(TheCar.Watch, watch.Him.XCm, watch.Him.ZCm).Leg == 5 ? Towards(at, FromTheMiddle(-200, -2_700), keepsCm: 0) : at
                : turn <= fell + UpAfter ? AtTheStart
                : Towards(at, watch.Him, keepsCm: 500);
            return at;
        });
        while (fell == 0)
        {
            watch.Run(1);
            fell = watch.Cell.FighterOf(1)?.IsDown == true ? watch.Turn : 0;
            Assert.True(watch.Turn < Start + 2_000, "Nobody falls.");
        }

        var said = watch.Said.Count;
        watch.Run(Quiet - 1, () => Assert.Null(HimIn(watch.Cell).Marked));
        Assert.Contains(watch.Said[said..], s => s is { Did: WatchDid.Quiet, Whom: 1 });
        Assert.InRange(Cell.DistanceCm(watch.Him, at), 450, 550);
        WarnsAsAtFirst(watch);

        static State Towards(State stood, State to, int keepsCm)
        {
            var (dx, dz) = ((double)to.XCm - stood.XCm, (double)to.ZCm - stood.ZCm);
            var away = Math.Sqrt((dx * dx) + (dz * dz));
            var cm = Math.Clamp(away - keepsCm, 0, 50);
            return away == 0 ? stood : stood with { XCm = stood.XCm + (int)(dx * cm / away), ZCm = stood.ZCm + (int)(dz * cm / away) };
        }
    }

    // One who has felled him goes on standing where it is, inside.
    [Fact]
    public void AfterHisOwnFallItIsQuietForAWhileAndThenHeWarns()
    {
        var watch = new Steered(AsPlanned);
        watch.Joins(1, _ => FromTheMiddle(2_250, 100));
        var said = FellsHim(watch);
        var fell = watch.Turn;
        watch.Run(AsPlanned.Opponent!.QuietTurns, () => Assert.Null(HimIn(watch.Cell).Marked));
        Assert.Equal([(fell + 1, WatchDid.Lowers, 1), (fell + 1, WatchDid.Quiet, 1)], watch.Said[said..].Take(2));
        Assert.Contains(watch.Said[said..], s => s is { Did: WatchDid.Looks, Whom: 1 });
        WarnsAsAtFirst(watch);
    }

    // Out to some 38 m from the middle, in the east where he sees it, and in again: then he does not wait for the rest of the quiet.
    [Fact]
    public void AfterHisOwnFallHeWarnsSoonerWhoHasBeenOutside()
    {
        var watch = new Steered(AsPlanned);
        var place = FromTheMiddle(2_250, 100);
        watch.Joins(1, _ => place);
        FellsHim(watch);
        var fell = watch.Turn;
        watch.Run((int)UpAfter + 1);
        for (var i = 0; i < 56; i++)
        {
            place = place with { XCm = place.XCm + (i < 31 ? 50 : i < 46 ? 0 : -50) };
            watch.Run(1);
        }

        watch.Run(13);
        Assert.Equal(1, watch.Raised);
        Assert.True(watch.Turn < fell + AsPlanned.Opponent!.QuietTurns);
    }

    // Player 1 marks him and fires till he falls. Gives how much had been said by then.
    private static int FellsHim(Steered watch)
    {
        watch.Acts = () =>
        {
            watch.Cell.Mark(1, watch.Turn, Watch.Id);
            watch.Cell.Press(1, Burst, 1, watch.Turn);
        };
        do
        {
            watch.Run(1);
            Assert.True(watch.Turn < Start + 400);
        }
        while (!HimIn(watch.Cell).IsDown);

        watch.Acts = null;
        return watch.Said.Count;
    }

    // In the next turn he raises the weapon, and he fires nothing before the shortest warning is over.
    private static void WarnsAsAtFirst(Steered watch)
    {
        var shots = watch.Presses.Count;
        watch.Run(1);
        Assert.Equal((watch.Turn, WatchDid.Raises, 1), watch.Said.Last());
        watch.Run(AsPlanned.Opponent!.WarnsAtLeastTurns, () => Assert.Equal(shots, watch.Presses.Count));
        watch.Run(AsPlanned.Opponent.WarnsTurns);
        Assert.Contains(watch.Said, s => s.Did == WatchDid.Fights && s.Turn > watch.Turn - AsPlanned.Opponent.WarnsTurns);
        Assert.True(watch.Presses.Count > shots);
    }

    // A fight of a minute and a half in a cell, and what was told him in each turn is written down. New eyes and a new mind, with no cell at all, are
    // told the same: they want what he has done, turn by turn. So it is too where he knows of spots, and goes straight to a place and not along his round.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheSameMessagesGiveTheSameDeeds(bool hasSpots)
    {
        var fights = AsPlanned with { SuitTenths = 20_000 };
        OpponentCoverFigures often = new()
        {
            HurtPercent = 1,
            HurtOverTurns = 30,
            BeyondCm = 500,
            WithinCm = 2_500,
            LooksBeforeTurns = 3,
            StaysTurns = 50,
            DrivenOutTurns = 20,
            RestsTurns = 40,
            SitsTurns = 600,
        };
        fights = hasSpots ? fights with { Opponent = fights.Opponent! with { Cover = often } } : fights;
        var place = hasSpots ? new WatchCover(TheCar.Spots, [.. TheCar.Place.Things.Select(t => t.Solid)], Ground.SmallWorld, fights.Reach) : null;
        var (straight, watch) = (0, new Steered(fights, hasSpots ? new(TheCar.Watch, TheCar.Spots) : null));
        watch.Joins(1, turn => FromTheMiddle(2_600 + Math.Abs(((int)(turn - Start) * 4 % 2_400) - 1_200), 700));
        FightsBack(watch, 1, Watch.Id, every: 30);
        List<(uint Turn, WorldState? Told, ShotsTold? Shots, OpponentSelf Self)> told = [];
        List<(State Him, int? Marked)> done = [];
        watch.Acts += () => told.Add((watch.Turn, watch.Cell.WatchSees, watch.Cell.WatchIsTold, HimselfIn(watch.Cell)));
        watch.Run(900, () => done.Add((watch.Him, HimIn(watch.Cell).Marked)));

        var figures = fights.Opponent!;
        var (eyes, memory, clientTurn, refused) = (new WatchEyes(figures.SeesLateTurns), OpponentMemory.Begins(told[0].Turn), 1L, 0);
        for (var i = 0; i < told.Count; i++)
        {
            var (turn, state, shots, self) = told[i];
            if (self.IsDown)
            {
                eyes = new(figures.SeesLateTurns);
            }
            else if (state is not null)
            {
                eyes.Take(state, shots);
            }

            (var does, memory) = OpponentMind.Next(eyes.Now(turn, self), memory, TheCar.Watch, figures, place);
            var (him, marked) = done[i];
            var before = clientTurn;
            clientTurn = 1 + (3L * i / 2);
            var pressed = watch.Presses.Where(p => p.Turn == turn).Select(p => (FightAbility?)p.Ability).SingleOrDefault();
            Assert.Equal((turn, does.Presses), (turn, pressed));
            refused += marked == (does.Marks == 0 ? null : does.Marks) ? 0 : 1;
            if (self.IsDown)
            {
                continue;
            }

            var turned = Between(self.HeadingCentiDegrees, does.HeadingCentiDegrees);
            Assert.Equal((turn, Heading.Normalise(self.HeadingCentiDegrees + Math.Clamp(turned, -3_000, 3_000))), (turn, him.HeadingCentiDegrees));
            var goes = does.Goes != OpponentGoes.Stands && (memory.Fight is not null || turned == 0);
            var speed = does.Goes == OpponentGoes.Jogs ? FootSpeeds.WalkCmPerSecond : FootSpeeds.StrollCmPerSecond;
            var way = (int)((clientTurn * speed / 15) - (before * speed / 15));
            if (does.To is { } to)
            {
                var (dx, dz) = ((double)to.XCm - self.XCm, (double)to.ZCm - self.ZCm);
                var part = Math.Min(1, way / Math.Sqrt((dx * dx) + (dz * dz)));
                Assert.Equal((turn, self.XCm + (int)Math.Round(dx * part), self.ZCm + (int)Math.Round(dz * part)), (turn, him.XCm, him.ZCm));
                straight++;
                continue;
            }

            Assert.Equal((turn, goes ? RoundWalk.At(TheCar.Watch, RoundWalk.Step(TheCar.Watch, memory.Spot, way, does.Back, stopsAtPosts: true)) : (self.XCm, self.ZCm)), (turn, (him.XCm, him.ZCm)));
        }

        Assert.True(hasSpots ? straight > 50 : straight == 0, $"{straight}");

        // Nobody falls, and so the rules let go of no mark that he wants.
        Assert.Equal(0, refused);
        Assert.True(watch.Presses.Count > 10);
        Assert.True(hasSpots || watch.Presses.Any(p => p.Ability == FightAbility.CoveringFire));

        static OpponentSelf HimselfIn(Cell cell) => cell.FighterOf(Watch.Id) is { } he
            ? new(
                StateOf(cell).XCm, StateOf(cell).ZCm, StateOf(cell).HeadingCentiDegrees, he.IsDown, he.OnlyWalks(cell.Turn), he.Lock / 100, he.Marked ?? 0,
                he.GoesAt, he.ActsFrom, he.ReadyFrom(FightAbility.CoveringFire))
            : new(Post.XCm, Post.ZCm, Post.HeadingCentiDegrees, IsDown: false, OnlyWalks: false, LockPercent: 0, Marked: 0);
    }

    // What his eyes take and hold, and all that he is told of himself.
    [Fact]
    public void HeIsHandedNothingElse()
    {
        const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        Assert.Equal([typeof(int)], Assert.Single(typeof(WatchEyes).GetConstructors(All)).GetParameters().Select(p => p.ParameterType));
        var taken = typeof(WatchEyes).GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .SelectMany(m => m.GetParameters()).Select(p => p.ParameterType).Distinct().OrderBy(t => t.Name);
        Assert.Equal([typeof(OpponentSelf), typeof(ShotsTold), typeof(uint), typeof(WorldState)], taken);
        Assert.Empty(typeof(WatchEyes).GetProperties(All));

        // Also in the small classes of its own that it keeps what it reads in.
        var held = Held(typeof(WatchEyes), []);
        Assert.Contains(typeof(ToldShot[]), held);
        Assert.All(held, t => Assert.False(t == typeof(Cell) || t.DeclaringType == typeof(Cell) || t == typeof(Fighter) || typeof(Delegate).IsAssignableFrom(t), $"{t}"));

        Assert.Equal(
            [
                (nameof(OpponentSelf.ActsFrom), typeof(uint)), (nameof(OpponentSelf.AimsUntil), typeof(uint)), (nameof(OpponentSelf.HeadingCentiDegrees), typeof(int)),
                (nameof(OpponentSelf.HeavyFrom), typeof(uint)), (nameof(OpponentSelf.IsDown), typeof(bool)), (nameof(OpponentSelf.LockPercent), typeof(int)),
                (nameof(OpponentSelf.Marked), typeof(int)), (nameof(OpponentSelf.OnlyWalks), typeof(bool)), (nameof(OpponentSelf.XCm), typeof(int)),
                (nameof(OpponentSelf.ZCm), typeof(int)),
            ],
            typeof(OpponentSelf).GetProperties(All).Select(p => (p.Name, p.PropertyType)).OrderBy(p => p.Name, StringComparer.Ordinal));

        // His mind is handed that, what hurt him and who did it, and whom he is told of; and of his place where he can get behind something, what stands
        // there, the ground and the rule's reach, and nobody.
        Assert.Equal(
            [
                (nameof(OpponentSees.HitBy), typeof(int)), (nameof(OpponentSees.HitPercent), typeof(int)), (nameof(OpponentSees.IsHit), typeof(bool)),
                (nameof(OpponentSees.Others), typeof(IReadOnlyList<OpponentOther>)), (nameof(OpponentSees.Self), typeof(OpponentSelf)), (nameof(OpponentSees.Turn), typeof(uint)),
            ],
            Shown(typeof(OpponentSees)));
        Assert.Equal(
            [
                (nameof(WatchCover.Ground), typeof(Ground)), (nameof(WatchCover.Reach), typeof(CoverReach)),
                (nameof(WatchCover.Spots), typeof(IReadOnlyList<CoverSpot>)), (nameof(WatchCover.Things), typeof(IReadOnlyList<Solid>)),
            ],
            Shown(typeof(WatchCover)));
        Assert.Equal([typeof(IReadOnlyList<int>), typeof(int), typeof(int), typeof(string)], Shown(typeof(CoverSpot)).Select(p => p.Item2).OrderBy(t => t.Name, StringComparer.Ordinal));

        static IEnumerable<(string, Type)> Shown(Type type) =>
            type.GetProperties(BindingFlags.Instance | BindingFlags.Public).Select(p => (p.Name, p.PropertyType)).OrderBy(p => p.Name, StringComparer.Ordinal);

        static IEnumerable<Type> Within(Type type) => type.GetGenericArguments().SelectMany(Within).Prepend(type);

        static HashSet<Type> Held(Type type, HashSet<Type> held)
        {
            foreach (var one in type.GetFields(All | BindingFlags.Static).SelectMany(f => Within(f.FieldType)))
            {
                var inside = one.IsArray ? one.GetElementType()! : one;
                if (held.Add(one) && inside.DeclaringType == typeof(WatchEyes))
                {
                    Held(inside, held);
                }
            }

            return held;
        }
    }

    // What his presses are answered and what he is told of shots stays in the cell, and everybody else is told as before.
    [Fact]
    public void WhatHeIsAnsweredAndToldGoesToNobody()
    {
        var watch = new Steered(Sturdy);
        watch.Joins(1, _ => InTheOpen);
        FightsBack(watch, 1, Watch.Id, every: 20);
        var (toHim, toOther) = (new List<ToldShot>(), new List<ToldShot>());
        watch.Run(300, () =>
        {
            Assert.All(watch.Cell.AnswersToTell(), a => Assert.Equal(1, a.PlayerId));
            Assert.All(watch.Cell.ShotsToTell(), s => Assert.Equal(1, s.PlayerId));
            Assert.True(watch.Cell.WatchIsTold is null || watch.Cell.WatchIsTold.Turn == watch.Cell.WatchSees!.Turn);
            toHim.AddRange(watch.Cell.WatchIsTold?.Shots ?? []);
            toOther.AddRange(watch.Cell.ShotsToTell().SelectMany(s => s.Message.Shots));
        });

        Assert.Equal(toOther, toHim);
        Assert.Equal([1, Watch.Id], toHim.Select(s => s.Shooter).Distinct().Order());
        Assert.Equal(watch.Events.Count(e => e.Kind == FightEventKind.Went), toHim.Count);

        watch.IsHis = false;
        watch.Run(1);
        Assert.Null(watch.Cell.WatchIsTold);
        Assert.Empty(watch.Cell.WatchAnswers());
    }

    // Two fire at each other behind a half of the car, where he sees neither: he is told of no shot, as no player would be who stood there.
    [Fact]
    public void OfAShotThatHeDoesNotSeeHeIsToldNothing()
    {
        var watch = new Steered(Sturdy);
        watch.Joins(1, _ => Hidden);
        watch.Joins(2, _ => Hidden with { XCm = Hidden.XCm - 250 });
        FightsBack(watch, 1, 2, every: 10);
        FightsBack(watch, 2, 1, every: 10);
        watch.Run(50, () => Assert.Null(watch.Cell.WatchIsTold));
        Assert.Contains(watch.Events, e => e is { Who: 1, At: 2, HarmTenths: > 0 });
        Assert.Contains(watch.Events, e => e is { Who: 2, At: 1, HarmTenths: > 0 });
    }

    // The log tells a fight in the order it goes: one goes away and is let go of.
    [Fact]
    public void TheLogTellsAFight()
    {
        var watch = new Steered(Sturdy);
        var goes = uint.MaxValue;
        watch.Joins(1, turn => InTheOpen with { XCm = InTheOpen.XCm + (turn < goes ? 0 : (int)Math.Min(turn - goes, 100) * 17) });
        watch.Run(150);
        Assert.True(watch.Presses.Count >= 2);
        goes = watch.Turn;
        watch.Run(160);

        Assert.Equal(
            [WatchDid.Raises, WatchDid.Fights, WatchDid.HoldsFire, WatchDid.Lowers, WatchDid.GivesUp, WatchDid.Looks],
            watch.Said.SkipWhile(s => s.Did != WatchDid.Raises).Where(s => s.Did is not (WatchDid.Presses or WatchDid.AtPost)).Take(6).Select(s => s.Did));
        Assert.All(watch.Said.Where(s => s.Did is not (WatchDid.Born or WatchDid.AtPost)), s => Assert.Equal(1, s.Whom));
        var holds = watch.Said.Single(s => s.Did == WatchDid.HoldsFire).Turn;
        Assert.DoesNotContain(watch.Presses, p => p.Turn >= holds);

        // Warned first: from half a lock, for five seconds.
        Assert.True(watch.Said.Single(s => s.Did == WatchDid.Fights).Turn >= watch.Said.Single(s => s.Did == WatchDid.Raises).Turn + 50);
        Assert.DoesNotContain(watch.Presses, p => p.Turn < watch.Said.Single(s => s.Did == WatchDid.Fights).Turn);
    }

    // This one has another marked all the time, and presses a key as often as that.
    internal static void FightsBack(Steered watch, int player, int whom, int every, byte ability = Burst) => watch.Acts += () =>
    {
        watch.Cell.Mark(player, watch.Turn, whom);
        if (watch.Turn % every == 0)
        {
            watch.Cell.Press(player, ability, 1, watch.Turn);
        }
    };

    internal static FightFigures WithHeavy(FightFigures figures, Func<FightAbilityFigures, FightAbilityFigures> heavy) => figures with
    {
        Abilities = figures.Abilities.ToDictionary(a => a.Key, a => a.Key == FightAbility.CoveringFire ? heavy(a.Value) : a.Value),
    };
}
