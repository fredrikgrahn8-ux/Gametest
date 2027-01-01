using Gametest.Logic.Fights;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Places;

namespace Gametest.Logic.Tests.Fights.Opponent;

/// <summary>
/// The one who keeps watch when he fights, on the car's own round and by figures of the tests' own. Every place is said from the car's
/// middle. The test plays the cell: he goes 17 cm a turn at the calm walk and 50 at the jog, faces at once where he wants to, and a press
/// of his is taken as the rules take it. Each turn is asked twice, and he answers the same but for the press; not the turn in which he marks
/// somebody else than before, for asked again he may be past the warning already.
/// </summary>
public class OpponentFightTests
{
    private const uint Start = 1_000;
    private const int He = 7;
    private const FightAbility Quick = FightAbility.ControlledBurst;
    private const FightAbility Heavy = FightAbility.CoveringFire;

    private static readonly WatchRound Round = TheCar.Watch;

    private static readonly OpponentFigures Ours = new()
    {
        StandsTurns = 50,
        SeesDegrees = 180,
        LooksTurns = 30,
        LooksAgainTurns = 100,
        RaisesWithinCm = 3_000,
        LowersBeyondCm = 3_300,
        KeepsWithinCm = 2_500,
        SeesLateTurns = 10,
        WarnsTurns = 30,
        WarnsAtLeastTurns = 18,
        WarnsUntilCm = 1_500,
        WaitsTurns = 20,
        StandsBeforeAimTurns = 6,
        HeavyEveryTurns = 120,
        LooksForTurns = 15,
        GivesUpTurns = 100,
        QuietTurns = 140,
    };

    // On the first leg, which goes towards +z and is 1 707 cm long; so far along it he is at (1 406, 598).
    private static readonly RoundSpot OnTheWay = new(0, 500);

    // Turn 0 is the turn the weapon goes up in.
    [Theory]
    [InlineData(1_400, null, null, 18)]
    [InlineData(1_499, null, null, 18)]
    [InlineData(1_500, null, null, 30)]
    [InlineData(1_600, null, null, 30)]
    [InlineData(1_600, 5, null, 5)]
    [InlineData(1_600, null, 5, 5)]
    [InlineData(1_400, 25, null, 18)]
    public void TheWarningEnds(int awayCm, int? locksFrom, int? takesAimFrom, int presses)
    {
        var watch = new Fought();
        var goes = watch.Go(presses + 1, i => [watch.Off(-awayCm) with { LocksHim = i >= locksFrom, TakesAimAtHim = i >= takesAimFrom }]);
        Assert.All(goes[..presses], d => Assert.Equal((OpponentGoes.Stands, -9_000, He, null), (d.Goes, d.HeadingCentiDegrees, d.Marks, d.Presses)));
        Assert.Equal((OpponentGoes.Strolls, He, Quick), (goes[presses].Goes, goes[presses].Marks, goes[presses].Presses));
    }

    // In all, and only where he sees it: neither what one goes from him counts, nor what one is out of his sight or just outside.
    [Fact]
    public void TheWarningIsAsLongAsOneIsInsideAndDoesNotGo()
    {
        Assert.Equal(40, PressesWhen(at => at with { GoesFromHim = true }));
        Assert.Equal(40, PressesWhen(at => at with { IsSeen = false }));
        Assert.Equal(40, PressesWhen(at => at with { XCm = Round.MiddleXCm + 2_600, ZCm = Round.MiddleZCm }));
        Assert.Equal(30, PressesWhen(at => at with { Pace = Pace.Run }));

        static int PressesWhen(Func<OpponentOther, OpponentOther> meanwhile)
        {
            var watch = new Fought();
            return watch.Go(80, i => [i is >= 5 and < 15 ? meanwhile(watch.Off(-1_600)) : watch.Off(-1_600)]).FindIndex(d => d.Presses is not null);
        }
    }

    // The short warning is for one who comes close and stays.
    [Fact]
    public void WhoGoesAgainFromCloseByHasTheWholeWarning()
    {
        var watch = new Fought();
        Assert.Equal(18 + 7, watch.Go(80, i => [watch.Off(-1_400) with { GoesFromHim = i is >= 15 and < 25 }]).FindIndex(d => d.Presses is not null));
    }

    // It is counted from when the rules have it that he has marked one: a mark that is refused raises no weapon.
    [Fact]
    public void NobodyIsWarnedBeforeTheWeaponIsUp()
    {
        var watch = new Fought { RefusesMarks = true };
        Assert.All(watch.Go(60, _ => [watch.Off(-1_400)]), d => Assert.Equal((He, null), (d.Marks, d.Presses)));
        watch.RefusesMarks = false;
        Assert.Equal(18, watch.Go(40, _ => [watch.Off(-1_400)]).FindIndex(d => d.Presses is not null));
    }

    // Nor before anybody can see it: one is warned at half a lock, and is shown the weapon raised then. Marked in turn 0, his lock is that after so
    // many turns, fast or slowly, and he is asked before the lock of the turn has grown.
    [Theory]
    [InlineData(75, 7)]
    [InlineData(30, 17)]
    public void TheWarningBeginsWhenTheWeaponIsSeenToGoUp(int tenthsATurn, int isUpAfter)
    {
        foreach (var (awayCm, warns) in new[] { (1_400, 18), (1_600, 30) })
        {
            var watch = new Fought();
            var goes = watch.Go(80, i =>
            {
                watch.Lock = Math.Clamp((i - 1) * tenthsATurn / 10, 0, 100);
                return [watch.Off(-awayCm)];
            });
            Assert.Equal(isUpAfter + warns, goes.FindIndex(d => d.Presses is not null));
        }
    }

    [Fact]
    public void HeKnowsAtWhichLockOneIsWarned() => Assert.Equal(OpponentFight.WeaponUpLockPercent * 10, Helmet.WarnsAt(HelmetKind.Simple));

    // One who hits him takes from his lock: the warning goes on all the same, for as long as he has that one marked.
    [Theory]
    [InlineData(1_400, 18)]
    [InlineData(1_600, 30)]
    public void ALockThatSinksTakesNothingBack(int awayCm, int warns)
    {
        var watch = new Fought();
        Assert.Equal(warns, watch.Go(40, i =>
        {
            watch.Lock = i is >= 4 and < 12 ? 20 : 100;
            return [watch.Off(-awayCm)];
        }).FindIndex(d => d.Presses is not null));
    }

    // By the figures of the plan, and with eyes as late as his: he is at the west post, and one jogs straight in from its start. It turns a second
    // after the weapon has gone up and jogs out again, or it stays.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhoTurnsRoundASecondAfterTheWeaponWentUpIsNotShotAt(bool turns)
    {
        const int Late = 12;
        var planned = Ours with
        {
            SeesDegrees = 200,
            RaisesWithinCm = 4_000,
            LowersBeyondCm = 4_200,
            KeepsWithinCm = 3_600,
            WarnsTurns = 50,
            WarnsAtLeastTurns = 30,
            WarnsUntilCm = 1_000,
            WaitsTurns = 24,
            StandsBeforeAimTurns = 8,
            HeavyEveryTurns = 160,
            LooksForTurns = 30,
            GivesUpTurns = 140,
            QuietTurns = 140,
        };
        var watch = new Fought(planned with { StandsTurns = 1_000 }, new(4, 0), headingCentiDegrees: -9_000) { Lock = 0 };
        List<int> way = [0]; // how far it has come, a turn at a time
        var (@lock, isUpIn) = (0, int.MaxValue);
        var goes = watch.Go(300, i =>
        {
            @lock = watch.Self.Marked == He ? Math.Min(1_000, @lock + (watch.HasBeenMarkedFor > 1 ? 75 : 0)) : 0;
            watch.Lock = @lock / 10;
            isUpIn = Math.Min(isUpIn, @lock >= 500 ? i - 1 : int.MaxValue);
            way.Add(Math.Max(0, way[^1] + (i > isUpIn + 10L ? (turns ? -50 : 0) : 50)));
            var (at, was) = (On(way[Math.Max(0, i - Late)]), On(way[Math.Max(0, i - Late - 10)]));
            return [at with { GoesFromHim = Away(at) - Away(was) >= 50 }];
        });

        Assert.NotEqual(int.MaxValue, isUpIn);
        Assert.Equal(turns, goes.All(d => d.Presses is null));
        Assert.Equal(turns, goes[^1].Marks == 0);

        // From (-4 800, 1 400) towards him.
        OpponentOther On(int cm) => Other(-4_800 + (cm * 33 / 36), 1_400 - (cm * 14 / 36), Pace.Walk);

        double Away(OpponentOther it) => Math.Sqrt(Math.Pow(it.XCm - watch.Self.XCm, 2) + Math.Pow(it.ZCm - watch.Self.ZCm, 2));
    }

    // The server stands still for five seconds just after the weapon went up. One was shown nothing in that time, so a second of it is all that counts.
    [Theory]
    [InlineData(1_400, 18)]
    [InlineData(1_600, 30)]
    public void AStallIsNoWarning(int awayCm, int warns)
    {
        var watch = new Fought();
        Assert.All(watch.Go(3, _ => [watch.Off(-awayCm)]), d => Assert.Null(d.Presses));
        watch.Stalls(50);

        // Two turns have been counted, and ten for all of the gap.
        Assert.Equal(warns - 12, watch.Go(60, _ => [watch.Off(-awayCm)]).FindIndex(d => d.Presses is not null));
    }

    [Fact]
    public void WhoHasALockOnHimAlreadyGetsNoWarning()
    {
        foreach (var locks in new[] { true, false })
        {
            // It stands outside, 27 m off, and comes in to 14 m.
            var watch = new Fought { Lock = 0 };
            Assert.All(watch.Go(40, _ => [Other(368, 2_575) with { LocksHim = locks }]), d => Assert.Equal((0, null), (d.Marks, d.Presses)));
            var goes = watch.Go(30, i =>
            {
                watch.Lock = Math.Clamp((i - 1) * 10, 0, 100);
                return [watch.Off(-1_400) with { LocksHim = locks }];
            });
            Assert.All(goes, d => Assert.Equal(He, d.Marks));

            // Else it is half a lock after five turns, and the shortest warning from there.
            Assert.Equal(locks ? 6 : 5 + 18, goes.FindIndex(d => d.Presses is not null));
        }
    }

    [Fact]
    public void WhoGoesFromHimIsNotShotAt()
    {
        var watch = new Fought();
        var stood = watch.Off(-1_400);
        var goes = watch.Go(400, i => [stood with { ZCm = stood.ZCm - (50 * Math.Clamp(i - 9, 0, 80)), GoesFromHim = i >= 10 }]);
        Assert.All(goes, d => Assert.Null(d.Presses));
        Assert.All(goes[..30], d => Assert.Equal((OpponentGoes.Stands, He), (d.Goes, d.Marks)));
        Assert.Equal(0, goes[^1].Marks);
    }

    [Fact]
    public void HeFiresAtHalfALock()
    {
        var watch = InAFight(@lock: 49);
        Assert.All(watch.Go(60, _ => [watch.Off(-1_400)]), d => Assert.Equal((OpponentGoes.Strolls, He, null), (d.Goes, d.Marks, d.Presses)));
        watch.Lock = 50;
        Assert.Equal(new(OpponentGoes.Strolls, watch.Memory.Fight!.Back, -9_000, He, Quick), watch.Next(watch.Off(-1_400)));
    }

    // 60 m off and 40 from the middle, before him or behind his back, and also one whom he only hears. He turns in the first turn, and presses as
    // soon as he has a mark and half a lock.
    [Theory]
    [InlineData(0, true)]
    [InlineData(18_000, true)]
    [InlineData(18_000, false)]
    public void HitByOneHeSeesHeFightsWhereverThatOneIs(int headingCentiDegrees, bool isSeen)
    {
        var at = Other(600, -4_000) with { IsSeen = isSeen };
        var watch = new Fought(Ours, new(1, 300), headingCentiDegrees) { Lock = 49 };

        // It breaks off a look at somebody else.
        watch.Next(Other(600, 6_000) with { Id = 3, Pace = Pace.Walk });
        Assert.NotNull(watch.Memory.LooksSince);
        watch.Self = watch.Self with { HeadingCentiDegrees = headingCentiDegrees };

        var way = watch.WayTo(at);
        Assert.Equal((He, way, null), Said(watch.Next(new Told(HitBy: He), at)));
        Assert.Null(watch.Memory.LooksSince);
        way = watch.WayTo(at);
        Assert.Equal((He, way, null), Said(watch.Next(at)));
        watch.Lock = 50;
        Assert.Equal((He, isSeen ? Quick : null), (watch.Next(at).Marks, watch.PressedLast));

        static (int, int, FightAbility?) Said(OpponentDoes does) => (does.Marks, does.HeadingCentiDegrees, does.Presses);
    }

    // Whom he is not told of, and one who has fallen meanwhile, he cannot fight.
    [Fact]
    public void HitByNobodyHeKnowsHeMarksNobody()
    {
        var at = Other(1_300, -4_000);
        foreach (var (by, others) in new[] { (0, new[] { at }), (3, new[] { at }), (He, new[] { at with { IsDown = true } }), (He, []) })
        {
            var watch = new Fought(AllRound, OnTheWay);
            Assert.Equal((0, null), (watch.Next(new Told(IsHit: true, HitBy: by), others).Marks, watch.PressedLast));
            Assert.All(watch.Go(20, _ => [.. others]), d => Assert.Equal((0, null), (d.Marks, d.Presses)));
        }

        // Also when he has his back to the one who lies there, and does not see it.
        var turned = new Fought(Ours, OnTheWay);
        Assert.Equal(0, turned.Next(new Told(HitBy: He), Other(1_300, -5_500) with { IsDown = true }).Marks);
    }

    // While he warns one he turns to another who hits him, but in a fight he keeps to the one he fights.
    [Fact]
    public void HitByAnotherHeTurnsToThatOneUnlessHeFights()
    {
        var watch = new Fought();
        watch.Go(5, _ => [watch.Off(-1_400)]);
        var another = Other(1_300, -4_000) with { Id = 3 };
        Assert.Equal(3, watch.Next(new Told(HitBy: 3), watch.Off(-1_400), another).Marks);
        Assert.Equal((3, Quick), (watch.Next(watch.Off(-1_400), another).Marks, watch.PressedLast));

        watch = InAFight(@lock: 0);
        Assert.Equal(He, watch.Next(new Told(HitBy: 3), watch.Off(-1_400), another).Marks);
        Assert.Equal(He, watch.Next(watch.Off(-1_400), another).Marks);
    }

    // To and fro on the leg that he is on, one that begins at a post and one that ends at one: he turns where it ends and nowhere else.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(7)]
    public void HeGoesWhileHeFires(int leg)
    {
        var watch = InAFight(@lock: 79, new RoundSpot(leg, 500));
        var (from, to) = (Round.Corners[leg], Round.Corners[(leg + 1) % 8]);
        var back = false;
        var (turns, presses) = (0, 0);
        for (var i = 0; i < 400; i++)
        {
            var at = Other(0, 0);
            var (way, isAtTheStart, isAtTheEnd) = (watch.WayTo(at), IsPast(to, from), IsPast(from, to));
            var does = watch.Next(at);
            Assert.Equal((i, OpponentGoes.Strolls, way, He), (i, does.Goes, does.HeadingCentiDegrees, does.Marks));
            Assert.Equal((i, isAtTheEnd || (back && !isAtTheStart)), (i, does.Back));
            turns += does.Back != back ? 1 : 0;
            back = does.Back;
            presses += does.Presses == Quick ? 1 : 0;
            Assert.NotEqual(Heavy, does.Presses);
        }

        Assert.Equal((leg switch { 0 => 4, 1 => 6, _ => 3 }, 13), (turns, presses));

        // Whether he has come to that end of the leg, or a step past it.
        bool IsPast((int XCm, int ZCm) one, (int XCm, int ZCm) other)
        {
            long dx = other.XCm - one.XCm;
            long dz = other.ZCm - one.ZCm;
            return (((watch.Self.XCm - other.XCm) * dx) + ((watch.Self.ZCm - other.ZCm) * dz)) >= 0;
        }
    }

    // He is put somewhere else in the middle of it: from there he goes to and fro on the leg that he is on then.
    [Fact]
    public void PutElsewhereHeGoesOnTheLegHeIsOn()
    {
        var watch = InAFight(@lock: 0);
        watch.StandAt(new(3, 800));
        var goes = watch.Go(400, _ => [Other(0, 0)]);
        Assert.All(watch.Went[^400..], s => Assert.True(s.Leg == 3 || s == new RoundSpot(4, 0) || (s.Leg == 2 && s.CmAlong > 1_430)));
        Assert.Equal([false, true], goes.Select(d => d.Back).Distinct().Order());
    }

    [Fact]
    public void HeTurnsBackWhereHeLosesSight()
    {
        var watch = InAFight(@lock: 0);
        var last = watch.Off(-1_400);
        Assert.All(watch.Go(10, _ => [last]), d => Assert.False(d.Back));

        // He faces where he saw it, and goes back until it is time to look for it.
        foreach (var n in Enumerable.Range(1, 14))
        {
            var way = watch.WayTo(last);
            Assert.Equal((n, new OpponentDoes(OpponentGoes.Strolls, Back: true, way, He)), (n, watch.Next()));
        }

        Assert.Equal((OpponentGoes.Jogs, He, null), (watch.Next().Goes, watch.Memory.Marks, watch.PressedLast));

        // He sees it and goes on as he went, and turns again when it is gone again.
        var back = watch.Memory.Fight!.Back;
        Assert.All(watch.Go(20, _ => [watch.Off(-1_400)]), d => Assert.Equal((OpponentGoes.Strolls, back), (d.Goes, d.Back)));
        Assert.All(watch.Go(14, _ => []), d => Assert.Equal((OpponentGoes.Strolls, !back), (d.Goes, d.Back)));
    }

    // What he hears meanwhile he faces, also when it has gone silent again.
    [Fact]
    public void HeFacesTheSoundOfTheOneHeHasLost()
    {
        var watch = InAFight(@lock: 0);
        watch.Next();
        var sound = watch.Off(0, -1_000) with { IsSeen = false, Pace = Pace.Walk };
        var way = watch.WayTo(sound);
        Assert.Equal(0, way);
        Assert.Equal(0, watch.Next(sound).HeadingCentiDegrees);
        Assert.All(watch.Go(5, _ => []), d => Assert.Equal(0, d.HeadingCentiDegrees));

        // It has shown itself again and is gone: he faces the place, and not the direction it was in.
        var last = watch.Off(-1_400);
        Assert.Equal(-9_000, watch.Next(last).HeadingCentiDegrees);
        foreach (var there in Enumerable.Range(0, 10).Select(_ => watch.WayTo(last)))
        {
            Assert.Equal(there, watch.Next().HeadingCentiDegrees);
        }

        Assert.NotEqual(-9_000, watch.WayTo(last));
    }

    [Fact]
    public void HeDoesNotGoToAndFroOverOneStep()
    {
        var watch = InAFight(@lock: 0, new RoundSpot(1, 600));
        var goes = watch.Go(300, i => i % 6 < 3 ? [Other(0, 0)] : []);
        var turned = Enumerable.Range(1, 299).Where(i => goes[i].Back != goes[i - 1].Back).ToList();
        Assert.All(goes, d => Assert.Equal(OpponentGoes.Strolls, d.Goes));
        Assert.InRange(turned.Count, 10, 15);
        Assert.All(turned.Zip(turned.Skip(1)), t => Assert.InRange(t.Second - t.First, 20, 26));
    }

    // Out of his sight still when the two seconds have gone, he turns then: he has seen it since he turned last.
    [Fact]
    public void WhoIsGoneAgainTooSoonIsTurnedBackForWhenTheTimeHasGone()
    {
        var watch = InAFight(@lock: 0);
        var goes = watch.Go(25, i => i is < 5 or (>= 10 and < 14) ? [watch.Off(-1_400)] : []);
        Assert.Equal([.. Enumerable.Repeat(false, 5), .. Enumerable.Repeat(true, 20)], goes.Select(d => d.Back));
        Assert.False(watch.Next().Back);
    }

    // As long as he has not seen it he has turned back once for it, however long that is.
    [Fact]
    public void HeTurnsBackOnceForEachTimeHeLosesSight()
    {
        var watch = InAFight(@lock: 0, new RoundSpot(0, 1_100), AllRound with { LooksForTurns = 90 });
        watch.Go(5, _ => [watch.Off(-1_400)]);
        Assert.All(watch.Go(60, _ => []), d => Assert.Equal((OpponentGoes.Strolls, true), (d.Goes, d.Back)));
    }

    // A quick one goes at once and the pause is twelve turns: he waits for twenty more.
    [Fact]
    public void HeWaitsLongerThanHeMust()
    {
        var watch = InAFight(@lock: 79);
        Assert.Equal([0, 32, 64, 96, 128], Presses(watch.Go(150, _ => [watch.Off(-1_400)]), Quick));
    }

    [Fact]
    public void AfterTheHeavyHeWaitsNoLonger()
    {
        // 32 turns after the quick one he stops, stands for six and presses; the pause after it is over 24 turns later.
        var watch = InAFight(@lock: 100);
        var goes = watch.Go(100, _ => [watch.Off(-1_400)]);
        Assert.Equal([38], Presses(goes, Heavy));
        Assert.Equal([0, 38 + 24 + 20], Presses(goes, Quick));
    }

    [Fact]
    public void APressThatDidNotGoIsNotRepeatedAtOnce()
    {
        var watch = InAFight(@lock: 79);
        watch.RefusesPresses = true;
        Assert.Equal([0, 5, 10, 15], Presses(watch.Go(18, _ => [watch.Off(-1_400)]), Quick));

        // A quick one that did not go is none that he has fired: no heavy one comes before it.
        watch.Lock = 100;
        var goes = watch.Go(100, _ => [watch.Off(-1_400)]);
        Assert.All(goes, d => Assert.Equal(OpponentGoes.Strolls, d.Goes));

        // A heavy one that did not go is not asked for again before he has gone for a while and stood still anew, but none of the time from one to
        // the next is reckoned from it. Meanwhile he asks for the quick one, each half second, and the last of those is as long before he stops.
        watch.RefusesPresses = false;
        watch.Go(10, _ => [watch.Off(-1_400)]);
        watch.RefusesPresses = true;
        goes = watch.Go(90, _ => [watch.Off(-1_400)]);
        var first = Presses(goes, Heavy)[0];
        Assert.All(goes[(first + 1)..(first + 15)], d => Assert.Equal(OpponentGoes.Strolls, d.Goes));
        Assert.All(goes[(first + 15)..(first + 21)], d => Assert.Equal((OpponentGoes.Stands, null), (d.Goes, d.Presses)));
        Assert.Equal(first + 21, Presses(goes, Heavy)[1]);
        Assert.Equal([first + 5, first + 10], Presses(goes[..(first + 21)], Quick).Where(i => i > first));
    }

    [Fact]
    public void AFightNeverBeginsWithTheLongOne()
    {
        // The rules' pause is as short here as makes the ten turns tell.
        var watch = new Fought(AllRound with { WaitsTurns = 0 }, OnTheWay) { PauseTurns = 2 };
        var goes = watch.Go(60, _ => [watch.Off(-1_400)]);
        Assert.Equal(18, Presses(goes, Quick)[0]);
        Assert.All(goes[18..28], d => Assert.Equal(OpponentGoes.Strolls, d.Goes));
        Assert.All(goes[28..34], d => Assert.Equal((OpponentGoes.Stands, null), (d.Goes, d.Presses)));
        Assert.Equal((OpponentGoes.Stands, Heavy), (goes[34].Goes, goes[34].Presses));

        // One who was fired at in another fight is fired at with the quick one first in the next.
        watch = InAFight(@lock: 100);
        watch.Go(20, _ => [watch.Off(-1_400)]);
        watch.Go(200, _ => []);
        watch.StandAt(OnTheWay);
        goes = watch.Go(100, _ => [watch.Off(-1_400)]);
        Assert.Equal((18, Quick), (goes.FindIndex(d => d.Presses is not null), goes[18].Presses));

        // Also when he could not press before he had gone for long enough: his lock sinks as soon as the weapon is up.
        watch = InAFight(@lock: 100);
        watch.Go(20, _ => [watch.Off(-1_400)]);
        watch.Go(200, _ => []);
        watch.StandAt(OnTheWay);
        goes = watch.Go(100, i =>
        {
            watch.Lock = i is < 3 or >= 40 ? 100 : 0;
            return [watch.Off(-1_400)];
        });
        Assert.Equal((40, Quick), (goes.FindIndex(d => d.Presses is not null), goes[40].Presses));
    }

    // The time from one long one to the next goes on from fight to fight.
    [Fact]
    public void TheHeavyDoesNotComeSoonerInTheNextFight()
    {
        var watch = InAFight(@lock: 100, figures: AllRound with { HeavyEveryTurns = 400 });
        Assert.Equal([38], Presses(watch.Go(60, _ => [watch.Off(-1_400)]), Heavy));
        watch.Go(140, _ => []);
        watch.StandAt(OnTheWay);
        Assert.Equal(0, watch.Memory.Marks);

        // 200 turns have gone, and 162 of them since the press.
        var heavies = Presses(watch.Go(400, _ => [watch.Off(-1_400)]), Heavy);
        Assert.InRange(heavies[0], 400 - 162, 400 - 162 + 40);
    }

    [Fact]
    public void TheHeavyComesAfterAMomentStandingStill()
    {
        var watch = InAFight(@lock: 80);
        var goes = watch.Go(900, _ => [watch.Off(-1_400)]);
        var heavies = Presses(goes, Heavy);
        Assert.InRange(heavies.Count, 5, 7);
        Assert.All(heavies, h =>
        {
            Assert.Equal((OpponentGoes.Stands, He), (goes[h].Goes, goes[h].Marks));
            Assert.All(goes[(h - 6)..h], d => Assert.Equal((OpponentGoes.Stands, null), (d.Goes, d.Presses)));
            Assert.All(goes[(h - 16)..(h - 6)], d => Assert.Equal(OpponentGoes.Strolls, d.Goes));
        });
        Assert.All(heavies.Zip(heavies.Skip(1)), h => Assert.InRange(h.Second - h.First, 120, 160));
        Assert.Equal(heavies.Count * 19, goes.Count(d => d.Goes == OpponentGoes.Stands));

        // Not under four fifths of a lock, not before it is ready, and with a shorter time of his own not before that either.
        watch = InAFight(@lock: 79);
        Assert.Empty(Presses(watch.Go(300, _ => [watch.Off(-1_400)]), Heavy));
        watch = InAFight(@lock: 100, figures: AllRound with { HeavyEveryTurns = 0 });
        heavies = Presses(watch.Go(300, _ => [watch.Off(-1_400)]), Heavy);
        Assert.All(heavies.Zip(heavies.Skip(1)), h => Assert.InRange(h.Second - h.First, 70 + 6, 90));
    }

    // Nor for a fall: he gets up whole, is hit at once, and all that makes him wait is his own time. He falls a while after the shot, or right after
    // the press.
    [Theory]
    [InlineData(20)]
    [InlineData(0)]
    public void TheHeavyDoesNotComeSoonerAfterAFall(int fallsAfter)
    {
        var watch = InAFight(@lock: 100);
        Assert.Equal(Heavy, watch.Go(39, _ => [watch.Off(-1_400)])[38].Presses);
        watch.Go(fallsAfter, _ => [watch.Off(-1_400)]);
        watch.Self = watch.Self with { IsDown = true };
        watch.Go(20, _ => []);
        watch.StandAt(OnTheWay);
        watch.Self = watch.Self with { IsDown = false, ActsFrom = 0, HeavyFrom = 0 };
        watch.Next(new Told(HitBy: He), watch.Off(-1_400));
        var next = Presses(watch.Go(200, _ => [watch.Off(-1_400)]), Heavy)[0] + fallsAfter + 22;
        Assert.InRange(next, 120, 120 + 40);
    }

    // What he waited for is gone while he stands: he goes on, and fires the quick one.
    [Fact]
    public void HeDoesNotAimAtOneWhoAims()
    {
        var watch = InAFight(@lock: 100);
        var goes = watch.Go(200, i => [watch.Off(-1_400) with { TakesAimAtHim = i > 0 }]);
        Assert.All(goes, d => Assert.Equal(OpponentGoes.Strolls, d.Goes));
        Assert.Equal([0, 32, 64, 96, 128, 160, 192], Presses(goes, Quick));

        watch = InAFight(@lock: 100);
        goes = watch.Go(40, i => [watch.Off(-1_400) with { TakesAimAtHim = i >= 35 }]);
        Assert.All(goes[32..35], d => Assert.Equal((OpponentGoes.Stands, null), (d.Goes, d.Presses)));
        Assert.Equal((OpponentGoes.Strolls, Quick), (goes[35].Goes, goes[35].Presses));
    }

    // Until the turn the shot goes in, whatever he sees; and no longer when the aim is lost.
    [Theory]
    [InlineData(12, 50)]
    [InlineData(4, 42)]
    public void HeStandsThroughHisAim(int isLostAfter, int until)
    {
        var watch = InAFight(@lock: 100);
        Assert.Equal(Heavy, watch.Go(39, _ => [watch.Off(-1_400)])[38].Presses);
        var goes = watch.Go(13, i =>
        {
            watch.LosesAim = i == isLostAfter;
            return i % 2 == 0 ? [] : [watch.Off(-1_400) with { TakesAimAtHim = true }];
        });
        Assert.All(goes[..(until - 38)], d => Assert.Equal((OpponentGoes.Stands, -9_000, He, null), (d.Goes, d.HeadingCentiDegrees, d.Marks, d.Presses)));
        Assert.Equal((OpponentGoes.Strolls, He), (goes[until - 38].Goes, goes[until - 38].Marks));
    }

    // One turn is asked of after the shot has gone, and his cell still says when that was.
    [Fact]
    public void AnAimThatIsOverHoldsHimNoLonger()
    {
        var watch = InAFight(@lock: 0);
        watch.Self = watch.Self with { AimsUntil = watch.Turn - 1 };
        Assert.Equal(OpponentGoes.Strolls, watch.Next(watch.Off(-1_400)).Goes);
    }

    // The turns stand still while he takes aim, and the shot goes in the first that comes. By then the pause and his own waiting would have been
    // over long ago: he waits from the shot, the pause and his own time, as when it goes in time.
    [Fact]
    public void AfterALateHeavyHeWaitsAsAfterAny()
    {
        var watch = InAFight(@lock: 100);
        Assert.Equal(Heavy, watch.Go(39, _ => [watch.Off(-1_400)])[38].Presses);
        watch.Stalls(60);
        Assert.Equal(watch.PauseTurns + AllRound.WaitsTurns, Presses(watch.Go(60, _ => [watch.Off(-1_400)]), Quick)[0]);
    }

    // The rules begin an aim over at whoever he marks while it lasts. He lets go of the one it was for in the middle of it, as that one falls or has
    // been outside for long, and another stands inside, or the same one comes in again: he marks nobody before the aim is over, and that one is
    // warned as any. Meanwhile he stands, and looks at the one he let go of.
    [Theory]
    [InlineData(true, 8, 0)]
    [InlineData(false, 8, 6)]
    [InlineData(false, He, 6)]
    public void AnAimGoesOverToNobody(bool falls, int next, int letsGoAfter)
    {
        var watch = InAFight(@lock: 100);
        Assert.Equal(Heavy, watch.Go(39, i => [First(i < 5)])[38].Presses);
        var goes = watch.Go(60, i =>
        {
            var inside = watch.Off(-1_400) with { Id = next };
            return next == He ? [i > letsGoAfter ? inside : First(false)] : [First(false) with { IsDown = falls }, inside];
        });
        Assert.All(goes[..letsGoAfter], d => Assert.Equal((OpponentGoes.Stands, He), (d.Goes, d.Marks)));
        Assert.All(goes[letsGoAfter..12], d => Assert.Equal((OpponentGoes.Stands, 0), (d.Goes, d.Marks)));
        Assert.All(goes[12..30], d => Assert.Equal((OpponentGoes.Stands, next, null), (d.Goes, d.Marks, d.Presses)));
        Assert.Equal((OpponentGoes.Strolls, 2), (goes[30].Goes, watch.Fights));
        Assert.Equal(43, Presses(goes, Quick)[0]);
        Assert.Empty(Presses(goes, Heavy));

        OpponentOther First(bool isInside) => watch.Off(isInside || falls ? -1_400 : 1_500);
    }

    // Nor when the turn the shot was to go in has been left out: it goes in the first that comes, after he has said whom he marks.
    [Fact]
    public void ALateAimGoesOverToNobody()
    {
        var watch = InAFight(@lock: 100);
        Assert.Equal(Heavy, watch.Go(39, _ => [watch.Off(-1_400)])[38].Presses);
        Assert.Equal(0, watch.Next(watch.Off(-1_400) with { IsDown = true }).Marks);
        watch.Stalls(60);
        Assert.Equal([0, 8, 8], watch.Go(3, _ => [watch.Off(-1_400) with { Id = 8 }]).Select(d => d.Marks));
    }

    // Who hits him meanwhile he fights from then on, but marks when the aim is over, and fires the quick one first.
    [Fact]
    public void WhoHitsHimInAnOldAimIsNotAimedAtWithIt()
    {
        var watch = InAFight(@lock: 100);
        Assert.Equal(Heavy, watch.Go(39, _ => [watch.Off(-1_400)])[38].Presses);
        Assert.Equal(0, watch.Next(watch.Off(-1_400) with { IsDown = true }).Marks);
        Assert.Equal((OpponentGoes.Stands, 0), (watch.Next(new Told(HitBy: 8), watch.Off(-1_400) with { Id = 8 }) is var hit ? hit.Goes : default, hit.Marks));
        Assert.Equal((2, 8), (watch.Fights, watch.Memory.Fight?.Id));

        var goes = watch.Go(60, _ => [watch.Off(-1_400) with { Id = 8 }]);
        Assert.All(goes[..10], d => Assert.Equal((OpponentGoes.Stands, 0), (d.Goes, d.Marks)));
        Assert.All(goes[10..], d => Assert.Equal((OpponentGoes.Strolls, 8), (d.Goes, d.Marks)));
        Assert.Equal((41, 0), (Presses(goes, Quick)[0], Presses(goes, Heavy).Count));
    }

    [Fact]
    public void HeLetsOneGoWhoGoes()
    {
        // It has gone from him for twenty turns when he would press.
        Assert.Null(AfterGoing(20, 2_100).PressedLast);
        Assert.Equal(Quick, AfterGoing(19, 2_100).PressedLast);
        Assert.Equal(Quick, AfterGoing(20, 2_000).PressedLast);
        Assert.Equal(Quick, AfterGoing(20, 2_100, i => i == 1).PressedLast);
        Assert.Null(AfterGoing(20, 2_100, i => i == 0).PressedLast);

        // He holds his fire as long as it keeps away, also when it stands there or is behind something for a while, and he goes on.
        var watch = AfterGoing(20, 2_100);
        var there = watch.Off(-2_100);
        var goes = watch.Go(100, i => i is 50 or 51 ? [] : [there]);
        Assert.All(goes, d => Assert.Equal((OpponentGoes.Strolls, He, null), (d.Goes, d.Marks, d.Presses)));

        // It fires, or is half a metre nearer than where it had gone to: that is all.
        Assert.Equal(Quick, watch.Next(there with { HasFired = true }).Presses);
        watch = AfterGoing(20, 2_100);
        there = watch.Off(-2_100);
        Assert.Null(watch.Next(there).Presses);
        Assert.Null(watch.Next(there with { XCm = there.XCm + 45 }).Presses);
        Assert.Null(watch.Next(there with { XCm = there.XCm - 200 }).Presses);
        Assert.Null(watch.Next(there with { XCm = there.XCm - 155 }).Presses);
        Assert.Equal(Quick, watch.Next(there with { XCm = there.XCm - 145 }).Presses);

        // His own steps are no coming nearer. It goes ten metres sideways, by steps that bring it no nearer to him or twenty centimetres nearer in
        // all, and stands there while he walks towards that side: where it was is then much farther off than where it is.
        foreach (var nearerCm in new[] { 0, 20 })
        {
            watch = AfterGoing(20, 2_100);
            there = watch.Off(-2_100);
            goes = watch.Go(42, i =>
            {
                if (i is > 0 and <= 20)
                {
                    double dx = there.XCm - watch.Self.XCm, dz = there.ZCm - watch.Self.ZCm;
                    var away = Math.Sqrt((dx * dx) + (dz * dz));
                    var (angle, left) = (Math.Atan2(dz, dx) - (50 / away), away - (nearerCm / 20));
                    there = watch.Off((int)Math.Round(left * Math.Cos(angle)), (int)Math.Round(left * Math.Sin(angle)));
                }

                return [there];
            });
            Assert.All(goes, d => Assert.Equal((OpponentGoes.Strolls, false, null), (d.Goes, d.Back, d.Presses)));
        }

        // At the calm walk straight towards him it is half a metre nearer in the third turn.
        watch = AfterGoing(20, 2_100);
        there = watch.Off(-2_100);
        Assert.Equal(3, watch.Go(8, i => [there with { XCm = there.XCm + (17 * i) }]).FindIndex(d => d.Presses is not null));

        // Being hit by it is as good as its firing, and one who goes is not aimed at with the long one either.
        watch = AfterGoing(20, 2_100);
        Assert.Equal(Quick, watch.Next(new Told(HitBy: He), watch.Off(-2_100)).Presses);
        watch = InAFight(@lock: 100);
        Assert.Equal(Quick, watch.Next(watch.Off(-1_400)).Presses);
        goes = watch.Go(35, i => [watch.Off(-2_100) with { GoesFromHim = i >= 13 }]);
        Assert.All(goes[31..33], d => Assert.Equal((OpponentGoes.Stands, null), (d.Goes, d.Presses)));
        Assert.All(goes[33..], d => Assert.Equal((OpponentGoes.Strolls, null), (d.Goes, d.Presses)));

        // It stops for a turn, and the two seconds begin over.
        watch = InAFight(@lock: 0);
        watch.Go(25, i => [watch.Off(-2_100) with { GoesFromHim = i != 12 }]);
        watch.Lock = 79;
        Assert.Equal(Quick, watch.Next(watch.Off(-2_100) with { GoesFromHim = true }).Presses);

        // It is so far off and goes from him for so many turns, and in the last of them his lock is enough.
        static Fought AfterGoing(int turns, int awayCm, Func<int, bool>? fires = null)
        {
            var watch = InAFight(@lock: 0);
            watch.Next(watch.Off(-awayCm));
            watch.Go(turns, i => [watch.Off(-awayCm) with { GoesFromHim = true, HasFired = fires?.Invoke(i) == true }]);
            watch.Lock = 79;
            watch.Next(watch.Off(-awayCm) with { GoesFromHim = true });
            return watch;
        }
    }

    // One who has gone for two seconds turns back, and is half a metre nearer while he still takes it for going away: what he sees of a pace is older than
    // that. He holds his fire no longer, in that turn nor in the next, until it has gone for two seconds anew.
    [Fact]
    public void WhoHasComeNearerIsHeldForAgainOnlyWhenTheTwoSecondsHaveBegunOver()
    {
        var watch = ComesNearer();
        Assert.All(Enumerable.Range(1, 19), _ => Assert.Null(Goes(watch).Memory.Fight!.HoldsFireAt));
        Assert.NotNull(Goes(watch).Memory.Fight!.HoldsFireAt);

        watch = ComesNearer();
        watch.Lock = 79;
        Assert.Equal(Quick, Goes(watch).PressedLast);

        static Fought ComesNearer()
        {
            var watch = InAFight(@lock: 0);
            watch.Go(25, _ => [watch.Off(-2_100) with { GoesFromHim = true }]);
            Assert.NotNull(watch.Memory.Fight!.HoldsFireAt);
            Assert.Null(Goes(watch).Memory.Fight!.HoldsFireAt);
            return watch;
        }

        static Fought Goes(Fought watch)
        {
            watch.Next(watch.Off(-2_040) with { GoesFromHim = true });
            return watch;
        }
    }

    // From (1 406, 598) the south end of the car is the shorter way back, and the north end the shorter way on. He goes on the same way past
    // the place, until he sees it.
    [Theory]
    [InlineData(1_200, -2_100, true)]
    [InlineData(100, 2_200, false)]
    public void HeGoesRoundToFindOne(int xCm, int zCm, bool back)
    {
        var watch = InAFight(@lock: 0);
        watch.Next(Other(xCm, zCm));
        Assert.All(watch.Go(14, _ => []), d => Assert.Equal(OpponentGoes.Strolls, d.Goes));
        var was = watch.Spot;
        for (var i = 0; i < 84; i++)
        {
            var way = watch.AlongTheRound(back);
            Assert.Equal((i, new OpponentDoes(OpponentGoes.Jogs, back, way, He)), (i, watch.Next()));
        }

        var nearest = RoundWalk.Nearest(Round, Round.MiddleXCm + xCm, Round.MiddleZCm + zCm);
        Assert.Equal(!back, RoundWalk.GoesBack(Round, watch.Spot, nearest));
        Assert.NotEqual(was, watch.Spot);

        // What he hears he faces, and he goes on.
        var sound = watch.Off(-1_000) with { IsSeen = false, Pace = Pace.Stroll };
        Assert.Equal(new(OpponentGoes.Jogs, back, -9_000, He), watch.Next(sound));
        Assert.Equal((OpponentGoes.Strolls, back, He), (watch.Next(watch.Off(-1_400)) is var does ? does.Goes : default, does.Back, does.Marks));

        // The next time the way is chosen anew: he has turned back when he lost it, and it was last seen fifteen metres on.
        var (atXCm, atZCm) = RoundWalk.At(Round, RoundWalk.Step(Round, watch.Spot, 1_500, back, stopsAtPosts: false));
        watch.Next(watch.Off(atXCm - watch.Self.XCm, atZCm - watch.Self.ZCm));
        Assert.All(watch.Go(14, _ => []), d => Assert.Equal((OpponentGoes.Strolls, !back), (d.Goes, d.Back)));
        Assert.All(watch.Go(10, _ => []), d => Assert.Equal((OpponentGoes.Jogs, back), (d.Goes, d.Back)));
    }

    [Fact]
    public void SlowedHeOnlyWalks()
    {
        var watch = InAFight(@lock: 0);
        watch.Self = watch.Self with { OnlyWalks = true };
        Assert.All(watch.Go(60, _ => []), d => Assert.Equal((OpponentGoes.Strolls, He), (d.Goes, d.Marks)));
        watch.Self = watch.Self with { OnlyWalks = false };
        Assert.Equal(OpponentGoes.Jogs, watch.Next().Goes);
    }

    [Fact]
    public void AtLastHeGivesUp()
    {
        var watch = InAFight(@lock: 100);
        watch.Next(watch.Off(-1_400));
        Assert.All(watch.Go(99, _ => []), d => Assert.Equal((He, null), (d.Marks, d.Presses)));
        GoesBackToTheRound(watch);
        watch.StandAt(OnTheWay);

        // It has a warning first, as if nothing had been.
        Assert.Equal(18, watch.Go(40, _ => [watch.Off(-1_400)]).FindIndex(d => d.Presses is not null));
    }

    [Fact]
    public void OutsideHeLetsGoUnlessHeIsHit()
    {
        // Outside from the first turn on, just so or by far.
        foreach (var xCm in new[] { -2_600, -6_000 })
        {
            var watch = InAFight(@lock: 0);
            Assert.All(watch.Go(40, _ => [Other(xCm, 0)]), d => Assert.Equal((OpponentGoes.Strolls, He), (d.Goes, d.Marks)));
            Assert.Equal((OpponentGoes.Stands, 0), (watch.Next(Other(xCm, 0)) is var gone ? gone.Goes : default, gone.Marks));

            // Hit in the last turn of them, and he keeps it for forty more; hit by another, he does not.
            foreach (var by in new[] { He, 3 })
            {
                watch = InAFight(@lock: 0);
                watch.Go(39, _ => [Other(xCm, 0)]);
                Assert.Equal(He, watch.Next(new Told(HitBy: by), Other(xCm, 0)).Marks);
                Assert.Equal(by == He ? 39 : 0, watch.Go(45, _ => [Other(xCm, 0)]).TakeWhile(d => d.Marks == He).Count());
            }

            // Inside for a turn, and it begins over; out of his sight, and it does not.
            watch = InAFight(@lock: 0);
            Assert.All(watch.Go(70, i => [i == 30 ? Other(0, 0) : Other(xCm, 0)]), d => Assert.Equal(He, d.Marks));
            watch = InAFight(@lock: 0);
            Assert.Equal(40, watch.Go(45, i => i is >= 30 and < 40 ? [] : [Other(xCm, 0)]).TakeWhile(d => d.Marks == He).Count());
        }
    }

    // The other closed the game: nobody tells him of it, and the rules let go of the mark.
    [Fact]
    public void WhoIsGoneIsLetGoOf()
    {
        var watch = InAFight(@lock: 100);
        watch.Next(watch.Off(-1_400));
        watch.RefusesMarks = true;
        var goes = watch.Go(99, _ => []);
        Assert.All(goes, d => Assert.Null(d.Presses));
        Assert.All(goes[14..], d => Assert.Equal(OpponentGoes.Jogs, d.Goes));
        GoesBackToTheRound(watch);
    }

    // For so long after the fall, be it his or the other's, and then the other is somebody who stands inside, and is warned as at first. It has never been
    // outside, and has done nothing. What he sees of a fall is as old as he is late.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheQuietAfterAFallEndsByItselfWithAWarning(bool heFell)
    {
        var watch = AfterTheFall(heFell, waits: 0);
        var left = Ours.QuietTurns - 60 - (heFell ? 0 : Ours.SeesLateTurns);
        var goes = watch.Go(left + 40, _ => [watch.Inward(500)]);
        Assert.All(goes[..left], d => Assert.Equal((0, null), (d.Marks, d.Presses)));
        Assert.All(goes[left..(left + 18)], d => Assert.Equal((OpponentGoes.Stands, He, null), (d.Goes, d.Marks, d.Presses)));
        Assert.Equal(Quick, goes[left + 18].Presses);
    }

    // He chooses nobody who lies there, however long ago the fall was.
    [Fact]
    public void WhoStillLiesThereWhenTheQuietIsOverIsLetBe()
    {
        var watch = AfterTheFall(heFell: false, waits: 0);
        Assert.All(watch.Go(Ours.QuietTurns * 2, _ => [watch.Inward(500) with { IsDown = true }]), d => Assert.Equal((0, null), (d.Marks, d.Presses)));
        Assert.Equal(18, watch.Go(40, _ => [watch.Inward(500)]).FindIndex(d => d.Presses is not null));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheQuietEndsSoonerForWhoGoesOutOrBeginsAgain(bool heFell)
    {
        // It is outside once, and has a warning when it comes in.
        var watch = AfterTheFall(heFell);
        Assert.Equal(0, watch.Next(Other(2_600, 0)).Marks);
        Assert.Equal(18, watch.Go(40, _ => [watch.Off(-1_400)]).FindIndex(d => d.Presses is not null));

        // It hits him.
        watch = AfterTheFall(heFell);
        Assert.Equal((He, null), (watch.Next(new Told(HitBy: He), watch.Off(-500)).Marks, watch.PressedLast));
        Assert.Equal(Quick, watch.Next(watch.Off(-500)).Presses);

        // That one ends without a fall, so there is nothing to be quiet for.
        watch.Go(140, _ => []);
        Assert.Equal(0, watch.Memory.Marks);
        Assert.Equal(He, watch.Next(watch.Inward(500)).Marks);

        // It has him marked, or takes aim: so there is no warning.
        foreach (var (locks, aims) in new[] { (true, false), (false, true) })
        {
            watch = AfterTheFall(heFell);
            Assert.Equal(He, watch.Next(watch.Off(-500) with { LocksHim = locks, TakesAimAtHim = aims }).Marks);
            Assert.Equal(Quick, watch.Next(watch.Off(-500) with { LocksHim = locks, TakesAimAtHim = aims }).Presses);
        }

        // It is quiet for that one alone, and that he hears it out there says nothing.
        watch = AfterTheFall(heFell);
        Assert.Equal(0, watch.Next(Other(2_600, 0, Pace.Walk) with { IsSeen = false }).Marks);
        Assert.Equal(0, watch.Next(watch.Off(-500)).Marks);
        Assert.Equal(3, watch.Next(watch.Off(-500), watch.Off(-900) with { Id = 3 }).Marks);
    }

    // In a fight one of the two falls, five metres from the other, and lies there for sixty turns. Then the other stands there so long and is let be.
    private static Fought AfterTheFall(bool heFell, int waits = 10)
    {
        var watch = InAFight(@lock: 100);
        watch.Go(5, _ => [watch.Off(-500)]);
        if (heFell)
        {
            watch.Self = watch.Self with { IsDown = true };
            Assert.All(watch.Go(60, _ => [watch.Off(-500)]), d => Assert.Equal((OpponentGoes.Stands, 0, null), (d.Goes, d.Marks, d.Presses)));
            watch.StandAt(default);
            watch.Self = watch.Self with { IsDown = false };
        }
        else
        {
            var goes = watch.Go(60, _ => [watch.Off(-500) with { IsDown = true }]);
            Assert.All(goes, d => Assert.Equal((0, null), (d.Marks, d.Presses)));
            Assert.All(goes[..30], d => Assert.Equal((OpponentGoes.Stands, -9_000), (d.Goes, d.HeadingCentiDegrees)));
        }

        Assert.All(watch.Go(waits, _ => [watch.Inward(500)]), d => Assert.Equal((0, null), (d.Marks, d.Presses)));
        watch.StandAt(OnTheWay);
        return watch;
    }

    // Whom he has only warned he has not fought.
    [Fact]
    public void AFallUnderAWarningIsNoQuiet()
    {
        var watch = new Fought();
        watch.Go(5, _ => [watch.Off(-1_400)]);
        watch.Next(watch.Off(-1_400) with { IsDown = true });
        Assert.Equal(He, watch.Next(watch.Off(-1_400)).Marks);
    }

    // Three who come and go, hide, lie there, fire, hit, lock him and aim, he falls now and then, his lock goes up and down, some of what he
    // asks for is refused, and turns are left out.
    [Fact]
    public void HeNeverPressesWithoutAMarkOrDown()
    {
        var once = Scripted(turned: false, out var watch);
        Assert.InRange(once.Count(d => d.Presses == Quick), 40, 400);
        Assert.InRange(once.Count(d => d.Presses == Heavy), 5, 80);
        Assert.InRange(once.Count(d => d.Goes == OpponentGoes.Jogs), 50, 5_000);
        Assert.True(watch.Fights > 10);
        Assert.Equal([0, 1, 2, 3], once.Select(d => d.Marks).Distinct().Order());

        // And the same is answered the same, in whatever order he is told of them.
        Assert.Equal(once, Scripted(turned: false, out _));
        Assert.Equal(once, Scripted(turned: true, out _));
    }

    // Every third turn is left out: nothing comes sooner for that.
    [Fact]
    public void TurnsThatAreLeftOutChangeNoTime()
    {
        var watch = new Fought(AllRound, OnTheWay) { LeavesOut = true };
        List<(uint Turn, OpponentDoes Does)> all = [];
        while (watch.Turn < Start + 400)
        {
            all.Add((watch.Turn - Start, watch.Next(watch.Off(-1_600))));
        }

        // Warned from turn 0, 30 turns; the 29th is left out and so is the 32nd.
        var presses = all.Where(a => a.Does.Presses is not null).ToList();
        Assert.Equal((30u, Quick), (presses[0].Turn, presses[0].Does.Presses));
        foreach (var (press, next) in presses.Zip(presses.Skip(1)))
        {
            var (least, most) = press.Does.Presses == Heavy ? (44u, 46u) : next.Does.Presses == Heavy ? (38u, 42u) : (32u, 34u);
            Assert.InRange(next.Turn - press.Turn, least, most);
        }

        Assert.Equal(3, presses.Count(p => p.Does.Presses == Heavy));
    }

    private static readonly OpponentFigures AllRound = Ours with { SeesDegrees = 360 };

    // He has let go: he looks that way for a while, and then he walks his round, forward.
    private static void GoesBackToTheRound(Fought watch)
    {
        var goes = watch.Go(200, _ => []);
        Assert.All(goes, d => Assert.Equal((0, false, null), (d.Marks, d.Back, d.Presses)));
        Assert.All(goes[..30], d => Assert.Equal((OpponentGoes.Stands, goes[0].HeadingCentiDegrees), (d.Goes, d.HeadingCentiDegrees)));
        Assert.Contains(goes[30..], d => d.Goes == OpponentGoes.Strolls);
        Assert.DoesNotContain(goes, d => d.Goes == OpponentGoes.Jogs);
    }

    // He has marked one 14 m off, who had a lock on him: the warning was over at once, and the next turn is the first in which he can press.
    private static Fought InAFight(int @lock, RoundSpot? spot = null, OpponentFigures? figures = null)
    {
        var watch = new Fought(figures ?? AllRound, spot ?? OnTheWay) { Lock = 0 };
        var it = Other(0, 0) with { LocksHim = true };
        Assert.Equal((OpponentGoes.Stands, He), (watch.Next(it) is var first ? first.Goes : default, first.Marks));
        Assert.Equal((OpponentGoes.Strolls, He), (watch.Next(it) is var then ? then.Goes : default, then.Marks));
        watch.Lock = @lock;
        return watch;
    }

    private static List<int> Presses(List<OpponentDoes> goes, FightAbility ability) => [.. Enumerable.Range(0, goes.Count).Where(i => goes[i].Presses == ability)];

    private static List<OpponentDoes> Scripted(bool turned, out Fought watch)
    {
        var he = watch = new Fought(Ours, default);
        return he.Go(10_000, i =>
        {
            he.LeavesOut = i / 500 % 3 == 1;
            he.RefusesPresses = i / 130 % 7 == 3;
            he.RefusesMarks = i / 90 % 11 == 5;
            he.Lock = Math.Min(100, i * 3 % 260);
            var isDown = i % 1_700 > 1_640;
            if (he.Self.IsDown && !isDown)
            {
                he.StandAt(default);
            }

            he.Self = he.Self with { IsDown = isDown, OnlyWalks = i / 70 % 5 == 2 };
            OpponentOther[] all =
            [
                Other(-4_000 + (i * 7 % 8_000), 700, Pace.Walk) with { Id = 1, GoesFromHim = i / 60 % 4 == 1, LocksHim = i / 200 % 3 == 0, HasFired = i % 37 == 0 },
                Other(900, 3_000 - (i * 11 % 6_000), Pace.Run) with { Id = 2, IsSeen = i / 40 % 3 != 0, TakesAimAtHim = i / 25 % 9 == 0, IsDown = i / 300 % 5 == 1 },
                Other(-1_900 + (i % 400), -900, Pace.Creep) with { Id = 3, IsDown = i / 300 % 2 == 1, IsSeen = i / 150 % 4 != 3 },
            ];
            he.HitBy = i % 211 == 0 ? (i % 3) + 1 : 0;
            return turned ? [.. all.Reverse()] : all;
        });
    }

    private static OpponentOther Other(int xCm, int zCm, Pace pace = Pace.Still) => new(
        He, IsSeen: true, Round.MiddleXCm + xCm, Round.MiddleZCm + zCm, pace, GoesFromHim: false, IsDown: false, LocksHim: false, TakesAimAtHim: false);

    // Heading h faces (sin h, -cos h).
    private static int Way(int dxCm, int dzCm)
    {
        var way = (int)Math.Round(Math.Atan2(dxCm, -(double)dzCm) * 18_000 / Math.PI);
        return way == -18_000 ? 18_000 : way;
    }

    private readonly record struct Told(int HitBy = 0, bool IsHit = false);

    private sealed class Fought
    {
        public Fought(OpponentFigures figures, RoundSpot spot, int? headingCentiDegrees = null)
        {
            this.figures = figures;
            StandAt(spot);
            Self = Self with { HeadingCentiDegrees = headingCentiDegrees ?? AlongTheRound(back: false) };
        }

        public Fought()
            : this(AllRound, OnTheWay)
        {
        }

        private readonly OpponentFigures figures;

        public uint Turn { get; private set; } = Start;

        public OpponentSelf Self { get; set; }

        public OpponentMemory Memory { get; private set; } = OpponentMemory.Begins(Start);

        // His lock on whomever he has marked by the rules.
        public int Lock { get; set; } = 100;

        public int PauseTurns { get; init; } = 12;

        public bool RefusesMarks { get; set; }

        public bool RefusesPresses { get; set; }

        // The aim is lost before the turn that is asked next.
        public bool LosesAim { get; set; }

        // The third of every three turns does not come.
        public bool LeavesOut { get; set; }

        public int HitBy { get; set; }

        public FightAbility? PressedLast { get; private set; }

        // How many fights he has begun.
        public int Fights { get; private set; }

        public List<RoundSpot> Went { get; } = [];

        // In how many turns that have been asked the rules have had his mark, without a break.
        public int HasBeenMarkedFor { get; private set; }

        public RoundSpot Spot => RoundWalk.Nearest(Round, Self.XCm, Self.ZCm);

        public int WayTo(OpponentOther it) => Way(it.XCm - Self.XCm, it.ZCm - Self.ZCm);

        // Somebody so far from where he is now.
        public OpponentOther Off(int dxCm, int dzCm = 0) => Other(Self.XCm - Round.MiddleXCm + dxCm, Self.ZCm - Round.MiddleZCm + dzCm);

        // Somebody so far from where he is now, towards the car.
        public OpponentOther Inward(int cm)
        {
            var (dx, dz) = (Round.MiddleXCm - Self.XCm, Round.MiddleZCm - Self.ZCm);
            var away = Math.Sqrt(((double)dx * dx) + ((double)dz * dz));
            return Off((int)(dx * cm / away), (int)(dz * cm / away));
        }

        // The way from where he is to the next corner.
        public int AlongTheRound(bool back)
        {
            var spot = Spot;
            var leg = back && spot.CmAlong == 0 ? (spot.Leg + 7) % 8 : spot.Leg;
            var (from, to) = (Round.Corners[leg], Round.Corners[(leg + 1) % 8]);
            return back ? Way(from.XCm - to.XCm, from.ZCm - to.ZCm) : Way(to.XCm - from.XCm, to.ZCm - from.ZCm);
        }

        public void StandAt(RoundSpot spot)
        {
            var (xCm, zCm) = RoundWalk.At(Round, spot);
            Self = Self with { XCm = xCm, ZCm = zCm };
        }

        public OpponentDoes Next(params OpponentOther[] others) => Next(new Told(HitBy, HitBy != 0), others);

        public OpponentDoes Next(Told told, params OpponentOther[] others)
        {
            if (LosesAim || Self.IsDown)
            {
                Self = Self with { AimsUntil = 0 };
            }

            Self = Self with { LockPercent = Self.Marked == 0 ? 0 : Lock };
            var sees = new OpponentSees(Turn, Self, told.IsHit, others, told.HitBy);
            var before = Memory;
            var (does, memory) = OpponentMind.Next(sees, before, Round, figures);
            Memory = memory;
            if (before.Marks == does.Marks)
            {
                (var again, Memory) = OpponentMind.Next(sees, memory, Round, figures);
                Assert.Equal((Turn, does with { Presses = null }), (Turn, again));
            }

            Fights += before.Fight is null && memory.Fight is not null ? 1 : 0;

            Assert.InRange(does.HeadingCentiDegrees, -17_999, 18_000);
            Assert.Equal(does.Marks, memory.Marks);
            if (does.Presses is { } pressed)
            {
                Assert.False(Self.IsDown);
                Assert.True(Self.Marked != 0 && Self.Marked == does.Marks);
                Assert.InRange(Self.LockPercent, pressed == Heavy ? 80 : 50, 100);
                Assert.True(Turn >= Self.ActsFrom && Turn > Self.AimsUntil && (pressed == Quick || Turn >= Self.HeavyFrom));
                Assert.Equal(pressed == Heavy ? OpponentGoes.Stands : OpponentGoes.Strolls, does.Goes);
            }

            Assert.False(does.Goes == OpponentGoes.Jogs && Self.OnlyWalks);
            Happens(does);
            Went.Add(Spot);
            PressedLast = does.Presses;
            Turn += LeavesOut && (Turn - Start) % 3 == 1 ? 2u : 1u;
            return does;
        }

        // So many turns do not come.
        public void Stalls(int turns) => Turn += (uint)turns;

        public List<OpponentDoes> Go(int turns, Func<int, OpponentOther[]> others) => [.. Enumerable.Range(0, turns).Select(i => Next(others(i)))];

        // What the cell makes of it.
        private void Happens(OpponentDoes does)
        {
            Self = Self with { HeadingCentiDegrees = does.HeadingCentiDegrees, Marked = RefusesMarks ? 0 : does.Marks };
            HasBeenMarkedFor = Self.Marked == 0 ? 0 : HasBeenMarkedFor + 1;
            if (Self.AimsUntil != 0 && Turn >= Self.AimsUntil)
            {
                Self = Self with { AimsUntil = 0 };
            }

            if (does.Goes != OpponentGoes.Stands)
            {
                StandAt(RoundWalk.Step(Round, Memory.Spot, does.Goes == OpponentGoes.Jogs ? 50 : 17, does.Back, stopsAtPosts: true));
            }

            if (does.Presses is not { } pressed || RefusesPresses)
            {
                return;
            }

            Self = pressed == Heavy
                ? Self with { AimsUntil = Turn + 12, ActsFrom = Turn + 12 + (uint)PauseTurns, HeavyFrom = Turn + 70 }
                : Self with { ActsFrom = Turn + (uint)PauseTurns };
        }
    }
}
