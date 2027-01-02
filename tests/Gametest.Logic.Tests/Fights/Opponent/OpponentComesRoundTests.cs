using Gametest.Logic.Fights;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Places;
using Xunit.Abstractions;
using static Gametest.Logic.Tests.Fights.Opponent.OpponentCoverTests;

namespace Gametest.Logic.Tests.Fights.Opponent;

/// <summary>
/// The one who keeps watch when somebody stays in one place behind something: he comes round, to where that one stands in the open. On the car's own
/// round and at its own things, by the figures of <see cref="OpponentCoverTests"/> and with a hundred turns for the staying. Where the other is he has
/// from what he saw last.
/// </summary>
public class OpponentComesRoundTests(ITestOutputHelper output)
{
    private const int Sits = 100;
    private const int EachTurns = 10;

    private static readonly OpponentFigures Comes = Ours with { Cover = Ours.Cover! with { SitsTurns = Sits } };

    // At the west side of the brake shoe, which is between it and the whole first leg.
    private static readonly OpponentOther AtTheShoe = Other(-120, 0);

    [Fact]
    public void WhoSitsForLongIsComeRound()
    {
        var watch = InAFight(new(0, 300), AtTheShoe, Comes);
        var since = watch.Memory.Cover.Sits!.Value.Since;
        Assert.Equal(Start, since);
        var before = watch.Until(() => IsComing(watch), AtTheShoe);
        Assert.InRange(watch.Turn - 1, since + Sits, since + Sits + (3 * EachTurns));
        Assert.All(before.SkipLast(1), d => Assert.Equal((OpponentGoes.Strolls, He), (d.Goes, d.Marks)));
        Assert.Contains(FromHim(watch, AtTheShoe), new[] { Covered.Thin, Covered.Solid });

        // It is over in the turn in which he has it in the open from where he is, and not before.
        var back = before[^1].Back;
        List<OpponentDoes> way = [before[^1]];
        while (IsComing(watch))
        {
            var isOpen = FromHim(watch, AtTheShoe) == Covered.Open;
            way.Add(watch.Next(AtTheShoe));
            Assert.Equal((way.Count, !isOpen), (way.Count, IsComing(watch)));
        }

        // He walks for the turn in which he turns; the last one is the first after it.
        Assert.All(way.SkipLast(1), d => Assert.Equal((back, 0, null, null), (d.Back, d.Marks, d.Presses, d.To)));
        Assert.InRange(way.Count(d => d.Goes == OpponentGoes.Jogs), way.Count - 4, way.Count - 1);
        Assert.Equal((OpponentGoes.Strolls, He), (way[^1].Goes, way[^1].Marks));
    }

    // Each time that he has come it goes to the south side of the shoe or back, within the two metres, so he has it covered again. Or
    // it leaves each time that he comes, where he can see it, for the other side of the yard.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HavingComeRoundHeDoesNotRunAgainAtOnce(bool isBrokenOff)
    {
        var watch = InAFight(new(0, 300), AtTheShoe, Comes with { SeesDegrees = 360 });
        var (began, ended) = (new List<uint>(), new List<uint>());
        for (var i = 0; i < 3_000; i++)
        {
            var was = IsComing(watch);
            var isHere = (isBrokenOff && watch.Turn > began.LastOrDefault(uint.MaxValue - 9) + 3 ? began.Count : ended.Count) % 2 == 0;
            watch.Next(isHere ? AtTheShoe : isBrokenOff ? Other(-620, -1_060) : Other(-70, -185));
            Assert.False(IsComing(watch) && watch.Memory.Cover.Keeps is not null);
            began.AddRange(!was && IsComing(watch) ? [watch.Turn - 1] : []);
            ended.AddRange(was && !IsComing(watch) ? [watch.Turn - 1] : []);
        }

        Assert.True(began.Count >= 2, $"{began.Count}");
        Assert.All(began.Skip(1).Zip(ended), b => Assert.True(b.First >= b.Second + Sits, $"{b}"));
    }

    [Fact]
    public void HavingComeRoundHeKeepsToWhereItIsOpen()
    {
        var watch = InAFight(new(0, 850), AtTheShoe, Comes);
        ComesRound(watch, AtTheShoe);
        var (went, turned) = (new List<RoundSpot>(), 0);
        for (var i = 0; i < 1_000; i++)
        {
            Assert.Equal((i, Covered.Open), (i, FromHim(watch, AtTheShoe)));
            var back = watch.Memory.Fight!.Back;
            var does = watch.Next(AtTheShoe);
            Assert.Equal((i, OpponentGoes.Strolls, He), (i, does.Goes, does.Marks));
            turned += back != does.Back ? 1 : 0;
            went.Add(watch.Memory.Spot);
        }

        // It begins on the leg that he came to, and goes on over the corner to the next one.
        Assert.All(went, s => Assert.InRange(s.Leg, 1, 2));
        Assert.InRange(went.Where(s => s.Leg == 1).Min(s => s.CmAlong), 700, 850);
        Assert.InRange(went.Where(s => s.Leg == 2).Max(s => s.CmAlong), 200, 300);
        Assert.InRange(turned, 15, 30);

        // 199 cm from its place it has not left it, and 201 it has: then he takes the whole leg again.
        Assert.NotNull(watch.Memory.Cover.Keeps);
        watch.Next(Other(-319, 0));
        Assert.NotNull(watch.Memory.Cover.Keeps);
        watch.Next(Other(-321, 0));
        Assert.Null(watch.Memory.Cover.Keeps);
        went.Clear();
        for (var i = 0; i < 99; i++)
        {
            watch.Next(Other(-321, 0));
            went.Add(watch.Memory.Spot);
        }

        Assert.Contains(went, s => s.Leg == 1 && s.CmAlong < 300);
    }

    // From here it stands in the open to him for some four metres about the corner between two legs, and covered from the most of both.
    [Theory]
    [InlineData(0, 300)]
    [InlineData(7, 1_000)]
    public void WhereItIsOpenAboutACornerHeKeepsToBothSidesOfIt(int leg, int cmAlong)
    {
        var it = Other(-120, -100);
        var watch = InAFight(new(leg, cmAlong), it, Comes);
        var (comings, open, after) = (0, 0, 0);
        for (var i = 0; i < 3_000; i++)
        {
            var was = IsComing(watch);
            watch.Next(it);
            comings += !was && IsComing(watch) ? 1 : 0;
            if (comings > 0 && !IsComing(watch))
            {
                after++;
                open += FromHim(watch, it) == Covered.Open ? 1 : 0;
            }
        }

        output.WriteLine($"{comings} times, in the open {open} of {after} turns");
        Assert.InRange(comings, 1, 2);
        Assert.True(open > after * 9 / 10, $"{open} of {after}");
    }

    // He keeps to a stretch, and it goes a step along the hull, from where the hull hides it from all of that. He looks for it, finds it, and stays where he
    // found it: the stretch is no longer worth going back to.
    [Fact]
    public void WhenHeHasHadToLookForItHeForgetsTheStretch()
    {
        var watch = InAFight(new(0, 1_351), Other(-976, 1_206), Comes with { LooksForTurns = 30, GivesUpTurns = 140 });
        var (looks, open, kept) = (0, 0, false);
        for (var i = 0; i < 3_000; i++)
        {
            var it = i < 500 ? Other(-976, 1_206) : Other(-1_020, 1_295);
            var (was, covered) = (watch.Memory.Fight!.Searches, FromHim(watch, it));
            kept |= i == 499 && watch.Memory.Cover.Keeps is not null;
            watch.Next(it with { IsSeen = covered != Covered.Hidden });
            looks += i >= 500 && !was && watch.Memory.Fight!.Searches ? 1 : 0;
            open += i >= 500 && covered == Covered.Open ? 1 : 0;
        }

        output.WriteLine($"{looks} times he looks for it, in the open {open} of 2500 turns");
        Assert.True(kept);
        Assert.InRange(looks, 1, 2);
        Assert.InRange(open, 2_000, 2_500);
    }

    // Where it is open is less than three metres from him when it has stayed for long enough.
    [Theory]
    [InlineData(1, 480)]
    [InlineData(1, 550)]
    public void AFewStepsHeGoesWithTheWeaponUp(int leg, int cmAlong)
    {
        var watch = InAFight(new(leg, cmAlong), AtTheShoe, Comes);
        watch.StandAt(RoundWalk.At(Round, new(leg, cmAlong)));
        (watch.IsHeld, watch.Lock) = (true, 100);
        watch.Until(() => watch.Now == Sits - 1, AtTheShoe);
        watch.IsHeld = false;
        Assert.NotEqual(Covered.Open, FromHim(watch, AtTheShoe));
        watch.StandAt(RoundWalk.At(Round, new(leg, cmAlong)));
        var steps = 0;
        for (var i = 0; i < 60; i++)
        {
            steps += FromHim(watch, AtTheShoe) == Covered.Open ? 0 : 1;
            var way = watch.WayTo(AtTheShoe);
            var does = watch.Next(AtTheShoe);
            Assert.Equal((i, He, false), (i, does.Marks, IsComing(watch)));
            Assert.InRange(does.HeadingCentiDegrees, way - 100, way + 100);
            Assert.NotEqual(OpponentGoes.Jogs, does.Goes);
        }

        Assert.InRange(steps, 5, 40);
        Assert.Equal(Covered.Open, FromHim(watch, AtTheShoe));
        Assert.NotNull(watch.Memory.Cover.Keeps);
    }

    // He comes to where it is open in the last steps of a leg, and keeps to those and to the next leg in his way. Forwards and back.
    [Theory]
    [InlineData(-150, 187, 7, 1_200, 0)]
    [InlineData(709, 1_139, 4, 600, 3)]
    public void WhereItIsOpenForAStepHeGoesOnToTheNextLeg(int xCm, int zCm, int leg, int cmAlong, int keepsLeg)
    {
        var it = Other(xCm, zCm);
        var watch = Coming(new(leg, cmAlong), it);
        watch.Until(() => !IsComing(watch), it);
        Assert.Equal(leg, watch.Memory.Spot.Leg);
        var went = new HashSet<int>();
        for (var i = 0; i < 300; i++)
        {
            Assert.Equal((i, Covered.Open), (i, FromHim(watch, it)));
            watch.Next(it);
            went.Add(watch.Memory.Spot.Leg);
        }

        Assert.Equal([keepsLeg, leg], went.Order());
    }

    // Hurt when he has come round, he runs for a spot as before, and the part of the leg is forgotten.
    [Fact]
    public void WhenHeGoesForASpotHeKeepsToNoPart()
    {
        var watch = InAFight(new(0, 850), AtTheShoe, Comes);
        ComesRound(watch, AtTheShoe);
        Assert.NotNull(watch.Memory.Cover.Keeps);
        watch.Until(() => watch.Memory.Cover.Spot is not null, () => Hit(20), () => [AtTheShoe]);
        Assert.Null(watch.Memory.Cover.Keeps);
    }

    [Fact]
    public void HisHurtDoesNotBreakItOff()
    {
        var watch = Coming(new(0, 300), AtTheShoe);
        var way = watch.Until(() => !IsComing(watch), () => Hit(30), () => [AtTheShoe]);
        Assert.InRange(way.Count, 30, 60);
        Assert.Equal(Covered.Open, FromHim(watch, AtTheShoe));
        Assert.All(way.SkipLast(1), d => Assert.Equal((0, null, null), (d.Marks, d.Presses, d.To)));
        Assert.InRange(way.Count(d => d.Goes == OpponentGoes.Jogs), way.Count - 4, way.Count - 1);
        Assert.Null(watch.Memory.Cover.LeftIn);
    }

    // From 500 cm along, the shoe is farther to his side than he sees when he faces along the leg; but he is told that somebody is seen there.
    [Fact]
    public void HisOwnBackDoesNotEndIt()
    {
        var watch = Coming(new(0, 500), AtTheShoe);
        var back = watch.Memory.Cover.ComesBack;
        Assert.False(back);
        for (var i = 0; watch.Memory.Spot.Leg == 0; i++)
        {
            Assert.True(i < 40 && IsComing(watch), $"{i}");
            var does = watch.Next(AtTheShoe);
            Assert.Equal((i, false, 0, false), (i, does.Back, does.Marks, watch.Memory.Fight!.Searches));
            if (i is > 1 and < 20)
            {
                Assert.True(Math.Abs(Turned(watch.WayTo(AtTheShoe) - watch.Self.HeadingCentiDegrees)) > 9_000);
            }
        }

        // And when he has come there he does not turn back for it, though he does not see it until he has turned round.
        watch.Until(() => !IsComing(watch), AtTheShoe);
        Assert.All(watch.Go(20, AtTheShoe), d => Assert.Equal((OpponentGoes.Strolls, false), (d.Goes, watch.Memory.Fight!.Searches)));
    }

    // It is outside his narrow eyes as he gets there, a step or more into where it is open: he goes on the way that he came.
    [Fact]
    public void WhenHeHasComeRoundHeDoesNotTurnBack()
    {
        for (var cmAlong = 850; cmAlong < 900; cmAlong += 10)
        {
            var watch = Coming(new(0, cmAlong), AtTheShoe, Comes with { SeesDegrees = 60 });
            Assert.False(watch.Memory.Cover.ComesBack);
            OpponentDoes does = default;
            var isInView = true;
            while (IsComing(watch))
            {
                isInView = Math.Abs(Turned(watch.WayTo(AtTheShoe) - watch.Self.HeadingCentiDegrees)) <= 3_000;
                does = watch.Next(AtTheShoe);
            }

            Assert.Equal((cmAlong, false, OpponentGoes.Strolls, false), (cmAlong, isInView, does.Goes, does.Back));
        }
    }

    // With his back turned he is told that it is there and not where: he goes by the place where he last had it in view.
    [Fact]
    public void WhatGoesOnBehindHisBackHeDoesNotGoBy()
    {
        var (one, two) = (Coming(new(0, 500), AtTheShoe), Coming(new(0, 500), AtTheShoe));
        one.Go(2, AtTheShoe);
        two.Go(2, AtTheShoe);
        for (var i = 0; i < 18; i++)
        {
            var elsewhere = Other(-120 - (i * 50), 0, Pace.Walk);
            Assert.Equal((i, one.Next(AtTheShoe)), (i, two.Next(elsewhere)));
            Assert.Equal((AtTheShoe.XCm, AtTheShoe.ZCm), two.Memory.Fight!.SeenAt);
        }
    }

    // When he does not see it at all he goes on to where he means to come, as to a spot, and there he looks for it as for anybody.
    [Fact]
    public void OutOfSightOnTheWayHeGoesOnThereAndThenLooks()
    {
        var watch = Coming(new(0, 500), AtTheShoe);
        var way = watch.Until(() => !IsComing(watch), AtTheShoe with { IsSeen = false });
        Assert.InRange(way.Count, Ours.LooksForTurns + 10, 60);
        Assert.Equal(Covered.Open, FromHim(watch, AtTheShoe));
        Assert.True(watch.Memory.Fight!.Searches);
        Assert.Equal(watch.Turn - 1, watch.Memory.Cover.Sits!.Value.Since);
    }

    [Theory]
    [InlineData(0, 850, false, 16)]
    [InlineData(7, 1_000, true, 22)]
    public void HeTakesTheShorterWay(int leg, int cmAlong, bool back, int metres)
    {
        var watch = Coming(new(leg, cmAlong), AtTheShoe);
        Assert.Equal(back, watch.Memory.Cover.ComesBack);
        var (from, to) = (watch.Memory.Spot, watch.Memory.Cover.ComesTo!.Value);
        Assert.Equal(Covered.Open, CoversIt(RoundWalk.At(Round, to), AtTheShoe));
        var way = Enumerable.Range(1, 63).First(m => RoundWalk.Step(Round, from, m * 100, back, stopsAtPosts: false) == to);
        Assert.InRange(way, metres - 1, metres + 1);
        for (var m = 1; m < way; m++)
        {
            Assert.NotEqual(Covered.Open, On(m, goesBack: false));
            Assert.NotEqual(Covered.Open, On(m, goesBack: true));
        }

        Covered On(int m, bool goesBack) =>
            CoversIt(RoundWalk.At(Round, RoundWalk.Step(Round, from, m * 100, goesBack, stopsAtPosts: false)), AtTheShoe);
    }

    // Once it is chosen he keeps to it: the other goes within its two metres to where another place would be nearer.
    [Fact]
    public void WhereHeComesToIsChosenOnce()
    {
        var watch = Coming(new(0, 300), AtTheShoe);
        var (to, back) = (watch.Memory.Cover.ComesTo, watch.Memory.Cover.ComesBack);
        for (var i = 0; i < 100 && IsComing(watch); i++)
        {
            Assert.Equal((to, back), (watch.Memory.Cover.ComesTo, watch.Memory.Cover.ComesBack));
            watch.Next(Other(-120, i % 2 == 0 ? 0 : 60));
        }

        Assert.False(IsComing(watch));
    }

    [Theory]
    [InlineData(199, false)]
    [InlineData(201, true)]
    public void WhoMovesIsNotSitting(int cm, bool beginsAnew)
    {
        var watch = InAFight(new(0, 300), AtTheShoe, Comes);
        watch.Until(() => watch.Now == Sits - 1, AtTheShoe);
        var it = Other(-120, -cm);
        watch.Next(it);
        Assert.Equal(beginsAnew ? Start + Sits - 1 : Start, watch.Memory.Cover.Sits!.Value.Since);
        watch.Until(() => IsComing(watch), AtTheShoe with { XCm = it.XCm + 60, ZCm = it.ZCm + 60 });
        Assert.InRange(watch.Now - 1, beginsAnew ? (2 * Sits) - 1 : Sits, (beginsAnew ? (2 * Sits) - 1 : Sits) + (4 * EachTurns));
    }

    // In the middle of the yard south of the shoe, which covers it from nowhere on the first leg.
    [Fact]
    public void InTheOpenOneMayStand()
    {
        var watch = InAFight(new(0, 300), InTheYard, Comes);
        Assert.All(watch.Go(1_000, InTheYard), d => Assert.Equal((OpponentGoes.Strolls, He), (d.Goes, d.Marks)));
        Assert.Null(watch.Memory.Cover.ComesTo);
    }

    // To where he does not have it in the open either. With eyes all round: what is behind his back he would not see.
    [Fact]
    public void HeBreaksItOffWhenOneLeaves()
    {
        var watch = Coming(new(0, 850), AtTheShoe, Comes with { SeesDegrees = 360 });
        Assert.All(watch.Go(3, AtTheShoe), d => Assert.Equal(0, d.Marks));
        var it = Other(480, 930);
        Assert.NotEqual(Covered.Open, FromHim(watch, it));
        var does = watch.Next(it);
        Assert.Equal((OpponentGoes.Strolls, He, false), (does.Goes, does.Marks, IsComing(watch)));
        Assert.Equal(watch.Turn - 1, watch.Memory.Cover.Sits!.Value.Since);
        watch.Lock = 100;
        Assert.Contains(watch.Go(30, it), d => d.Presses == Quick);
        watch.Until(() => watch.Memory.Fight!.StopsSince is not null, it);
    }

    // Low walls of the test's own close round the other: it is covered from everywhere.
    [Fact]
    public void HeLooksForOneAtMostOnceASecond()
    {
        var (x, z) = (AtTheShoe.XCm, AtTheShoe.ZCm);
        Solid[] walls =
        [
            new(new(x - 140, z - 140, x + 140, z - 100), 110, Cover.Solid), new(new(x - 140, z + 100, x + 140, z + 140), 110, Cover.Solid),
            new(new(x - 140, z - 100, x - 100, z + 100), 110, Cover.Solid), new(new(x + 100, z - 100, x + 140, z + 100), 110, Cover.Solid),
        ];
        var asked = 0;
        var watch = InAFight(new(0, 300), AtTheShoe, Comes, cover: new WatchCover(TheCar.Spots, walls, null, new(150, 75)) { Asked = () => asked++ });
        var inTurn = new List<int>();
        for (var i = 0; i < 1_000; i++)
        {
            asked = 0;
            var does = watch.Next(AtTheShoe);
            Assert.Equal((i, OpponentGoes.Strolls, He), (i, does.Goes, does.Marks));
            inTurn.Add(asked);
        }

        // Each turn is asked twice by the helper: whoever asks the round anew for it is seen here too.
        var looks = inTurn.Index().Where(t => t.Item > 2).ToList();
        Assert.All(looks.Zip(looks.Skip(1)), t => Assert.True(t.Second.Index - t.First.Index >= EachTurns, $"{t}"));
        Assert.InRange(looks.Count, 80, 91);
        Assert.InRange(looks.Max(t => t.Item), 20, 30);

        // And he has asked all of it, more than once.
        Assert.True(looks.Sum(t => t.Item) > 126 * 5);
    }

    // It is behind the shoe for him at the crate too, and has been for long enough.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NotFromASpot(bool isDrivenOut)
    {
        // With eyes all round, and time enough for it while he is driven out.
        var figures = Comes with { SeesDegrees = 360, Cover = Comes.Cover! with { SitsTurns = isDrivenOut ? 10 : 30, DrivenOutTurns = 60 } };
        var watch = At("E1", OnTheFirst, AtTheShoe, figures);
        if (isDrivenOut)
        {
            watch.Until(() => watch.Memory.Cover.DrivenOutIn is not null, RoundIt);
        }

        while (watch.Memory.Cover.Leg is not null || watch.Memory.Cover.DrivenOutIn is not null)
        {
            watch.Next(AtTheShoe);
            var isOut = watch.Memory.Cover.Leg is not null || watch.Memory.Cover.DrivenOutIn is not null;
            Assert.False(isOut && (IsComing(watch) || watch.Memory.Cover.Keeps is not null));
        }

        // Back where it is covered from him, he does come.
        watch.StandAt(RoundWalk.At(Round, new(0, 300)));
        watch.Until(() => IsComing(watch), AtTheShoe);
        Assert.InRange(watch.Memory.Fight!.Since, Start, Start);
    }

    [Fact]
    public void SlowedHeWalks()
    {
        var watch = Coming(new(0, 850), AtTheShoe);
        watch.Self = watch.Self with { OnlyWalks = true };
        Assert.All(watch.Until(() => !IsComing(watch), AtTheShoe).SkipLast(1), d => Assert.Equal((OpponentGoes.Strolls, 0), (d.Goes, d.Marks)));
    }

    // His steps lead him nowhere, and the other is there to be seen all the while: after as long as he looks for one in vain he lets it be, and has the weapon
    // up again. He may come round after as long as at first, and then he gets there.
    [Fact]
    public void WhoGetsNowhereOnTheWayRoundGivesItUp()
    {
        var watch = Coming(new(0, 850), AtTheShoe);
        watch.Go(5, AtTheShoe);
        Assert.Null(watch.Memory.Cover.StuckIn);
        watch.IsHeld = true;
        var given = watch.Until(() => !IsComing(watch), AtTheShoe);
        Assert.InRange(given.Count, Comes.GivesUpTurns, Comes.GivesUpTurns + 1);
        Assert.Equal((OpponentGoes.Strolls, He), (given[^1].Goes, given[^1].Marks));
        var (turn, cover) = (watch.Turn - 1, watch.Memory.Cover);
        Assert.Equal((turn, turn, null, null), (cover.StuckIn, cover.Sits!.Value.Since, cover.Keeps, cover.Nearest));

        watch.IsHeld = false;
        watch.Until(() => IsComing(watch), AtTheShoe);
        Assert.InRange(watch.Turn - 1, turn + Sits, turn + Sits + (3 * EachTurns));
        watch.Until(() => !IsComing(watch), AtTheShoe);
        Assert.Equal((turn, Covered.Open), (watch.Memory.Cover.StuckIn, FromHim(watch, AtTheShoe)));
    }

    // Turns that did not come are none in which he got nowhere, and one who is slowed gets there.
    [Fact]
    public void TurnsLeftOutOnTheWayRoundAreNotCounted()
    {
        var watch = Coming(new(0, 850), AtTheShoe);
        watch.IsHeld = true;
        for (var i = 0; i < 5; i++)
        {
            watch.Go(5, AtTheShoe);
            watch.Stalls(Comes.GivesUpTurns / 2);
        }

        Assert.True(IsComing(watch));
        watch.IsHeld = false;
        watch.Self = watch.Self with { OnlyWalks = true };
        watch.Until(() => !IsComing(watch), AtTheShoe);
        Assert.Null(watch.Memory.Cover.StuckIn);
    }

    // He lets go of it, and the next fight begins with a count of its own.
    [Fact]
    public void TheCountEndsWithTheFight()
    {
        var watch = InAFight(new(0, 300), AtTheShoe, Comes);
        watch.Go(80, AtTheShoe);
        watch.Until(() => watch.Memory.Fight is null, AtTheShoe with { IsSeen = false });
        Assert.Null(watch.Memory.Cover.Sits);
        watch.StandAt(RoundWalk.At(Round, new(0, 300)));
        watch.Next(Hit(0), AtTheShoe);
        var since = watch.Turn - 1;
        watch.Until(() => IsComing(watch), AtTheShoe);
        Assert.InRange(watch.Turn - 1, since + Sits, uint.MaxValue);
    }

    [Fact]
    public void TheStretchIsForgottenWithTheFight()
    {
        var watch = InAFight(new(0, 850), AtTheShoe, Comes);
        ComesRound(watch, AtTheShoe);
        Assert.NotNull(watch.Memory.Cover.Keeps);
        watch.Next(AtTheShoe with { IsDown = true });
        Assert.Equal((null, null), (watch.Memory.Fight, watch.Memory.Cover.Keeps));
    }

    // For one who has gone from him, far off, he holds his fire: that one he does not come round either, until it fires.
    [Fact]
    public void WhoHasLeftAndDoesNotFireIsLeftInPeace()
    {
        var it = Other(-900, -1_060);
        var leaves = it with { GoesFromHim = true };
        var watch = InAFight(new(0, 300), leaves, Comes);
        watch.Go(40, leaves);
        Assert.NotNull(watch.Memory.Fight!.HoldsFireAt);
        watch.StandAt(RoundWalk.At(Round, new(0, 600)));
        watch.IsHeld = true;
        Assert.Contains(FromHim(watch, it), new[] { Covered.Thin, Covered.Solid });
        Assert.All(watch.Go(200, it), d => Assert.Equal(He, d.Marks));
        watch.Next(it with { HasFired = true });
        watch.Until(() => IsComing(watch), it);
        Assert.InRange(watch.Now, 240, 300);
    }

    // The turn in which he sets out, the one in which it is over and the one in which the count begins anew, each asked twice: Played asks those in which
    // the mark is the same, and these are the others.
    [Fact]
    public void ATurnAskedTwiceIsAnsweredTheSame()
    {
        var figures = Comes;
        var self = At(new(0, 300));
        var memory = OpponentMemory.Begins(Start - 1) with { AskedIn = Start - 1, Marks = He, Fight = new(He, Start - 200) { SeenIn = Start - 1, SeenAt = (AtTheShoe.XCm, AtTheShoe.ZCm) } };
        memory = memory with { Cover = memory.Cover with { Sits = (AtTheShoe.XCm, AtTheShoe.ZCm, Start - Sits) } };
        var turn = Start;
        for (var i = 0; i < 400; i++)
        {
            var sees = new OpponentSees(turn, self, IsHit: false, [AtTheShoe with { ZCm = AtTheShoe.ZCm + (i >= 300 ? 400 : 0) }]);
            var (does, one) = OpponentMind.Next(sees, memory, Round, figures, Covers);
            var (again, two) = OpponentMind.Next(sees, one, Round, figures, Covers);
            Assert.Equal((i, does), (i, again));
            Assert.Equal((i, one.Cover.ComesTo, one.Cover.Sits, one.Cover.Keeps), (i, two.Cover.ComesTo, two.Cover.Sits, two.Cover.Keeps));
            var at = RoundWalk.At(Round, RoundWalk.Step(Round, two.Spot, does.Goes == OpponentGoes.Jogs ? 50 : 17, does.Back, stopsAtPosts: true));
            (self, memory, turn) = (self with { XCm = at.XCm, ZCm = at.ZCm, HeadingCentiDegrees = does.HeadingCentiDegrees }, two, turn + 1);
        }

        Assert.Equal(Start + 300, memory.Cover.Sits!.Value.Since);

        static OpponentSelf At(RoundSpot spot)
        {
            var (x, z) = RoundWalk.At(Round, spot);
            return new(x, z, Way(AtTheShoe.XCm - x, AtTheShoe.ZCm - z), IsDown: false, OnlyWalks: false, LockPercent: 0, Marked: 0);
        }
    }

    // Who stays in any place of the yard, a metre or less from one of its things. What the rules hide from him he is not told of as seen.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NoWayRoundIsLongerThanHalfTheRound(bool isOnTheGround)
    {
        var dice = new Dice(5);
        var asked = 0;
        var covers = new WatchCover(Covers.Spots, Covers.Things, isOnTheGround ? Ground.SmallWorld : null, Covers.Reach) { Asked = () => asked++ };

        // For as long as the game's own opponent does.
        var figures = Comes with { LooksForTurns = 30 };
        var (ways, most, kept, open, walked, withRoom, none) = (new List<int>(), 0, 0, 0, 0, 0, 0);
        for (var i = 0; i < 1_000; i++)
        {
            var it = BesideAThing(dice);
            var watch = new Played(figures, RoundWalk.Step(Round, default, dice.Next(0, 12_600), back: false, stopsAtPosts: false), covers);
            watch.Next(Hit(0), Seen());
            var (way, isOpen) = (0, false);
            for (var turns = 0; watch.Memory.Fight is not null && (way == 0 ? turns < 170 && watch.Memory.Cover.Keeps is null : turns < 400 && IsComing(watch)); turns++)
            {
                isOpen = covers.Of(watch.Self.XCm, watch.Self.ZCm, it.XCm, it.ZCm) == Covered.Open;
                var seen = Seen();
                asked = 0;
                watch.Next(seen);

                // The helper asks most turns twice: what he asks of the rule in one is this or less.
                most = Math.Max(most, asked);
                way += IsComing(watch) ? 1 : 0;
            }

            Assert.False(IsComing(watch));
            var keeps = watch.Memory.Cover.Keeps is not null;
            walked += way == 0 && keeps ? 1 : 0;
            if (way > 0 || keeps)
            {
                withRoom += OpensFor(it) >= 200 ? 1 : 0;
                none += OpensFor(it) >= 200 && !keeps ? 1 : 0;
            }

            if (way > 0)
            {
                ways.Add(way);
                open += isOpen ? 1 : 0;
                kept += keeps ? 1 : 0;
            }

            OpponentOther Seen() => it with { IsSeen = covers.Of(watch.Self.XCm, watch.Self.ZCm, it.XCm, it.ZCm) != Covered.Hidden };
        }

        output.WriteLine($"{ways.Count} ways, {ways.Average():0} turns and {ways.Max()} at most, {open} to the open, {kept} with a part to keep to; {most} questions in the worst turn");
        output.WriteLine($"{walked} walked with the weapon up; {ways.Count(w => w <= 3)} ways of three turns or fewer with it down; {none} of {withRoom} for whom two metres of the round are open have him keep to none");
        Assert.True(ways.Count >= 120, $"{ways.Count}");
        Assert.True(ways.Count + walked >= 200, $"{ways.Count}, {walked}");
        Assert.InRange(ways.Max(), 1, 130);
        Assert.Equal(0, none);
        Assert.True(open >= ways.Count * 9 / 10, $"{open} of {ways.Count}");
        Assert.InRange(most, 1, 30);
    }

    // How long the longest stretch of the round is from which it stands in the open, asked each 10 cm.
    private static int OpensFor(OpponentOther it)
    {
        var (longest, run) = (0, 0);
        var isOpen = Enumerable.Range(0, 1_260).Select(i => CoversIt(RoundWalk.At(Round, RoundWalk.Step(Round, default, i * 10, back: false, stopsAtPosts: false)), it) == Covered.Open).ToArray();
        for (var i = 0; i < 2 * isOpen.Length; i++)
        {
            run = isOpen[i % isOpen.Length] ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        return (longest - 1) * 10;
    }

    // In the yard, 30 to 100 cm from one of its things and in none.
    private static OpponentOther BesideAThing(Dice dice)
    {
        while (true)
        {
            var on = Covers.Things[dice.Next(0, 7)].On;
            var it = Other(dice.Next(on.MinXCm - 100, on.MaxXCm + 100) - Round.MiddleXCm, dice.Next(on.MinZCm - 100, on.MaxZCm + 100) - Round.MiddleZCm);
            if (!Covers.Things.Any(t => it.XCm > t.On.MinXCm - 30 && it.XCm < t.On.MaxXCm + 30 && it.ZCm > t.On.MinZCm - 30 && it.ZCm < t.On.MaxZCm + 30))
            {
                return it;
            }
        }
    }

    private static bool IsComing(Played watch) => watch.Memory.Cover.ComesTo is not null;

    // What covers the other against him.
    private static Covered FromHim(Played watch, OpponentOther it) => CoversIt((watch.Self.XCm, watch.Self.ZCm), it);

    private static Covered CoversIt((int XCm, int ZCm) from, OpponentOther it) => Covers.Of(from.XCm, from.ZCm, it.XCm, it.ZCm);

    // Held in a place until he sets out from there.
    private static Played Coming(RoundSpot from, OpponentOther it, OpponentFigures? figures = null)
    {
        var watch = InAFight(from, it, figures ?? Comes);
        watch.StandAt(RoundWalk.At(Round, from));
        watch.IsHeld = true;
        watch.Until(() => IsComing(watch), it);
        watch.IsHeld = false;
        return watch;
    }

    private static void ComesRound(Played watch, OpponentOther it)
    {
        watch.Until(() => IsComing(watch), it);
        watch.Until(() => !IsComing(watch), it);
    }
}
