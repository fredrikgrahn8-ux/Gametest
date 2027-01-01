using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Places;

namespace Gametest.Logic.Tests.Fights.Opponent;

/// <summary>
/// The watch on the car's own round, by figures of the tests' own. Every place is said from the car's middle. The test plays the cell: he
/// goes 17 cm a turn, and faces at once where he wants to, but where a test says how fast his body turns. His warning lasts for as long as it
/// can here, so that it is never over and he never fights: how he does that is in <see cref="OpponentFightTests"/>.
/// </summary>
public class OpponentMindTests
{
    private const uint Start = 1_000;
    private const int He = 7;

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
        WarnsTurns = 36_000,
        WarnsAtLeastTurns = 36_000,
        WarnsUntilCm = 1,
        WaitsTurns = 20,
        StandsBeforeAimTurns = 6,
        HeavyEveryTurns = 120,
        LooksForTurns = 15,
        GivesUpTurns = 100,
        QuietTurns = 90,
    };

    private static readonly OpponentFigures AllRound = Ours with { SeesDegrees = 360 };

    // A corner that is no post, at (1 300, -1 900): from there he goes to the first post, towards +z. And a place on the first leg, where he goes so too.
    private static readonly RoundSpot Corner = new(7, 0);
    private static readonly RoundSpot OnTheWay = new(0, 500);

    [Fact]
    public void HeWalksTheRoundAndStandsAtEachPost()
    {
        var watch = new Watched(Ours);
        var stood = new List<(int Leg, int Turns)>();
        var walks = true;
        for (var i = 0; i < 3_000; i++)
        {
            var at = watch.Spot;
            var does = watch.Next();
            Assert.Equal(0, does.Marks);
            if (does.Goes == OpponentGoes.Strolls)
            {
                walks = true;
                var (from, to) = (Round.Corners[at.Leg], Round.Corners[(at.Leg + 1) % 8]);
                Assert.Equal(Way(to.XCm - from.XCm, to.ZCm - from.ZCm), does.HeadingCentiDegrees);
                continue;
            }

            Assert.True(RoundWalk.IsAtPost(Round, at));
            stood = walks ? [.. stood, (at.Leg, 1)] : [.. stood[..^1], (at.Leg, stood[^1].Turns + 1)];
            walks = false;
        }

        // The last may have been cut short.
        Assert.All(stood[..^1], s => Assert.Equal(50, s.Turns));
        Assert.Equal([0, 2, 4, 6, 0, 2, 4, 6, 0], stood.Select(s => s.Leg).Take(9));
    }

    [Fact]
    public void AtAPostHeLooksOutward()
    {
        for (var leg = 0; leg < 8; leg += 2)
        {
            var (xCm, zCm) = Round.Corners[leg];
            var does = new Watched(Ours, new(leg, 0), headingCentiDegrees: 4_321).Next();
            Assert.Equal(OpponentGoes.Stands, does.Goes);
            Assert.InRange(does.HeadingCentiDegrees - Way(xCm - Round.MiddleXCm, zCm - Round.MiddleZCm), -100, 100);
        }
    }

    // His place on the round is the nearest to where he is, and nothing that he remembers.
    [Fact]
    public void HeIsWhereTheRulesHaveHim()
    {
        var watch = new Watched(Ours, OnTheWay);
        watch.Self = watch.Self with { XCm = Round.MiddleXCm + 1_550, ZCm = Round.MiddleZCm + 100 };
        Assert.Equal(OpponentGoes.Stands, watch.Next().Goes);
        Assert.Equal(new RoundSpot(0, 0), watch.Memory.Spot);

        watch.Self = watch.Self with { XCm = Round.MiddleXCm - 1_300, ZCm = Round.MiddleZCm + 2_200 };
        Assert.Equal(OpponentGoes.Strolls, watch.Next().Goes);
        Assert.Equal(new RoundSpot(3, 0), watch.Memory.Spot);
    }

    [Fact]
    public void StepsBehindHimTurnHim() => TurnsAtStepsBehind(Pace.Walk);

    [Fact]
    public void TheCalmWalkBehindHimTurnsHimToo() => TurnsAtStepsBehind(Pace.Stroll);

    [Fact]
    public void ARunBehindHimTurnsHimToo() => TurnsAtStepsBehind(Pace.Run);

    [Fact]
    public void ACreepBehindHimDoesNot()
    {
        foreach (var isSeen in new[] { true, false })
        {
            foreach (var pace in new[] { Pace.Creep, Pace.Still })
            {
                var watch = new Watched(Ours, OnTheWay);
                var goes = watch.Go(60, _ => [Other(1_500, -5_500, pace) with { IsSeen = isSeen }]);
                Assert.All(goes, d => Assert.Equal(OpponentGoes.Strolls, d.Goes));
            }
        }

        // Ten metres and no more, though he has his back to it; a point ten metres off in the direction of a sound is not ten metres off.
        var (xCm, zCm) = OnTheRound(Corner);
        Assert.Equal(OpponentGoes.Strolls, new Watched(Ours, Corner).Next(Other(xCm, zCm - 1_001, Pace.Creep)).Goes);
        Assert.Equal(OpponentGoes.Strolls, new Watched(Ours, Corner).Next(Other(xCm, zCm - 1_000, Pace.Creep) with { IsSeen = false }).Goes);
        foreach (var awayCm in new[] { 1_000, 900 })
        {
            var does = new Watched(Ours, Corner).Next(Other(xCm, zCm - awayCm, Pace.Creep));
            Assert.Equal((OpponentGoes.Stands, 0), (does.Goes, does.HeadingCentiDegrees));
        }
    }

    // Half of what he sees is to each side: a right angle here, over the turn from 180 to -180 too.
    [Fact]
    public void HeSeesAsFarToTheSideAsTheFigureSays()
    {
        Assert.Equal(He, Facing(0, -700, -1_900));
        Assert.Equal(0, Facing(0, -700, -1_899));
        Assert.Equal(He, Facing(17_000, 953, 70)); // it is at -170
        Assert.Equal(He, Facing(-17_000, 1_647, 70)); // it is at 170

        static int Facing(int headingCentiDegrees, int xCm, int zCm) => new Watched(Ours, Corner, headingCentiDegrees).Next(Other(xCm, zCm)).Marks;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void HeLooksAgainOnlyAfterAWhile(bool isSeen)
    {
        var watch = new Watched(Ours, OnTheWay);
        var looks = new List<int>();
        for (var i = 0; i < 250; i++)
        {
            var it = Behind(watch, isSeen);
            var does = watch.Next(it);
            if (Math.Abs(does.HeadingCentiDegrees - watch.WayTo(it)) <= 1)
            {
                Assert.Equal(OpponentGoes.Stands, does.Goes);
                looks.Add(i);
            }
        }

        Assert.Equal([.. Enumerable.Range(0, 30), .. Enumerable.Range(100, 30), .. Enumerable.Range(200, 30)], looks);

        // It goes on jogging where it is, or ten metres off in that direction is all that is told.
        static OpponentOther Behind(Watched watch, bool isSeen)
        {
            var it = Other(1_500, -5_500, Pace.Walk);
            var way = watch.WayTo(it) * Math.PI / 18_000;
            return isSeen ? it : it with { IsSeen = false, XCm = watch.Self.XCm + (int)Math.Round(1_000 * Math.Sin(way)), ZCm = watch.Self.ZCm - (int)Math.Round(1_000 * Math.Cos(way)) };
        }
    }

    [Fact]
    public void WhoStandsOutsideInViewIsLookedAtOnce()
    {
        var watch = new Watched(AllRound, OnTheWay);
        var it = Other(5_900, 600);
        var goes = watch.Go(1_000, _ => [it]);
        Assert.All(goes[..30], d => Assert.Equal((OpponentGoes.Stands, 0), (d.Goes, d.Marks)));
        Assert.Equal(new Watched(AllRound, OnTheWay).Go(970, _ => []), goes[30..]);
    }

    // One who has been out of his sight is looked at anew after as long as the figure says, and not a turn before.
    [Fact]
    public void WhoComesBackIntoViewIsLookedAtAnew()
    {
        Assert.Equal(OpponentGoes.Strolls, After(99).Goes);
        Assert.Equal(OpponentGoes.Stands, After(100).Goes);

        static OpponentDoes After(int turns)
        {
            var watch = new Watched(AllRound, OnTheWay);
            var it = Other(5_900, 600);
            watch.Go(31, _ => [it]);
            watch.Go(turns - 1, _ => []);
            return watch.Next(it);
        }
    }

    // He looks where it is, and not where it was.
    [Fact]
    public void HisLookFollowsTheOneHeLooksAt()
    {
        var watch = new Watched(AllRound, OnTheWay);
        for (var i = 0; i < 20; i++)
        {
            var it = Other(5_900, 600 + (i * 50), Pace.Walk);
            var way = watch.WayTo(it);
            Assert.Equal(way, watch.Next(it).HeadingCentiDegrees);
        }

        var was = watch.Self.HeadingCentiDegrees;
        Assert.All(watch.Go(10, _ => []), d => Assert.Equal((OpponentGoes.Stands, was), (d.Goes, d.HeadingCentiDegrees)));
        Assert.Equal(OpponentGoes.Strolls, watch.Next().Goes);
    }

    // Two windows go in together: he looks at the nearer for the whole of its time, and then at the other.
    [Theory]
    [InlineData(Pace.Still)]
    [InlineData(Pace.Walk)]
    public void OfTwoAtOnceEachIsLookedAt(Pace pace)
    {
        var watch = new Watched(AllRound, OnTheWay);
        var (far, near) = (Other(1_500, -5_900, pace) with { Id = 3 }, Other(5_900, 600, pace));
        var goes = watch.Go(190, _ => [far, near]);
        Assert.All(goes[..30], d => Assert.Equal((OpponentGoes.Stands, goes[0].HeadingCentiDegrees), (d.Goes, d.HeadingCentiDegrees)));
        Assert.InRange(goes[0].HeadingCentiDegrees, 8_900, 9_100);
        Assert.All(goes[30..60], d => Assert.Equal((OpponentGoes.Stands, goes[30].HeadingCentiDegrees), (d.Goes, d.HeadingCentiDegrees)));
        Assert.InRange(goes[30].HeadingCentiDegrees, 0, 200);
        Assert.All(goes[60..], d => Assert.Equal(OpponentGoes.Strolls, d.Goes));
    }

    // The same turn over again is not the next: the other still waits, and he does not look from one to the other.
    [Fact]
    public void OfTwoAtOnceHeKeepsToTheFirstWhenTheTurnComesTwice()
    {
        var watch = new Watched(AllRound, OnTheWay);
        OpponentOther[] both = [Other(1_500, -5_900) with { Id = 3 }, Other(5_900, 600)];
        var once = watch.Next(both);
        watch.Turn--;
        Assert.Equal(once, watch.Next(both));
        Assert.Equal(once, watch.Next(both));
    }

    // Of a sound he has no distance: whom he sees comes first, and of two sounds the lower number, in whichever order he is told of them.
    [Fact]
    public void WhomHeSeesComesBeforeWhomHeOnlyHears()
    {
        var (sound, another, seen) = (Other(1_400, -400, Pace.Walk) with { Id = 2, IsSeen = false }, Other(400, 600, Pace.Walk) with { Id = 4, IsSeen = false }, Other(5_900, 600) with { Id = 9 });
        Assert.Equal(LooksAt(seen), LooksAt(sound, another, seen));
        Assert.Equal(LooksAt(sound), LooksAt(sound, another));
        Assert.Equal(LooksAt(sound), LooksAt(another, sound));
        Assert.NotEqual(LooksAt(sound), LooksAt(another));

        static int LooksAt(params OpponentOther[] others) => new Watched(AllRound, OnTheWay).Next(others).HeadingCentiDegrees;
    }

    // A body turns 30 degrees a turn, and one who stands outside comes into view on the way to the steps. The steps are what he turned for:
    // he comes to face them and looks for the whole time, and then at the other, also when that one is out of his view again by then.
    [Theory]
    [InlineData(180)]
    [InlineData(120)]
    public void WhoComesIntoViewOnTheWayDoesNotTakeTheLook(int seesDegrees)
    {
        var watch = new Watched(Ours with { SeesDegrees = seesDegrees }, OnTheWay) { TurnsAtMost = 3_000 };
        var (steps, stands) = (Other(1_500, -5_500, Pace.Walk), Other(-3_594, -284) with { Id = 3 });
        Assert.Equal(OpponentGoes.Strolls, new Watched(Ours, OnTheWay).Next(stands).Goes); // he has his back to it
        LooksInTurn(watch, 30, _ => [steps, stands], steps, stands);
    }

    // The two at once: first the one he sees, and the steps are not forgotten.
    [Fact]
    public void ABodyThatTurnsLooksAtTwoAtOnceOneAfterTheOther()
    {
        var watch = new Watched(Ours, OnTheWay) { TurnsAtMost = 3_000 };
        var (steps, stands) = (Other(1_500, -5_500, Pace.Walk), Other(1_300, 6_000) with { Id = 3 });
        LooksInTurn(watch, 30, _ => [steps, stands], stands, steps);
    }

    // Whoever is noticed while he looks at somebody else waits for the end of it, the first noticed first, however near the later one is, and also
    // when nothing has been noticed of that one since.
    [Fact]
    public void WhoIsNoticedDuringALookIsLookedAtAfterIt()
    {
        var watch = new Watched(Ours with { LooksTurns = 60 }, OnTheWay);
        var (first, early, late) = (Other(1_300, 6_000), Other(1_500, -5_500, Pace.Walk) with { Id = 9 }, Other(4_000, -2_000, Pace.Walk) with { Id = 2 });
        LooksInTurn(watch, 60, i => i is 5 or 20 ? [first, early] : i is 10 or 30 ? [late, first] : [first], first, early, late);
    }

    // But for no longer than he remembers anybody: here 110 turns have gone when it would be the last one's turn, and he remembers for 100.
    [Fact]
    public void WhoWaitsLongerThanHeRemembersIsForgotten()
    {
        var watch = new Watched(Ours with { LooksTurns = 60 }, OnTheWay);
        var (first, early, late) = (Other(1_300, 6_000), Other(1_500, -5_500, Pace.Walk) with { Id = 9 }, Other(4_000, -2_000, Pace.Walk) with { Id = 2 });
        LooksInTurn(watch, 60, i => i is 5 or 20 ? [first, early] : i == 10 ? [late, first] : [first], first, early);
        Assert.DoesNotContain(watch.Memory.Knows, k => k.Id == late.Id);
    }

    // Whoever he has looked at and then not noticed for as long as he remembers anybody is somebody new, also when it is there again in that very turn.
    [Theory]
    [InlineData(99, false)]
    [InlineData(100, true)]
    public void WhoHasBeenGoneForAsLongIsLookedAtAsNew(int goneFor, bool isLookedAt)
    {
        var watch = new Watched(AllRound, OnTheWay);
        var it = Other(5_900, 600);
        watch.Go(40, _ => [it]);
        watch.Go(goneFor - 1, _ => []);
        var turn = watch.Turn;
        watch.Next(it);
        Assert.Equal(isLookedAt, watch.Memory.LooksSince == turn);
    }

    // So does one whom he has looked at, and hears when it is time again.
    [Fact]
    public void WhoIsHeardAgainDuringALookIsLookedAtAfterIt()
    {
        var watch = new Watched(Ours, OnTheWay);
        var (steps, seen) = (Other(1_500, -5_500, Pace.Walk), Other(1_300, 6_000) with { Id = 3 });
        watch.Go(90, _ => [steps]);
        LooksInTurn(watch, 30, i => i is < 9 or > 15 ? [seen] : [seen, steps], seen, steps);
    }

    // He stands at a post until a turn that is settled when he comes there: what he looks at meanwhile is in that time.
    [Fact]
    public void ALookAtAPostDoesNotKeepHimThereLonger()
    {
        var watch = new Watched(Ours);
        var goes = watch.Go(60, i => i < 10 ? [] : [Other(-4_500, 100, Pace.Walk)]);
        Assert.Equal(Way(-1, 0), goes[10].HeadingCentiDegrees);
        Assert.NotEqual(Way(-1, 0), goes[40].HeadingCentiDegrees);
        Assert.Equal(50, goes.FindIndex(d => d.Goes == OpponentGoes.Strolls));
    }

    [Fact]
    public void WithinFortyMetresHeMarksWhomHeSees()
    {
        // 29 m and 30 before him, and inside; 31 are too many, and so is a centimetre outside.
        foreach (var zCm in new[] { 1_000, 1_100 })
        {
            var does = new Watched(Ours, Corner, headingCentiDegrees: 18_000).Next(Other(1_300, zCm));
            Assert.Equal(new(OpponentGoes.Stands, Back: false, 18_000, He), does);
        }

        Assert.Equal(0, First(1_300, 1_101));
        Assert.Equal(0, First(1_300, 1_200));
        Assert.Equal(He, First(2_500, 0));
        Assert.Equal(0, First(2_501, 0));

        // On the move, and in the middle of a look.
        var watch = new Watched(Ours, Corner);
        Assert.Equal(0, watch.Next(Other(1_300, 1_200)).Marks);
        Assert.Equal(He, watch.Next(Other(1_300, 1_000)).Marks);

        static int First(int xCm, int zCm) => new Watched(Ours, Corner).Next(Other(xCm, zCm)).Marks;
    }

    [Fact]
    public void WhomHeOnlyHearsHeDoesNotMark()
    {
        foreach (var pace in Enum.GetValues<Pace>())
        {
            foreach (var zCm in new[] { -1_800, -900, 1_000 })
            {
                var watch = new Watched(AllRound, Corner);
                Assert.All(watch.Go(200, _ => [Other(1_300, zCm, pace) with { IsSeen = false }]), d => Assert.Equal(0, d.Marks));
            }
        }

        // Nor one that could be seen, had he not his back to it.
        Assert.Equal(0, new Watched(Ours, Corner, headingCentiDegrees: 0).Next(Other(1_300, 1_000, Pace.Walk)).Marks);
    }

    [Fact]
    public void HeLetsGoWhenOneLeaves()
    {
        // 32 m off and 33 he keeps it; 34 not, nor a centimetre over 33.
        Assert.Equal((He, He), (Then(200, 1_103), Then(1_300, 1_400)));
        Assert.Equal((0, 0), (Then(200, 1_317), Then(1_300, 1_401)));

        // Two metres outside and no more.
        Assert.Equal((He, 0), (Then(2_700, 0), Then(2_701, 0)));

        static int Then(int xCm, int zCm)
        {
            var watch = new Watched(Ours, Corner);
            Assert.Equal(He, watch.Next(Other(1_300, 1_000)).Marks);
            return watch.Next(Other(xCm, zCm)).Marks;
        }
    }

    [Fact]
    public void WhomHeLetsGoOfHeLooksAfter()
    {
        var watch = new Watched(Ours, Corner);
        Assert.All(watch.Go(200, _ => [Other(2_000, 0)]), d => Assert.Equal((OpponentGoes.Stands, He), (d.Goes, d.Marks)));

        // It stands where he would neither mark it nor let it go: it is let go of once.
        var goes = watch.Go(100, i => [i == 0 ? Other(2_800, 0) : Other(2_600, 0)]);
        Assert.All(goes[..30], d => Assert.Equal((OpponentGoes.Stands, 0), (d.Goes, d.Marks)));
        Assert.Equal((Way(1_500, 1_900), Way(1_300, 1_900)), (goes[0].HeadingCentiDegrees, goes[1].HeadingCentiDegrees));
        Assert.All(goes[30..], d => Assert.Equal((OpponentGoes.Strolls, 0), (d.Goes, d.Marks)));
    }

    [Fact]
    public void WhoStandsAtTheStartIsLeftAlone()
    {
        var watch = new Watched(AllRound);
        var it = Other(368, 2_575); // 26 m from the middle, and 27 from him at his first post
        Assert.All(watch.Go(1_000, _ => [it]), d => Assert.Equal(0, d.Marks));
    }

    [Fact]
    public void ABlinkDoesNotLowerTheWeapon()
    {
        // Gone, or heard and no more.
        foreach (var unseen in new OpponentOther[][] { [], [Other(1_300, -900, Pace.Walk) with { IsSeen = false }] })
        {
            var watch = new Watched(Ours, Corner);
            watch.Go(5, _ => [Other(1_300, 1_000)]);
            Assert.All(watch.Go(OpponentMind.UnseenTurns - 1, _ => unseen), d => Assert.Equal((OpponentGoes.Stands, 18_000, He), (d.Goes, d.HeadingCentiDegrees, d.Marks)));

            // A moment's sight, and it begins over.
            Assert.Equal(He, watch.Next(Other(1_300, 1_000)).Marks);
            Assert.All(watch.Go(19, _ => unseen), d => Assert.Equal(He, d.Marks));
            var goes = watch.Go(31, _ => unseen);
            Assert.All(goes[..30], d => Assert.Equal((OpponentGoes.Stands, 18_000, 0), (d.Goes, d.HeadingCentiDegrees, d.Marks)));
            Assert.Equal(OpponentGoes.Strolls, goes[30].Goes);
        }
    }

    [Fact]
    public void HeKeepsToTheOneHeHasMarked()
    {
        var (first, second) = (Other(1_300, 0), Other(1_300, -1_400) with { Id = 3 });
        var watch = new Watched(Ours, Corner);
        Assert.Equal(He, watch.Next(first).Marks);
        Assert.All(watch.Go(100, _ => [second, first]), d => Assert.Equal((He, 18_000), (d.Marks, d.HeadingCentiDegrees)));
        Assert.Equal([0, 3, 3], watch.Go(3, _ => [second, Other(1_300, 6_000)]).Select(d => d.Marks));
    }

    [Fact]
    public void OfSeveralHeMarksTheNearest()
    {
        var (far, near, asNear) = (Other(1_300, 0) with { Id = 2 }, Other(1_300, -400) with { Id = 9 }, Other(100, -1_000) with { Id = 4 });
        Assert.Equal(9, new Watched(Ours, Corner).Next(far, near).Marks);
        Assert.Equal(9, new Watched(Ours, Corner).Next(near, far).Marks);

        // As near: 12 along one side and 9 along the other are 15. The lowest number, in whichever order.
        Assert.Equal(4, new Watched(Ours, Corner).Next(near, asNear, far).Marks);
        Assert.Equal(4, new Watched(Ours, Corner).Next(asNear, near, far).Marks);
    }

    [Fact]
    public void HeDoesNotMarkOneWhoLiesThere()
    {
        var lies = Other(1_300, 1_000) with { IsDown = true };
        Assert.All(new Watched(AllRound, Corner).Go(300, _ => [lies]), d => Assert.Equal(0, d.Marks));

        // The rules let go of one who falls (FightTurn), and so does he.
        var watch = new Watched(Ours, Corner);
        Assert.Equal(He, watch.Next(Other(1_300, 1_000)).Marks);
        Assert.Equal(0, watch.Next(lies).Marks);
    }

    [Fact]
    public void WhoIsDownDoesNothing()
    {
        var watch = new Watched(Ours, Corner);
        var it = Other(1_300, 1_000);
        Assert.Equal(He, watch.Next(it).Marks);
        watch.Self = watch.Self with { IsDown = true, HeadingCentiDegrees = 1_234 };
        Assert.All(watch.Go(60, _ => [it, Other(1_300, -5_500, Pace.Run) with { Id = 3 }]), d => Assert.Equal(new(OpponentGoes.Stands, Back: false, 1_234, 0), d));

        // Up again at his first post he begins anew: a whole while there, and nobody whom he remembers.
        watch.Self = watch.Self with { IsDown = false, XCm = Round.Corners[0].XCm, ZCm = Round.Corners[0].ZCm };
        Assert.Equal(new Watched(Ours).Go(400, _ => [])[1..], watch.Go(399, _ => []));
    }

    [Fact]
    public void TheSameIsAnsweredTheSame()
    {
        var once = Scripted(turned: false);
        Assert.Equal(once, Scripted(turned: false));

        // And in whatever order he is told of them.
        Assert.Equal(once, Scripted(turned: true));

        // There is something of everything in it.
        Assert.Contains(once, d => d is { Goes: OpponentGoes.Strolls });
        Assert.Contains(once, d => d is { Goes: OpponentGoes.Stands, Marks: 0 });
        Assert.Equal([0, 1, 2, 3], once.Select(d => d.Marks).Distinct().Order());
    }

    [Fact]
    public void ATurnTwiceOrLeftOutChangesNoTime()
    {
        // Every third turn left out, and every turn there is asked twice.
        uint[] turns = [.. Enumerable.Range(0, 200).Where(i => i % 3 != 2).SelectMany(i => new[] { Start + (uint)i, Start + (uint)i })];

        // He has stood 50 turns, looked for 30 and looks again after 100, at one who is behind him at the post.
        Assert.Equal(51u, FirstOf(new Watched(Ours), null, d => d.Goes == OpponentGoes.Strolls)); // the 50th is left out
        var steps = Other(1_500, -5_500, Pace.Walk);
        Assert.Equal(30u, FirstOf(new Watched(Ours, OnTheWay), steps, d => d.Goes == OpponentGoes.Strolls));
        var stands = 0;
        Assert.Equal(100u, FirstOf(new Watched(Ours, OnTheWay), steps, d => (stands += d.Goes == OpponentGoes.Strolls ? 1 : 0) > 0 && d.Goes == OpponentGoes.Stands));

        // And he has not seen it for 20.
        var watch = new Watched(Ours, Corner);
        Assert.Equal(He, watch.Next(Other(1_300, 1_000)).Marks);
        Assert.Equal(21u, FirstOf(watch, null, d => d.Marks == 0, from: 1));

        uint FirstOf(Watched watch, OpponentOther? other, Func<OpponentDoes, bool> it, uint from = 0)
        {
            foreach (var turn in turns.Where(t => t >= Start + from))
            {
                watch.Turn = turn;
                if (it(other is { } one ? watch.Next(one) : watch.Next()))
                {
                    return turn - Start;
                }
            }

            return 0;
        }
    }

    // Watched asks it of every turn in all of the above. Here he is hit, he is not told by whom, and has a full lock too.
    [Fact]
    public void WhileHeWarnsHeNeverPresses()
    {
        var watch = new Watched(Ours, Corner) { IsHit = true };
        watch.Self = watch.Self with { LockPercent = 100 };
        var goes = watch.Go(300, _ => [Other(1_300, 1_000) with { HasFired = true }]);
        Assert.All(goes, d => Assert.Equal((OpponentGoes.Stands, He, null), (d.Goes, d.Marks, d.Presses)));
        Assert.All(Scripted(turned: false), d => Assert.Null(d.Presses));
    }

    // He is behind the one who walks the first leg, 60 m off. The look is as long as the figure says, at it, and then the round goes on.
    private static void TurnsAtStepsBehind(Pace pace)
    {
        var watch = new Watched(Ours, OnTheWay);
        var it = Other(1_500, -5_500, pace);
        Assert.Equal(OpponentGoes.Strolls, watch.Next().Goes);
        var (from, way) = (watch.Spot, watch.WayTo(it));
        Assert.InRange(way, 0, 200);
        Assert.All(watch.Go(30, _ => [it]), d => Assert.Equal(new(OpponentGoes.Stands, Back: false, way, 0), d));
        Assert.Equal(from, watch.Spot);
        Assert.Equal(new Watched(Ours, from).Go(60, _ => []), watch.Go(60, _ => [it]));
    }

    // He looks at each for so many turns, body and all, and goes on.
    private static void LooksInTurn(Watched watch, int turns, Func<int, OpponentOther[]> told, params OpponentOther[] looksAt)
    {
        var i = 0;
        foreach (var it in looksAt)
        {
            var way = watch.WayTo(it);
            for (var n = 0; n < turns; n++)
            {
                var does = watch.Next(told(i++));
                Assert.Equal((it.Id, n, OpponentGoes.Stands, way, 0), (it.Id, n, does.Goes, does.HeadingCentiDegrees, does.Marks));
                Assert.True(n < 6 || watch.Self.HeadingCentiDegrees == way);
            }
        }

        Assert.Equal(OpponentGoes.Strolls, watch.Next(told(i)).Goes);
    }

    // Three who come and go for 2 000 turns, by whole numbers alone; the second is behind something now and then, and the third lies there for a while.
    private static List<OpponentDoes> Scripted(bool turned)
    {
        var watch = new Watched(Ours);
        return watch.Go(2_000, i =>
        {
            OpponentOther[] all =
            [
                Other(-6_000 + (i * 17 % 12_000), 700, Pace.Walk) with { Id = 1 },
                Other(900, 6_000 - (i * 23 % 12_000), Pace.Run) with { Id = 2, IsSeen = i / 40 % 3 != 0 },
                Other(-1_900 + (i % 400), -900, Pace.Creep) with { Id = 3, IsDown = i / 300 % 2 == 1 },
            ];
            return turned ? [.. all.Reverse()] : all;
        });
    }

    private static OpponentOther Other(int xCm, int zCm, Pace pace = Pace.Still) => new(
        He, IsSeen: true, Round.MiddleXCm + xCm, Round.MiddleZCm + zCm, pace, GoesFromHim: false, IsDown: false, LocksHim: false, TakesAimAtHim: false);

    private static (int XCm, int ZCm) OnTheRound(RoundSpot spot)
    {
        var (xCm, zCm) = RoundWalk.At(Round, spot);
        return (xCm - Round.MiddleXCm, zCm - Round.MiddleZCm);
    }

    // Heading h faces (sin h, -cos h).
    private static int Way(int dxCm, int dzCm)
    {
        var way = (int)Math.Round(Math.Atan2(dxCm, -(double)dzCm) * 18_000 / Math.PI);
        return way == -18_000 ? 18_000 : way;
    }

    private sealed class Watched
    {
        public Watched(OpponentFigures figures, RoundSpot spot = default, int? headingCentiDegrees = null)
        {
            this.figures = figures;
            var (xCm, zCm) = RoundWalk.At(Round, spot);
            var to = Round.Corners[(spot.Leg + 1) % 8];
            Self = new(xCm, zCm, headingCentiDegrees ?? Way(to.XCm - xCm, to.ZCm - zCm), IsDown: false, OnlyWalks: false, LockPercent: 0, Marked: 0);
        }

        private readonly OpponentFigures figures;

        public uint Turn { get; set; } = Start;

        public OpponentSelf Self { get; set; }

        public bool IsHit { get; init; }

        // How far his body turns in a turn, in hundredths of a degree.
        public int TurnsAtMost { get; init; } = 18_000;

        public OpponentMemory Memory { get; private set; } = OpponentMemory.Begins(Start);

        public RoundSpot Spot => RoundWalk.Nearest(Round, Self.XCm, Self.ZCm);

        public int WayTo(OpponentOther it) => Way(it.XCm - Self.XCm, it.ZCm - Self.ZCm);

        public OpponentDoes Next(params OpponentOther[] others)
        {
            var (does, memory) = OpponentMind.Next(new(Turn, Self, IsHit, others), Memory, Round, figures);
            Assert.Equal((false, null), (does.Back, does.Presses));
            Assert.NotEqual(OpponentGoes.Jogs, does.Goes);
            Assert.InRange(does.HeadingCentiDegrees, -17_999, 18_000);
            Memory = memory;
            Self = Self with { HeadingCentiDegrees = Turned(does.HeadingCentiDegrees), Marked = does.Marks };
            if (does.Goes == OpponentGoes.Strolls)
            {
                var (xCm, zCm) = RoundWalk.At(Round, RoundWalk.Step(Round, memory.Spot, 17, does.Back, stopsAtPosts: true));
                Self = Self with { XCm = xCm, ZCm = zCm };
            }

            Turn++;
            return does;
        }

        private int Turned(int to)
        {
            var way = (to - Self.HeadingCentiDegrees + 54_000) % 36_000 - 18_000;
            var heading = Self.HeadingCentiDegrees + Math.Clamp(way, -TurnsAtMost, TurnsAtMost);
            return heading > 18_000 ? heading - 36_000 : heading <= -18_000 ? heading + 36_000 : heading;
        }

        public List<OpponentDoes> Go(int turns, Func<int, OpponentOther[]> others) => [.. Enumerable.Range(0, turns).Select(i => Next(others(i)))];
    }
}
