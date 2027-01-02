using Gametest.Logic.Fights;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Places;

namespace Gametest.Logic.Tests.Fights.Opponent;

/// <summary>
/// The one who keeps watch when he gets behind something, on the car's own round, at its own things and spots and by figures of the tests' own.
/// Every place is said from the car's middle. The test plays the cell: it moves him by what he says, 17 cm a turn at the calm walk and 50 at the
/// jog, he faces at once where he wants to, and a press of his is taken as the rules take it. Each turn is asked twice, and he answers the same but for
/// the press; not the turn in which he marks somebody else than before.
/// </summary>
public partial class OpponentCoverTests
{
    internal const uint Start = 1_000;
    internal const int He = 7;
    internal const FightAbility Quick = FightAbility.ControlledBurst;
    internal const FightAbility Heavy = FightAbility.CoveringFire;

    internal static readonly WatchRound Round = TheCar.Watch;

    internal static readonly OpponentFigures Ours = new()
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
        Cover = new()
        {
            HurtPercent = 20,
            HurtOverTurns = 30,
            BeyondCm = 1_100,
            WithinCm = 1_000,
            LooksBeforeTurns = 4,
            StaysTurns = 60,
            DrivenOutTurns = 25,
            RestsTurns = 50,
            SitsTurns = 1_000,
        },
    };

    private static readonly OpponentFigures NoCover = Ours with { Cover = null };

    // On level ground.
    internal static readonly WatchCover Covers = new(TheCar.Spots, [.. TheCar.Place.Things.Select(t => t.Solid)], null, new(150, 75));

    // On the first leg, east of the middle, and the other in the yard: the crate in the east is between the two when he has got behind it.
    internal static readonly RoundSpot OnTheFirst = new(0, 800);
    internal static readonly OpponentOther InTheYard = Other(-300, 100);

    // North of E1, where its crate is not between.
    internal static readonly OpponentOther RoundIt = Other(1_370, 1_100);

    // From the east, the west and the north-east, by the thing that is nearest of those that cover him; and where the nearest is not the first in the list.
    [Theory]
    [InlineData(0, 800, -300, 100, 1_000, "E1")]
    [InlineData(3, 900, -4_800, 1_400, 1_000, "NW")]
    [InlineData(0, 850, 2_900, 950, 1_000, "B1")]
    [InlineData(7, 1_928, 3_800, 1_100, 1_500, "SE")]
    public void HurtHeGoesToTheNearestThatCovers(int leg, int cmAlong, int xCm, int zCm, int withinCm, string spot)
    {
        var it = Other(xCm, zCm);
        var watch = InAFight(new(leg, cmAlong), it, Ours with { Cover = Ours.Cover! with { WithinCm = withinCm } });
        Assert.Empty(Chosen(watch));
        watch.Next(Hit(20), it);
        Assert.Equal([spot], Chosen(watch));
        watch.Until(() => watch.IsAt(spot), it);
        Assert.Equal((OpponentGoes.Stands, He, watch.WayTo(it)), (watch.Next(it) is var does ? does.Goes : default, does.Marks, does.HeadingCentiDegrees));
        Assert.Contains(Covers.Of(it.XCm, it.ZCm, watch.Self.XCm, watch.Self.ZCm), new[] { Covered.Thin, Covered.Solid });
    }

    [Fact]
    public void HeLooksThereFirst()
    {
        var watch = InAFight(OnTheFirst, InTheYard, @lock: 100);
        foreach (var n in Enumerable.Range(0, 4))
        {
            var way = watch.WayTo(Place("E1"));
            var was = watch.Self;
            var does = watch.Next(n == 0 ? Hit(20) : default, InTheYard);
            Assert.Equal((n, OpponentGoes.Strolls, 0, null, null), (n, does.Goes, does.Marks, does.Presses, does.To));
            Assert.InRange(does.HeadingCentiDegrees, way - 100, way + 100);
            Assert.NotEqual((was.XCm, was.ZCm), (watch.Self.XCm, watch.Self.ZCm));
            Assert.True(CmFromTheRound((watch.Self.XCm, watch.Self.ZCm)) <= 5);
        }

        var goes = watch.Until(() => watch.IsAt("E1"), InTheYard);
        Assert.InRange(goes.Count, 10, 20);
        Assert.All(goes, d => Assert.Equal((OpponentGoes.Jogs, 0, null, Place("E1")), (d.Goes, d.Marks, d.Presses, d.To)));
        Assert.Equal((OpponentGoes.Stands, null), (watch.Next(InTheYard) is var there ? there.Goes : default, there.To));
    }

    // Put on another leg as he looks, from which there is no way to it, he means it no longer: back on the first one, unhurt, he does not run there.
    [Fact]
    public void WhatHeCannotReachFromWhereHeIsPutIsForgotten()
    {
        var watch = InAFight(OnTheFirst, InTheYard);
        watch.Next(Hit(20), InTheYard);
        Assert.Equal(("E1", null), (watch.Memory.Cover.Spot?.Name, watch.Memory.Cover.Leg));
        var closeBy = PutOn(new(2, 800), -600);
        watch.Go(6, closeBy);
        Assert.Equal((null, null, null), (watch.Memory.Cover.Spot, watch.Memory.Cover.LooksSince, watch.Memory.Cover.LeftIn));
        watch.Go(Ours.Cover!.HurtOverTurns, closeBy);
        PutOn(OnTheFirst, -600);
        for (var i = 0; i < 40; i++)
        {
            Assert.Equal((i, OpponentGoes.Strolls, null, He), (i, watch.Next(InTheYard) is var does ? does.Goes : default, does.To, does.Marks));
            Assert.Empty(Chosen(watch));
        }

        OpponentOther PutOn(RoundSpot spot, int dxCm)
        {
            watch.StandAt(RoundWalk.At(Round, spot));
            var it = watch.Off(dxCm);
            watch.Self = watch.Self with { HeadingCentiDegrees = watch.WayTo(it) };
            return it;
        }
    }

    [Fact]
    public void OnTheWayHeNeverPresses()
    {
        var watch = InAFight(OnTheFirst, InTheYard, @lock: 100);
        var fight = watch.Memory.Fight!.Since;
        watch.Next(Hit(20), InTheYard);
        var goes = watch.Until(() => watch.IsAt("E1"), () => Hit(5), () => [InTheYard]);
        Assert.All(goes, d => Assert.Equal((0, null), (d.Marks, d.Presses)));

        // There he has him marked at once, and fires in the next turn: it is the same fight, and there is no new warning.
        var does = watch.Next(InTheYard);
        Assert.Equal((OpponentGoes.Stands, He, null), (does.Goes, does.Marks, does.Presses));
        Assert.Equal((OpponentGoes.Stands, Quick), (watch.Next(InTheYard) is var then ? then.Goes : default, then.Presses));
        Assert.Equal(fight, watch.Memory.Fight!.Since);
    }

    [Fact]
    public void ALittleHurtIsNotEnough()
    {
        Assert.Empty(AfterHits((0, 10), (15, 9)));
        Assert.Equal(["E1"], AfterHits((0, 10), (29, 10)));
        Assert.Empty(AfterHits((0, 10), (31, 10)));
        Assert.Empty(AfterHits((0, 19)));
        Assert.Equal(["E1"], AfterHits((0, 7), (10, 7), (20, 6)));

        static List<string> AfterHits(params (int Turn, int Percent)[] hits)
        {
            var watch = InAFight(new(0, 300), InTheYard);
            for (var i = 0; i <= hits[^1].Turn; i++)
            {
                Assert.Empty(Chosen(watch));
                watch.Next(Hit(hits.FirstOrDefault(h => h.Turn == i && h.Percent > 0).Percent), InTheYard);
            }

            return Chosen(watch);
        }
    }

    [Fact]
    public void WithoutASuitAnyHitIsEnough()
    {
        var watch = InAFight(OnTheFirst, InTheYard);
        watch.Next(Hit(100), InTheYard);
        Assert.Equal(["E1"], Chosen(watch));
    }

    // Who is 10.8 m off.
    [Fact]
    public void CloseUpHeStaysAndFights() => NeverGoes(InAFight(OnTheFirst, Other(300, 900)), Other(300, 900));

    [Fact]
    public void FartherThanHisReachHeDoesNotGo()
    {
        var it = Other(2_900, 950);
        NeverGoes(InAFight(new(0, 850), it, Ours with { Cover = Ours.Cover! with { WithinCm = 500 } }), it, turns: 3);
    }

    // The crate would cover him, but is 7.3 m from the other.
    [Fact]
    public void NotToOneThatIsCloseToYou()
    {
        var it = Other(950, -500);
        Assert.Equal(Covered.Thin, CoversAt("E1", it));
        NeverGoes(InAFight(new(0, 850), it), it, turns: 12);
    }

    [Fact]
    public void WhatDoesNotCoverIsNoSpot()
    {
        var it = Other(1_380, -900);
        Assert.Equal((Covered.Open, Covered.Open), (CoversAt("E1", it), CoversAt("B1", it)));
        NeverGoes(InAFight(OnTheFirst, it), it, turns: 20);
    }

    // At the first post the crate in the east is between the two already.
    [Fact]
    public void AlreadyBehindSomethingHeDoesNotGo()
    {
        var watch = InAFight(new(0, 20), InTheYard);
        Assert.Equal(Covered.Thin, Covers.Of(InTheYard.XCm, InTheYard.ZCm, watch.Self.XCm, watch.Self.ZCm));
        watch.Next(Hit(20), InTheYard);
        Assert.Empty(Chosen(watch));
    }

    // Hurt as he stands for it, and hurt as he takes aim: he goes when the shot has gone, and not before.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HeDoesNotBreakOffHisLongBurst(bool aims)
    {
        var watch = InAFight(new(0, 300), InTheYard, @lock: 100);
        watch.Until(() => aims ? watch.Self.AimsUntil != 0 : watch.Memory.Fight!.StopsSince is not null, InTheYard);
        var goes = watch.Until(() => Chosen(watch).Count > 0, () => Hit(20), () => [InTheYard]);
        Assert.InRange(goes.Count, aims ? 12 : 17, aims ? 14 : 20);
        Assert.All(goes[..^1], d => Assert.Equal((OpponentGoes.Stands, He), (d.Goes, d.Marks)));
        Assert.Equal(aims ? 0 : 1, goes.Count(d => d.Presses == Heavy));
        Assert.Equal((OpponentGoes.Strolls, 0), (goes[^1].Goes, goes[^1].Marks));
        Assert.Equal(0u, watch.Self.AimsUntil);
    }

    // The other takes aim as he stands for it, and he stands no longer: hurt, he goes in that turn and not in the next one.
    [Fact]
    public void WhenHeNoLongerStandsForItHeGoesAtOnce()
    {
        var watch = InAFight(new(0, 300), InTheYard, @lock: 100);
        watch.Until(() => watch.Memory.Fight!.StopsSince is not null, InTheYard);
        Assert.Equal(OpponentGoes.Stands, watch.Next(Hit(20), InTheYard).Goes);
        Assert.Equal((OpponentGoes.Strolls, 0), (watch.Next(InTheYard with { TakesAimAtHim = true }) is var does ? does.Goes : default, does.Marks));
        Assert.Equal(["E1"], Chosen(watch));
    }

    // The turn that the shot was to go in has been left out: it goes in the first that comes, at the one he has marked.
    [Fact]
    public void NorOneThatIsLate()
    {
        var watch = InAFight(new(0, 300), InTheYard, @lock: 100);
        watch.Until(() => watch.Self.AimsUntil != 0, InTheYard);
        watch.Stalls(20);
        Assert.Equal(He, watch.Next(Hit(20), InTheYard).Marks);
        Assert.Empty(Chosen(watch));
        Assert.Equal(0, watch.Next(InTheYard).Marks);
        Assert.Equal(["E1"], Chosen(watch));
    }

    [Fact]
    public void AtASpotHeFiresTheSmallShotAlone()
    {
        var watch = AtE1(@lock: 100);
        var goes = watch.Go(60, InTheYard);
        Assert.All(goes, d => Assert.Equal((OpponentGoes.Stands, He, watch.WayTo(InTheYard), null), (d.Goes, d.Marks, d.HeadingCentiDegrees, d.To)));
        Assert.Equal([1, 33], Enumerable.Range(0, 60).Where(i => goes[i].Presses == Quick));
        Assert.DoesNotContain(goes, d => d.Presses == Heavy);
    }

    // From N2, five metres off his round, and the other on its far side.
    [Fact]
    public void HisTimeThereEnds()
    {
        var it = Other(400, 4_000);
        var watch = At("N2", new(1, 600), it);
        Assert.All(watch.Until(() => watch.Now > 60, () => Hit(1), () => [it]), d => Assert.Equal(OpponentGoes.Stands, d.Goes));

        watch = At("N2", new(1, 600), it);
        watch.Lock = 100;
        Assert.All(Enumerable.Range(0, 60), i => Assert.Equal((i, OpponentGoes.Stands), (i, watch.Next(Hit(i % 10 == 0 ? 1 : 0), it).Goes)));
        var goes = new List<OpponentDoes>();
        while (CmFromTheRound((watch.Self.XCm, watch.Self.ZCm)) > 5)
        {
            var (way, home) = (watch.WayTo(it), RoundWalk.At(Round, new(1, NearestOnTheSecond(watch))));
            var does = watch.Next(Hit(0), it);
            goes.Add(does);
            Assert.Equal((OpponentGoes.Strolls, He, way), (does.Goes, does.Marks, does.HeadingCentiDegrees));
            Assert.InRange(Away(does.To!.Value, home), 0, 2);
        }

        Assert.InRange(goes.Count, 28, 36);
        Assert.Contains(goes, d => d.Presses == Quick);
        Assert.DoesNotContain(goes, d => d.Presses == Heavy);

        // And then to and fro on the leg as before.
        Assert.All(Enumerable.Range(0, 40), _ => Assert.Null(watch.Next(Hit(0), it).To));

        static int NearestOnTheSecond(Played watch) => RoundWalk.Nearest(Round, watch.Self.XCm, watch.Self.ZCm) is { Leg: 1 } spot ? spot.CmAlong : throw new InvalidOperationException();
    }

    [Fact]
    public void WhoComesRoundDrivesHimOut()
    {
        Assert.Equal((Covered.Open, Covered.Thin), (CoversAt("E1", RoundIt), CoversAt("E1", InTheYard)));
        var watch = AtE1();
        Assert.All(watch.Go(9, RoundIt), d => Assert.Equal(OpponentGoes.Stands, d.Goes));
        Assert.All(watch.Go(9, InTheYard), d => Assert.Equal(OpponentGoes.Stands, d.Goes));
        Assert.All(watch.Go(10, RoundIt), d => Assert.Equal((OpponentGoes.Stands, He), (d.Goes, d.Marks)));
        Assert.Equal((OpponentGoes.Strolls, 0), (watch.Next(RoundIt) is var does ? does.Goes : default, does.Marks));
        Assert.NotNull(does.To);
    }

    // The one who drove him out stands where it stood, behind his back all the time, and hits him. Where his way turns he turns, and jogs when he has.
    [Theory]
    [InlineData(1_100, false)]
    [InlineData(1_100, true)]
    [InlineData(-900, false)]
    public void DrivenOutHeHasTheWeaponDownForAWhile(int zCm, bool isSlowed)
    {
        var (roundIt, back) = (Other(1_370, zCm), zCm > 0);
        var watch = AtE1(@lock: 100);
        watch.Go(10, roundIt);
        watch.Self = watch.Self with { OnlyWalks = isSlowed };
        var (fight, stood) = (watch.Memory.Fight!.Since, AwayFrom(watch, roundIt));
        var turnedRound = 0;
        for (var i = 0; i < 25; i++)
        {
            var was = watch.Self;
            var isOff = CmFromTheRound((was.XCm, was.ZCm)) > 5;
            var does = watch.Next(Hit(3), roundIt);
            Assert.Equal((i, 0, null, isOff), (i, does.Marks, does.Presses, does.To is not null));
            var turnsRound = Math.Abs(Turned(does.HeadingCentiDegrees - was.HeadingCentiDegrees)) > 4_500;
            Assert.Equal((i, isSlowed || turnsRound ? OpponentGoes.Strolls : OpponentGoes.Jogs), (i, does.Goes));
            turnedRound += turnsRound ? 1 : 0;
            Assert.InRange(Turned(does.HeadingCentiDegrees - Way(watch.Self.XCm - was.XCm, watch.Self.ZCm - was.ZCm)), -350, 350);
            Assert.InRange(Math.Abs(Turned(does.HeadingCentiDegrees - watch.WayTo(roundIt))), isOff ? 8_000 : 9_001, 18_000);
            Assert.Equal(back, does.Back);
        }

        Assert.InRange(turnedRound, 1, 2);
        Assert.True(AwayFrom(watch, roundIt) > stood + (isSlowed ? 250 : 900));
        Assert.False(watch.Memory.Fight!.Searches);

        // Then he turns to that one and goes on with the fight, with no new warning. His lock is not enough for the long burst yet.
        watch.Lock = 79;
        var way = watch.WayTo(roundIt);
        Assert.Equal((OpponentGoes.Strolls, He, way, back), (watch.Next(roundIt) is var then ? then.Goes : default, then.Marks, then.HeadingCentiDegrees, then.Back));
        Assert.Equal((fight, Quick), (watch.Memory.Fight!.Since, watch.Next(roundIt).Presses));
    }

    // The other runs past him to the other side as he runs, and is then on the way that he has chosen: he does not turn.
    [Fact]
    public void TheWayHeRunsIsChosenOnce()
    {
        var watch = AtE1();
        watch.Go(10, RoundIt);
        Assert.True(watch.Next(RoundIt).Back);
        Assert.All(watch.Go(24, Other(1_380, -900)), d => Assert.True(d.Back));
    }

    // It falls just after, and it is over: with the next one he fights from his round he does as with anybody.
    [Fact]
    public void WithTheFightTheTimeDrivenOutIsOver()
    {
        var watch = AtE1();
        watch.Go(10, RoundIt);
        Assert.Equal(0, watch.Next(RoundIt).Marks);
        Assert.NotNull(watch.Memory.Cover.DrivenOutIn);

        // He has his back to it: he sees it lie there when it is near.
        watch.Next(watch.Off(300) with { IsDown = true });
        Assert.Equal((null, null), (watch.Memory.Fight, watch.Memory.Cover.DrivenOutIn));
        var another = watch.Off(-1_500) with { Id = 8 };
        Assert.Equal(8, watch.Next(new Told(HitBy: 8), another).Marks);
        Assert.Equal(8, watch.Next(another).Marks);
    }

    // It has gone from him for two seconds and is far off as the crate comes to cover him no longer: he does not run from one who leaves. When it has
    // fired again he does, a second later.
    [Fact]
    public void WhoLeavesDoesNotDriveHimOut()
    {
        var watch = AtE1();
        var leaves = Other(-900, 100) with { GoesFromHim = true };
        watch.Go(25, leaves);
        Assert.NotNull(watch.Memory.Fight!.HoldsFireAt);
        var gone = Other(1_370, 2_400) with { GoesFromHim = true };
        Assert.Equal(Covered.Open, CoversAt("E1", gone));
        Assert.All(watch.Go(20, gone), d => Assert.Equal((OpponentGoes.Stands, He), (d.Goes, d.Marks)));
        Assert.All(watch.Go(10, gone with { HasFired = true }), d => Assert.Equal((OpponentGoes.Stands, He), (d.Goes, d.Marks)));
        Assert.Equal(0, watch.Next(gone with { HasFired = true }).Marks);
    }

    [Fact]
    public void WhoseTimeWasUpKeepsTheWeaponUp()
    {
        var watch = AtE1();
        var goes = watch.Go(100, InTheYard);
        Assert.All(goes, d => Assert.Equal(He, d.Marks));
        Assert.Equal(60, goes.FindIndex(d => d.Goes != OpponentGoes.Stands));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ThenHeStaysOutForAWhile(bool isDrivenOut)
    {
        var watch = AtE1();
        watch.Until(() => watch.Memory.Cover.LeftIn is not null, () => Hit(20), () => [isDrivenOut ? RoundIt : InTheYard]);
        var left = watch.Memory.Cover.LeftIn!.Value;

        // It is where it would have him go the whole time.
        watch.Until(() => Chosen(watch).Count > 0, () => Hit(20), () => [Other(-300, watch.At.ZCm > 0 ? 100 : -400)]);
        Assert.InRange(watch.Turn - 1, left + 50, left + 250);
    }

    // The other jogs to and fro between the yard and the far side of the crate, and fires: so there is soon something to get behind again, and it is the
    // rest alone that keeps him from it. He does go again when it is over.
    [Fact]
    public void HeDoesNotRunToAndFro()
    {
        var watch = InAFight(OnTheFirst, InTheYard, Ours with { Cover = Ours.Cover! with { WithinCm = 1_500 } }, @lock: 100);
        (int XCm, int ZCm)[] way = [(700, 1_200), (1_370, 1_200), (700, 1_200), (-300, 100)];
        var (at, next) = ((XCm: -300.0, ZCm: 100.0), 0);
        var (began, left) = (new List<uint>(), new List<uint>());
        for (var i = 0; i < 1_200; i++)
        {
            var before = watch.Memory.Cover;
            watch.Next(Hit(i % 6 == 0 ? 20 : 0), Other((int)at.XCm, (int)at.ZCm, Pace.Walk));
            var now = watch.Memory.Cover;
            began.AddRange(now.LooksSince is { } since && before.LooksSince != since ? [since] : []);
            left.AddRange(now.LeftIn is { } gone && before.LeftIn != gone ? [gone] : []);
            var (dx, dz) = (way[next].XCm - at.XCm, way[next].ZCm - at.ZCm);
            var away = Math.Sqrt((dx * dx) + (dz * dz));
            (at, next) = away < 50 ? (at, (next + 1) % way.Length) : ((at.XCm + (dx * 50 / away), at.ZCm + (dz * 50 / away)), next);
        }

        Assert.InRange(began.Count, 3, 1_200 / Ours.Cover!.RestsTurns);
        Assert.All(began.Skip(1).Zip(left), b => Assert.True(b.First >= b.Second + Ours.Cover.RestsTurns, $"{b}"));
    }

    // Out of his sight from the second turn of the way, or first when he stands there.
    [Theory]
    [InlineData(true, 500)]
    [InlineData(true, 800)]
    [InlineData(false, 800)]
    public void OutOfSightHeGoesOnThereAndThenLooks(bool onTheWay, int cmAlong)
    {
        var watch = InAFight(new(0, cmAlong), InTheYard);
        watch.Next(Hit(20), InTheYard);
        watch.Go(4, InTheYard);
        Assert.Equal(OpponentGoes.Jogs, watch.Next(InTheYard).Goes);
        var seen = watch.Turn - 1;
        if (onTheWay)
        {
            watch.Until(() => watch.IsAt("E1"));
        }
        else
        {
            watch.Until(() => watch.IsAt("E1"), InTheYard);
            watch.Go(5, InTheYard);
            seen = watch.Turn - 1;
        }

        // From farther off the time has gone already when he comes there.
        var goes = watch.Until(() => watch.Turn >= seen + 15);
        Assert.All(goes, d => Assert.Equal((OpponentGoes.Stands, He), (d.Goes, d.Marks)));
        Assert.True(goes.Count >= (onTheWay ? (800 - cmAlong) / 300 : 14));
        goes = watch.Until(() => CmFromTheRound((watch.Self.XCm, watch.Self.ZCm)) <= 5);
        Assert.InRange(goes.Count, 4, 6);
        Assert.All(goes, d => Assert.Equal((OpponentGoes.Strolls, 0), (d.Goes, (int)Away(d.To!.Value, Round.Corners[0]) / 15)));
        Assert.All(watch.Go(40), d => Assert.Equal((OpponentGoes.Jogs, null, He), (d.Goes, d.To, d.Marks)));
        Assert.True(watch.Memory.Fight!.Searches);
    }

    // Slowed all the way, and the other in plain view behind his back: 141 degrees from it and more. It hits him now and then.
    [Fact]
    public void WhoStandsBehindHisBackAsHeRunsIsNotLost()
    {
        var it = Other(100, 2_600);
        var watch = InAFight(new(0, 900), it, @lock: 100);
        watch.Self = watch.Self with { OnlyWalks = true };
        watch.Next(Hit(20), it);
        watch.Go(4, it);
        var goes = new List<OpponentDoes>();
        while (!watch.IsAt("E1"))
        {
            Assert.InRange(Math.Abs(Turned(watch.WayTo(it) - watch.WayTo(Place("E1")))), 14_000, 18_000);
            goes.Add(watch.Next(goes.Count % 20 == 19 ? Hit(1) : default, it));
            Assert.Equal((OpponentGoes.Strolls, 0, Place("E1")), (goes[^1].Goes, goes[^1].Marks, goes[^1].To));
        }

        Assert.InRange(goes.Count, 45, 60);
        Assert.Equal((OpponentGoes.Stands, He, watch.WayTo(it)), (watch.Next(it) is var there ? there.Goes : default, there.Marks, there.HeadingCentiDegrees));
        Assert.Equal((OpponentGoes.Stands, Quick), (watch.Next(it) is var then ? then.Goes : default, then.Presses));
        Assert.All(watch.Go(5, it), d => Assert.Equal(OpponentGoes.Stands, d.Goes));
        Assert.False(watch.Memory.Fight!.Searches);
    }

    // That the other is there is all that he knows of it: where he turns to is where he saw it last.
    [Fact]
    public void OfWhoIsBehindHisBackHeKnowsOnlyThatItIsThere()
    {
        var it = Other(100, 2_600);
        var watch = InAFight(new(0, 900), it);
        watch.Next(Hit(20), it);
        watch.Go(5, it);
        watch.Until(() => watch.IsAt("E1"), Other(1_900, 2_700));
        var does = watch.Next(Other(1_900, 2_700));
        Assert.Equal((OpponentGoes.Stands, He, watch.WayTo(it)), (does.Goes, does.Marks, does.HeadingCentiDegrees));
        Assert.Equal((it.XCm, it.ZCm), watch.Memory.Fight!.SeenAt);
    }

    [Fact]
    public void HeRemembersNothingOfItAfterAFall()
    {
        var watch = InAFight(OnTheFirst, InTheYard);
        watch.Next(Hit(20), InTheYard);
        watch.Go(10, InTheYard);
        Assert.NotNull(watch.Memory.Cover.Leg);
        watch.Self = watch.Self with { IsDown = true };
        Assert.All(watch.Go(30), d => Assert.Equal((OpponentGoes.Stands, null), (d.Goes, d.To)));
        watch.GetsUp();
        Assert.Equal((null, 0), (watch.Next() is var does ? does.To : default, does.Marks));
        Assert.Equal((default, new OpponentCovering()), (watch.Memory.Spot, watch.Memory.Cover));
        Assert.All(watch.Go(80), d => Assert.Null(d.To));

        // Hurt again he may go at once, as soon as he has turned to the one who did it.
        watch.StandAt(RoundWalk.At(Round, OnTheFirst));
        watch.Next(Hit(20), InTheYard);
        watch.Next(InTheYard);
        Assert.Equal(["E1"], Chosen(watch));
    }

    // It falls, or is out of his sight until he gives it up, and that here is before he would go to look for it.
    [Theory]
    [InlineData("E1", true)]
    [InlineData("E1", false)]
    [InlineData("N2", true)]
    [InlineData("N2", false)]
    public void WhenItIsOverHeGoesBackToHisRound(string spot, bool falls)
    {
        var (from, it) = spot == "E1" ? (OnTheFirst, InTheYard) : (new RoundSpot(1, 600), Other(400, 4_000));
        var watch = At(spot, from, it, Ours with { LooksForTurns = 200, GivesUpTurns = 20 });
        OpponentOther[] others = falls ? [it with { IsDown = true }] : [];
        var goes = watch.Until(() => watch.Memory.Fight is null, others);
        Assert.Equal((falls ? 1 : 20, 0), (goes.Count, goes[^1].Marks));
        Assert.All(watch.Go(29, others), d => Assert.Equal((OpponentGoes.Stands, 0), (d.Goes, d.Marks)));
        goes = [];
        while (CmFromTheRound((watch.Self.XCm, watch.Self.ZCm)) > 5)
        {
            var was = watch.Self;
            goes.Add(watch.Next(others));
            var to = Assert.NotNull(goes[^1].To);
            Assert.Equal((OpponentGoes.Strolls, 0, Way(to.XCm - was.XCm, to.ZCm - was.ZCm)), (goes[^1].Goes, goes[^1].Marks, goes[^1].HeadingCentiDegrees));
        }

        Assert.InRange(goes.Count, spot == "E1" ? 4 : 28, spot == "E1" ? 6 : 36);

        // Round and round, and he stands at each post.
        var posts = new List<int>();
        for (var i = 0; i < 700; i++)
        {
            var does = watch.Next();
            Assert.Equal((null, false), (does.To, does.Back));
            if (does.Goes == OpponentGoes.Stands && (posts.Count == 0 || posts[^1] != watch.Memory.Spot.Leg))
            {
                posts.Add(watch.Memory.Spot.Leg);
            }
        }

        Assert.Equal([2, 4, 6], posts.Take(3));
    }

    [Fact]
    public void WhoComesInAsHeGoesBackIsMarkedFromWhereHeStands()
    {
        var it = Other(400, 4_000);
        var watch = At("N2", new(1, 600), it);
        watch.Until(() => watch.Memory.Cover.Leg is not null && watch.Memory.Fight is null, it with { IsDown = true });
        watch.Until(() => watch.At.ZCm < 2_150, it with { IsDown = true });
        var was = watch.Self;
        var another = Other(-300, 2_200) with { Id = 8 };
        Assert.All(watch.Go(18, another), d => Assert.Equal((OpponentGoes.Stands, 8, null), (d.Goes, d.Marks, d.To)));
        Assert.Equal((was.XCm, was.ZCm), (watch.Self.XCm, watch.Self.ZCm));
    }

    [Fact]
    public void WithoutHeadwayHeTurnsBack()
    {
        var watch = InAFight(OnTheFirst, InTheYard);
        watch.Next(Hit(20), InTheYard);
        watch.Go(8, InTheYard);
        watch.IsHeld = true;
        watch.Next(InTheYard);
        var goes = watch.Go(9, InTheYard);
        Assert.All(goes, d => Assert.Equal((OpponentGoes.Jogs, Place("E1")), (d.Goes, d.To)));
        var does = watch.Next(InTheYard);
        var left = watch.Turn - 1;
        Assert.Equal((OpponentGoes.Strolls, He), (does.Goes, does.Marks));
        Assert.Equal(1, CmFromTheRound(does.To!.Value), 1.0);
        Assert.Equal((left, left), (watch.Memory.Cover.LeftIn, watch.Memory.Cover.StuckIn));
        watch.IsHeld = false;
        watch.Until(() => watch.Turn == left + 50, () => Hit(20), () => [InTheYard]);
        Assert.Empty(Chosen(watch));

        // Turns that did not come are none in which he got nowhere.
        watch = InAFight(OnTheFirst, InTheYard);
        watch.Next(Hit(20), InTheYard);
        watch.Go(8, InTheYard);
        watch.IsHeld = true;
        watch.Next(InTheYard);
        watch.Stalls(40);
        Assert.Equal(Place("E1"), watch.Next(InTheYard).To);
        watch.IsHeld = false;
        watch.Until(() => watch.IsAt("E1"), InTheYard);
    }

    [Fact]
    public void SlowedOnTheWayHeSaysTheCalmWalk()
    {
        var watch = InAFight(OnTheFirst, InTheYard);
        watch.Next(Hit(20), InTheYard);
        watch.Go(5, InTheYard);
        watch.Self = watch.Self with { OnlyWalks = true };
        Assert.All(watch.Go(5, InTheYard), d => Assert.Equal((OpponentGoes.Strolls, Place("E1"), 0), (d.Goes, d.To, d.Marks)));
        watch.Self = watch.Self with { OnlyWalks = false };
        Assert.Equal((OpponentGoes.Jogs, Place("E1")), (watch.Next(InTheYard) is var does ? does.Goes : default, does.To));
    }

    // He is hurt in the turn in which he has come to the far end of the leg that he goes to and fro on, where the next one begins: he goes from the one
    // he has gone on.
    [Fact]
    public void AtTheFarEndOfHisLegHeStillGoesFromThatLeg()
    {
        var it = Other(3_300, 1_400);
        var watch = InAFight(new(7, 1_950), it, Ours with { Cover = Ours.Cover! with { WithinCm = 1_500 } });
        watch.Until(() => watch.Memory.Fight!.Leg == 7 && watch.Self.ZCm == Round.Corners[0].ZCm, () => Hit(1), () => [it]);
        watch.Next(Hit(20), it);
        Assert.Equal(new RoundSpot(0, 0), watch.Memory.Spot);
        watch.Until(() => watch.Memory.Cover.Leg is not null, it);
        Assert.Equal(7, watch.Memory.Cover.Leg);
    }

    // At the middle of the north side: from the leg that ends there the plate in the yard is reached, and from the one that begins there it is not.
    [Fact]
    public void WhatIsReachedFromTheLegHeGoesOnIsReachedFromItsFarEnd()
    {
        var it = Other(1_000, -100);
        var watch = InAFight(new(1, 1_100), it);
        watch.Until(() => (watch.Self.XCm, watch.Self.ZCm) == Round.Corners[2], it);
        watch.Next(Hit(20), it);
        Assert.Equal((new RoundSpot(2, 0), 1), (watch.Memory.Spot, watch.Memory.Fight!.Leg));
        Assert.Equal(["N1"], Chosen(watch));
        watch.Until(() => watch.IsAt("N1"), it);
    }

    // The one he fights has gone for two seconds and is far off, and somebody else hurts him.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhileHeHoldsHisFireHeGoesOnAsHeDoes(bool goesFromHim)
    {
        var it = Other(-900, 100) with { GoesFromHim = goesFromHim };
        var watch = InAFight(new(0, 300), it);
        watch.Go(25, it);
        Assert.Equal(goesFromHim, watch.Memory.Fight!.HoldsFireAt is not null);
        watch.Next(new Told(HitBy: 3, Percent: 20), it);
        Assert.Equal(goesFromHim ? [] : ["E1"], Chosen(watch));
    }

    // From the first leg to SE: while he stands there the nearest place of that leg is the first post, but he has not come to it. He stands there as long
    // as at any when he has.
    [Fact]
    public void APostHeIsBesideIsNoneHeHasComeTo()
    {
        var it = Other(3_800, -1_000);
        var watch = At("SE", new(0, 300), it, Ours with { Cover = Ours.Cover! with { WithinCm = 1_500 } });
        watch.Next(it);
        Assert.Equal((new RoundSpot(0, 0), null), (watch.Memory.Spot, watch.Memory.AtPostSince));
        watch.Until(() => CmFromTheRound((watch.Self.XCm, watch.Self.ZCm)) <= 5, it with { IsDown = true });
        var stood = watch.Until(() => CmFromTheRound((watch.Self.XCm, watch.Self.ZCm)) <= 5 && watch.Memory.Spot.CmAlong > 0, it with { IsDown = true });
        Assert.Equal(Ours.StandsTurns, stood.Count(d => d.Goes == OpponentGoes.Stands));
    }

    // He has looked at somebody else before, and on the way he hears both: it is the one he fights that he turns to.
    [Fact]
    public void TheSoundOfSomebodyElseDoesNotTurnHim()
    {
        var another = Other(1_400, -3_000, Pace.Walk) with { Id = 3, IsSeen = false };
        var watch = new Played(Ours, new(0, 300), Covers);
        watch.Next(another);
        Assert.Equal(3, watch.Memory.LooksAt);
        watch.Next(Hit(20), InTheYard, another);
        watch.Until(() => watch.Memory.Cover.Leg is not null, InTheYard, another);
        var sound = Other(-300, 1_500, Pace.Walk) with { IsSeen = false };
        var way = watch.WayTo(sound);
        watch.Next(sound, another);
        watch.Until(() => watch.IsAt("E1"), another);
        Assert.Equal((OpponentGoes.Stands, way), (watch.Next(another) is var does ? does.Goes : default, does.HeadingCentiDegrees));
    }

    // A fight with one who stands there: he has it marked, and nothing is between him and his first shot but his lock.
    internal static Played InAFight(RoundSpot spot, OpponentOther it, OpponentFigures? figures = null, int @lock = 0, WatchCover? cover = null)
    {
        var watch = new Played(figures ?? Ours, spot, cover ?? Covers);
        watch.Next(Hit(0), it);
        Assert.Equal((OpponentGoes.Strolls, He), (watch.Memory.Fight is null ? default : watch.Next(Hit(0), it) is var does ? does.Goes : default, watch.Memory.Marks));
        watch.Lock = @lock;
        return watch;
    }

    // He stands at the spot, and has not been asked there yet.
    internal static Played At(string spot, RoundSpot from, OpponentOther it, OpponentFigures? figures = null)
    {
        var watch = InAFight(from, it, figures);
        watch.Next(Hit(20), it);
        watch.Until(() => watch.IsAt(spot), () => Hit(0), () => [it]);
        return watch;
    }

    private static Played AtE1(int @lock = 0)
    {
        var watch = At("E1", OnTheFirst, InTheYard);
        watch.Lock = @lock;
        return watch;
    }

    internal static Told Hit(int percent) => new(He, percent);

    // The spot he looks at, goes to or stands at.
    private static List<string> Chosen(Played watch) => watch.Memory.Cover.Spot is { } spot ? [spot.Name] : [];

    // He is hurt in each turn and goes on as he would.
    private static void NeverGoes(Played watch, OpponentOther it, int turns = 40)
    {
        for (var i = 0; i < turns; i++)
        {
            var does = watch.Next(Hit(20), it);
            Assert.Equal((i, OpponentGoes.Strolls, null, He), (i, does.Goes, does.To, does.Marks));
            Assert.Empty(Chosen(watch));
        }
    }

    private static (int XCm, int ZCm) Place(string spot) => Covers.Spots.Where(s => s.Name == spot).Select(s => (s.XCm, s.ZCm)).Single();

    private static Covered CoversAt(string spot, OpponentOther it) => Covers.Of(it.XCm, it.ZCm, Place(spot).XCm, Place(spot).ZCm);

    private static double AwayFrom(Played watch, OpponentOther it) => Away((watch.Self.XCm, watch.Self.ZCm), (it.XCm, it.ZCm));

    private static double Away((int XCm, int ZCm) one, (int XCm, int ZCm) other) => Math.Sqrt(Math.Pow(one.XCm - other.XCm, 2) + Math.Pow(one.ZCm - other.ZCm, 2));

    private static double CmFromTheRound((int XCm, int ZCm) place) => Away(place, RoundWalk.At(Round, RoundWalk.Nearest(Round, place.XCm, place.ZCm)));

    // Heading h faces (sin h, -cos h).
    internal static int Way(int dxCm, int dzCm)
    {
        var way = (int)Math.Round(Math.Atan2(dxCm, -(double)dzCm) * 18_000 / Math.PI);
        return way == -18_000 ? 18_000 : way;
    }

    internal static int Turned(int centiDegrees) => ((((centiDegrees + 18_000) % 36_000) + 36_000) % 36_000) - 18_000;

    internal static OpponentOther Other(int xCm, int zCm, Pace pace = Pace.Still) => new(
        He, IsSeen: true, Round.MiddleXCm + xCm, Round.MiddleZCm + zCm, pace, GoesFromHim: false, IsDown: false, LocksHim: false, TakesAimAtHim: false);

    internal readonly record struct Told(int HitBy = 0, int Percent = 0);

    internal sealed class Played
    {
        private readonly OpponentFigures figures;
        private readonly WatchCover? cover;

        public Played(OpponentFigures figures, RoundSpot spot, WatchCover? cover)
        {
            (this.figures, this.cover) = (figures, cover);
            StandAt(RoundWalk.At(Round, spot));
        }

        public uint Turn { get; private set; } = Start;

        public OpponentSelf Self { get; set; }

        // From the car's middle.
        public (int XCm, int ZCm) At => (Self.XCm - Round.MiddleXCm, Self.ZCm - Round.MiddleZCm);

        public OpponentMemory Memory { get; private set; } = OpponentMemory.Begins(Start);

        // His lock on whomever he has marked by the rules.
        public int Lock { get; set; }

        public bool RefusesMarks { get; set; }

        public bool RefusesPresses { get; set; }

        // He does not get anywhere, whatever he says.
        public bool IsHeld { get; set; }

        // The turn that is asked next, reckoned from the first.
        public int Now => (int)(Turn - Start);

        public bool IsAt(string spot) => Away(Place(spot), (Self.XCm, Self.ZCm)) <= 5;

        public int WayTo((int XCm, int ZCm) place) => Way(place.XCm - Self.XCm, place.ZCm - Self.ZCm);

        public int WayTo(OpponentOther it) => WayTo((it.XCm, it.ZCm));

        public OpponentDoes Next(params OpponentOther[] others) => Next(default(Told), others);

        // Until something is so, and what he did in each turn.
        public List<OpponentDoes> Until(Func<bool> isSo, params OpponentOther[] others) => Until(isSo, () => default, () => others);

        public List<OpponentDoes> Until(Func<bool> isSo, Func<Told> told, Func<OpponentOther[]> others)
        {
            List<OpponentDoes> goes = [];
            while (!isSo())
            {
                goes.Add(Next(told(), others()));
                Assert.True(goes.Count < 1_000, "It never came about.");
            }

            return goes;
        }

        public List<OpponentDoes> Go(int turns, params OpponentOther[] others) => [.. Enumerable.Range(0, turns).Select(_ => Next(others))];

        // Somebody so far from where he is now, along x.
        public OpponentOther Off(int dxCm) => Other(At.XCm + dxCm, At.ZCm);

        public void Stalls(int turns) => Turn += (uint)turns;

        public void GetsUp()
        {
            StandAt(Round.Corners[0]);
            Self = Self with { IsDown = false, ActsFrom = 0, HeavyFrom = 0 };
        }

        public OpponentDoes Next(Told told, params OpponentOther[] others)
        {
            Self = Self with { AimsUntil = Self.IsDown ? 0 : Self.AimsUntil, LockPercent = Self.Marked == 0 ? 0 : Lock };
            var sees = new OpponentSees(Turn, Self, told.HitBy != 0, others, told.HitBy, told.Percent);
            var before = Memory;
            var (does, memory) = OpponentMind.Next(sees, before, Round, figures, cover);
            Memory = memory;
            if (before.Marks == does.Marks)
            {
                (var again, Memory) = OpponentMind.Next(sees, memory, Round, figures, cover);
                if (before.Fight is { } over && memory.Fight is null && again.Marks != 0)
                {
                    // The one turn that may be answered otherwise: with the weapon down already he has let go of one (row 9), and asked again he fights
                    // nobody and marks somebody else who is inside (row 4). It is what he does in the next turn if nothing has changed.
                    Assert.NotEqual(over.Id, again.Marks);
                    Assert.Equal((Turn, OpponentGoes.Stands, null), (Turn, again.Goes, Memory.Fight));
                    Assert.Equal((Turn, OpponentMind.Next(sees with { Turn = Turn + 1 }, memory, Round, figures, cover).Does), (Turn, again));
                }
                else
                {
                    Assert.Equal((Turn, does with { Presses = null }), (Turn, again));
                }
            }

            Assert.InRange(does.HeadingCentiDegrees, -17_999, 18_000);
            Assert.Equal(does.Marks, memory.Marks);
            Assert.False(does.Goes == OpponentGoes.Jogs && Self.OnlyWalks);
            if (does.Presses is not null)
            {
                Assert.True(Self.Marked != 0 && Self.Marked == does.Marks && does.Goes != OpponentGoes.Jogs);
            }

            Happens(does);
            Turn++;
            return does;
        }

        public void StandAt((int XCm, int ZCm) place) => Self = Self with { XCm = place.XCm, ZCm = place.ZCm };

        private void Happens(OpponentDoes does)
        {
            Self = Self with
            {
                HeadingCentiDegrees = does.HeadingCentiDegrees,
                Marked = RefusesMarks ? 0 : does.Marks,
                AimsUntil = Turn >= Self.AimsUntil ? 0 : Self.AimsUntil,
            };
            var cm = IsHeld ? 0 : does.Goes switch { OpponentGoes.Jogs => 50, OpponentGoes.Strolls => 17, _ => 0 };
            if (cm > 0 && does.To is { } to)
            {
                var (dx, dz) = ((double)to.XCm - Self.XCm, (double)to.ZCm - Self.ZCm);
                var away = Math.Sqrt((dx * dx) + (dz * dz));
                StandAt(away <= cm ? to : (Self.XCm + (int)Math.Round(dx * cm / away), Self.ZCm + (int)Math.Round(dz * cm / away)));
            }
            else if (cm > 0)
            {
                StandAt(RoundWalk.At(Round, RoundWalk.Step(Round, Memory.Spot, cm, does.Back, stopsAtPosts: true)));
            }

            if (does.Presses is { } pressed && !RefusesPresses)
            {
                Self = pressed == Heavy
                    ? Self with { AimsUntil = Turn + 12, ActsFrom = Turn + 24, HeavyFrom = Turn + 70 }
                    : Self with { ActsFrom = Turn + 12 };
            }
        }
    }
}
