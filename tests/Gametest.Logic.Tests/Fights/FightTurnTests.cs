using Gametest.Logic.Fights;
using static Gametest.Logic.Tests.ThrowAssert;

namespace Gametest.Logic.Tests.Fights;

public class FightTurnTests
{
    private const ulong Seed = 20_261_226;
    private const FightAbility Burst = FightAbility.ControlledBurst;
    private const FightAbility Fire = FightAbility.CoveringFire;
    private const FightAbility Pulse = FightAbility.CoolingPulse;

    // How long whoever a heavy hits only walks, and is let be after it.
    private const uint Walks = 15;
    private const uint Rests = 12;

    private static readonly FightFigures F = FightTestFigures.Ours;

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    public void TwoWhoPressInTheSameTurnBothHit(int first, int second)
    {
        var two = Two();
        foreach (var he in two.People.Values)
        {
            (he.SuitTenths, he.BodyTenths) = (0, 200);
        }

        var told = two.Run(101, new(first, Burst), new(second, Burst));

        Assert.True(two.One.IsDown);
        Assert.True(two.Other.IsDown);
        Assert.Equal((0, 0), (two.One.BodyTenths, two.Other.BodyTenths));
        Assert.Equal(4, told.Count);
        Assert.Equal(new FightEvent(101, first, 1, FightEventKind.Went, Burst, At: second, HarmTenths: 210, Heft: FightHeft.Hit), told[0]);
        Assert.Equal(new FightEvent(101, second, 1, FightEventKind.Went, Burst, At: first, HarmTenths: 210, Heft: FightHeft.Hit), told[1]);
        Assert.Contains(new FightEvent(101, first, 2, FightEventKind.Fell), told);
        Assert.Contains(new FightEvent(101, second, 2, FightEventKind.Fell), told);
    }

    [Fact]
    public void HeFallsOnceHoweverManyHitHim()
    {
        var two = Two();
        var third = two.Join(3, marks: 2);
        (two.Other.SuitTenths, two.Other.BodyTenths) = (100, 100);

        var told = two.Run(101, new(1, Burst), new(3, Burst));

        Assert.Equal(new FightEvent(101, 2, 1, FightEventKind.Fell), Assert.Single(told, e => e.Who == 2));
        Assert.Equal((0, 0), (two.Other.SuitTenths, two.Other.BodyTenths));
        Assert.Equal((1u, 1u), (two.One.Told, third.Told));
    }

    // The suit takes 130 of the 210, and the rest goes on into the body.
    [Fact]
    public void AHitTakesTheSuitFirst()
    {
        var two = Two();
        two.Other.SuitTenths = 130;
        two.Run(101, new FightPress(1, Burst));
        Assert.Equal((0, 420), (two.Other.SuitTenths, two.Other.BodyTenths));
        Assert.Equal((2000, 500), (two.One.SuitTenths, two.One.BodyTenths));
    }

    [Fact]
    public void APressEachPauseAndNotSooner()
    {
        var two = Two();
        var went = new List<uint>();
        var refused = 0;
        for (var turn = 101u; turn <= 130; turn++)
        {
            var told = Assert.Single(two.Run(turn, new FightPress(1, Burst)));
            if (told.Kind == FightEventKind.Went)
            {
                went.Add(turn);
            }
            else
            {
                Assert.Equal(new FightEvent(turn, 1, told.Number, FightEventKind.Refused, Burst, Why: FightRefusal.Pause), told);
                refused++;
            }
        }

        Assert.Equal([101, 111, 121], went);
        Assert.Equal(27, refused);
    }

    [Fact]
    public void OneActionAndOneReplyATurn()
    {
        var two = Two();
        var told = two.Run(101, new(1, Burst), new(1, Burst), new(1, Pulse), new(1, Pulse));
        Assert.Equal(
            [
                new FightEvent(101, 1, 1, FightEventKind.Went, Burst, At: 2, HarmTenths: 210, Heft: FightHeft.Hit),
                new FightEvent(101, 1, 2, FightEventKind.Refused, Burst, Why: FightRefusal.Pause),
                new FightEvent(101, 1, 3, FightEventKind.Went, Pulse),
                new FightEvent(101, 1, 4, FightEventKind.Refused, Pulse, Why: FightRefusal.Pause),
            ],
            told);
        Assert.Equal((111u, 109u), (two.One.ActsFrom, two.One.RepliesFrom));
        Assert.Equal((101u, 191u), (two.One.ReadyFrom(Burst), two.One.ReadyFrom(Pulse)));
    }

    // It cools by 30 first. The shot is worth what the heat before both and its own make it, 7900 in the first two rows, and never
    // what the pulse makes it. The two are added before anything is held within 0 and full.
    [Theory]
    [InlineData(7030, Burst, Pulse, 155, 5900)] // 155.4
    [InlineData(7030, Pulse, Burst, 155, 5900)]
    [InlineData(130, Burst, Pulse, 210, 0)]
    [InlineData(130, Pulse, Burst, 210, 0)]
    public void ShotAndPulseInOneTurnAreOneSum(int heat, FightAbility first, FightAbility second, int harm, int after)
    {
        var two = Two();
        two.One.Heat = heat;
        var told = two.Run(101, new(1, first), new(1, second));
        Assert.Equal(harm, Assert.Single(told, e => e.Ability == Burst).HarmTenths);
        Assert.Equal(after, two.One.Heat);
    }

    // As on the page the owner tried: the heat of the shot comes first, and then its harm. It cools by 30 a turn before that.
    [Theory]
    [InlineData(Burst, 3_130, 210, 4_000)]   // its own heat takes it to the limit and not over
    [InlineData(Burst, 4_630, 189, 5_500)]   // it would be 201.6 at the 4600 he had before it
    [InlineData(Burst, 10_000, 126, 10_000)] // no hotter than full
    [InlineData(Fire, 3_710, 867, 6_000)]    // it goes at 3500, under the limit: 866.67
    public void AShotFeelsTheHeatItMakes(FightAbility ability, int heat, int harm, int after)
    {
        var two = Two();
        two.One.Heat = heat;
        var told = two.Run(101, new FightPress(1, ability));
        if (ability == Fire)
        {
            told = two.Run(107);
        }

        Assert.Equal((FightEventKind.Went, harm), (told[^1].Kind, told[^1].HarmTenths));
        Assert.Equal(after, two.One.Heat);
    }

    [Fact]
    public void AHeavyGoesWhenItsAimIsDone()
    {
        var two = Two();
        Assert.Equal([new FightEvent(101, 1, 1, FightEventKind.Began, Fire, Until: 107)], two.Run(101, new FightPress(1, Fire)));
        Assert.Equal((Fire, 101u, 107u), (two.One.Aims, two.One.AimsFrom, two.One.GoesAt));
        for (var turn = 102u; turn <= 106; turn++)
        {
            Assert.Empty(two.Run(turn));
        }

        Assert.Equal((0, 0u), (two.One.Heat, two.One.ShowsUntil));
        Assert.Equal([new FightEvent(107, 1, 2, FightEventKind.Went, Fire, At: 2, HarmTenths: 1000, Heft: FightHeft.Hit)], two.Run(107));
        Assert.Equal((2500, 147u), (two.One.Heat, two.One.ShowsUntil));
        Assert.Equal((117u, 156u), (two.One.ActsFrom, two.One.ReadyFrom(Fire)));
        Assert.Null(two.One.Aims);
        Assert.Empty(two.Run(108));
    }

    [Fact]
    public void AReplyDoesNotDisturbTheAim()
    {
        var two = Two();
        two.Run(101, new FightPress(1, Fire));
        Assert.Equal([new FightEvent(103, 1, 2, FightEventKind.Went, Pulse)], two.Run(103, new FightPress(1, Pulse)));
        Assert.Equal((117u, 0u), (two.One.ActsFrom, two.One.ShowsUntil));
        Assert.Equal([new FightEvent(107, 1, 3, FightEventKind.Went, Fire, At: 2, HarmTenths: 1000, Heft: FightHeft.Hit)], two.Run(107));
    }

    [Fact]
    public void AStepBreaksTheAim()
    {
        var two = Two();
        two.One.Movement = Movement.Walking;
        two.Run(101, new FightPress(1, Fire));
        Assert.Empty(two.Run(101)); // the same turn again: the step he pressed it in breaks nothing
        two.One.Movement = Movement.Still;
        Assert.Empty(two.Run(103));
        two.One.Movement = Movement.Walking;

        Assert.Equal([new FightEvent(104, 1, 2, FightEventKind.Broke, Fire)], two.Run(104));
        Assert.Equal(750, two.One.Heat);
        Assert.Equal((111u, 137u, 0u), (two.One.ActsFrom, two.One.ReadyFrom(Fire), two.One.ShowsUntil));
        Assert.Null(two.One.Aims);

        two.One.Movement = Movement.Still;
        Assert.Empty(two.Run(107));
    }

    [Fact]
    public void AStepInTheTurnTheAimIsDoneBreaksIt()
    {
        var two = Two();
        two.Run(101, new FightPress(1, Fire));
        two.One.Movement = Movement.Walking;
        Assert.Equal([new FightEvent(107, 1, 2, FightEventKind.Broke, Fire)], two.Run(107));
        Assert.Equal((2000, 111u, 140u), (two.Other.SuitTenths, two.One.ActsFrom, two.One.ReadyFrom(Fire)));
    }

    // He has stood his time out. That the server left out the turn in which the shot was to go is no fault of his.
    [Theory]
    [InlineData(Movement.Walking)]
    [InlineData(Movement.Running)]
    public void AStepAfterTheTurnTheAimWasDoneInBreaksNothing(Movement goesOn)
    {
        var two = Two();
        two.Run(101, new FightPress(1, Fire));
        Assert.Empty(two.Run(106));
        two.One.Movement = goesOn;
        Assert.Equal([new FightEvent(108, 1, 2, FightEventKind.Went, Fire, At: 2, HarmTenths: 1000, Heft: FightHeft.Hit)], two.Run(108));
        Assert.Equal((2500, 117u, 156u), (two.One.Heat, two.One.ActsFrom, two.One.ReadyFrom(Fire)));
        Assert.Null(two.One.Aims);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AHeavyThatGetsNowhereCostsHalf(bool gone)
    {
        var two = Two();
        two.Run(101, new FightPress(1, Fire));
        if (gone)
        {
            two.People.Remove(2);
        }
        else
        {
            two.Ground.Gets[(1, 2)] = 0;
        }

        Assert.Equal([new FightEvent(107, 1, 2, FightEventKind.Stopped, Fire)], two.Run(107));
        Assert.Equal((750, 147u), (two.One.Heat, two.One.ShowsUntil));
        Assert.Equal((117u, 140u), (two.One.ActsFrom, two.One.ReadyFrom(Fire)));
        Assert.Null(two.One.Aims);
        Assert.Equal((2000, 500), (two.Other.SuitTenths, two.Other.BodyTenths));
    }

    // He marks another in the middle of it: it begins over at that one, for the whole of its time, and nobody is hit without it. It costs him no
    // heat, and he waits for the pause and the recovery as if he had pressed now.
    [Theory]
    [InlineData(102)]
    [InlineData(106)]
    [InlineData(107)] // the turn it was done in
    [InlineData(109)] // and after it, where the server left that turn out
    public void AnotherOneMarkedBeginsTheAimOver(uint turn)
    {
        var two = Two();
        two.Join(3, marks: 1);
        two.Run(101, new FightPress(1, Fire));
        Assert.Equal(2, two.One.AimsAt);
        two.One.Mark(3);

        Assert.Equal([new FightEvent(turn, 1, 2, FightEventKind.BeganOver, Fire, At: 3, Until: turn + 6)], two.Run(turn));
        Assert.Equal((Fire, turn, turn + 6, 3), (two.One.Aims, two.One.AimsFrom, two.One.GoesAt, two.One.AimsAt));
        Assert.Equal((0, turn + 16, turn + 55, 0u), (two.One.Heat, two.One.ActsFrom, two.One.ReadyFrom(Fire), two.One.ShowsUntil));
        for (var on = turn + 1; on < turn + 6; on++)
        {
            Assert.Empty(two.Run(on));
        }

        var went = Assert.Single(two.Run(turn + 6));
        Assert.Equal((FightEventKind.Went, 3u, 3), (went.Kind, went.Number, went.At));
        Assert.Equal((2_000, 500), (two.Other.SuitTenths, two.Other.BodyTenths));
        Assert.InRange(two.People[3].SuitTenths, 0, 1_999);
        Assert.Equal((null, 0, 2_500), (two.One.Aims, two.One.AimsAt, two.One.Heat));
    }

    // The same one once more is no other, nor is he when the mark was let go of, or was another's, between two turns: nobody was told otherwise.
    [Theory]
    [InlineData(2)]
    [InlineData(null)]
    [InlineData(3)]
    public void TheSameOneMarkedAgainBeginsNothingOver(int? between)
    {
        var two = Two();
        two.Join(3, marks: 1);
        two.Run(101, new FightPress(1, Fire));
        two.One.Mark(between);
        if (between == 2)
        {
            Assert.Empty(two.Run(103));
        }

        Assert.Equal((2, 107u), (two.One.AimsAt, two.One.GoesAt));
        two.One.Mark(2);
        Assert.Empty(two.Run(106));
        var went = Assert.Single(two.Run(107));
        Assert.Equal((FightEventKind.Went, 2), (went.Kind, went.At));
    }

    // Whoever has marked nobody in a turn that was run has let go of the one he aimed at, who has been told so: it begins over at him too. As late as the turn
    // it is done in he has the whole of it.
    [Theory]
    [InlineData(102, 103)]
    [InlineData(102, 107)]
    [InlineData(106, 107)]
    public void TheSameOneMarkedAgainAfterATurnWithNobodyBeginsItOver(uint nobody, uint again)
    {
        var two = Two();
        two.Run(101, new FightPress(1, Fire));
        two.One.Mark(null);
        Assert.Empty(two.Run(nobody));
        Assert.Equal((Fire, 0, 107u), (two.One.Aims, two.One.AimsAt, two.One.GoesAt));
        two.One.Mark(2);
        Assert.Equal([new FightEvent(again, 1, 2, FightEventKind.BeganOver, Fire, At: 2, Until: again + 6)], two.Run(again));
        Assert.Equal((0, again + 16, again + 55), (two.One.Heat, two.One.ActsFrom, two.One.ReadyFrom(Fire)));
        Assert.Empty(two.Run(again + 5));
        Assert.Equal((2_000, 0u), (two.Other.SuitTenths, two.Other.OnlyWalksUntil));
        Assert.Equal((FightEventKind.Went, 2), Assert.Single(two.Run(again + 6)) is var went ? (went.Kind, went.At) : default);
    }

    // Behind cover, or not seen at all, he is marked still, and it is the same aim.
    [Theory]
    [InlineData(FightSight.Still)]
    [InlineData(FightSight.Gone)]
    public void AMarkBehindCoverBeginsNothingOver(FightSight sight)
    {
        var two = Two();
        two.Run(101, new FightPress(1, Fire));
        two.Ground.Sees[(1, 2)] = sight;
        Assert.Empty(two.Run(103));
        Assert.Empty(two.Run(104));
        two.Ground.Sees.Clear();
        Assert.Empty(two.Run(105));
        Assert.Equal((2, 107u, 156u), (two.One.AimsAt, two.One.GoesAt, two.One.ReadyFrom(Fire)));
        Assert.Equal(FightEventKind.Went, Assert.Single(two.Run(107)).Kind);
    }

    // Nobody is marked for a while, and then another: it begins over then. If nobody is, it is stopped at its time.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhoLetsGoOfHisMarkAimsOnUntilHeMarksAnother(bool marks)
    {
        var two = Two();
        two.Join(3, marks: 1);
        two.Run(101, new FightPress(1, Fire));
        two.One.Mark(null);
        Assert.Empty(two.Run(103));
        Assert.Empty(two.Run(104));
        two.One.Mark(marks ? 3 : null);
        if (marks)
        {
            Assert.Equal([new FightEvent(105, 1, 2, FightEventKind.BeganOver, Fire, At: 3, Until: 111)], two.Run(105));
            Assert.Empty(two.Run(110));
            Assert.Equal((FightEventKind.Went, 3), Assert.Single(two.Run(111)) is var went ? (went.Kind, went.At) : default);
            return;
        }

        Assert.Empty(two.Run(105));
        Assert.Equal([new FightEvent(107, 1, 2, FightEventKind.Stopped, Fire)], two.Run(107));
        Assert.Equal((750, 117u, 140u), (two.One.Heat, two.One.ActsFrom, two.One.ReadyFrom(Fire)));
    }

    // From one to the next and back: each is given the whole of it, and however often he does it he pays no heat. But he waits as long after the last as after
    // any: two heavies never come closer than their recovery.
    [Fact]
    public void EachNewOneIsGivenTheWholeAim()
    {
        var two = Two();
        two.Join(3, marks: 1);
        two.Run(101, new FightPress(1, Fire));
        for (var turn = 106u; turn <= 121; turn += 5)
        {
            var at = turn % 2 == 0 ? 3 : 2;
            two.One.Mark(at);
            var over = Assert.Single(two.Run(turn));
            Assert.Equal(new FightEvent(turn, 1, two.One.Told, FightEventKind.BeganOver, Fire, At: at, Until: turn + 6), over);
        }

        Assert.Equal((0, 2_000, 2_000, 176u), (two.One.Heat, two.Other.SuitTenths, two.People[3].SuitTenths, two.One.ReadyFrom(Fire)));
        Assert.Equal((FightEventKind.Went, 2), Assert.Single(two.Run(127)) is var went ? (went.Kind, went.At) : default);
        Assert.Equal(FightRefusal.Recovers, Assert.Single(two.Run(175, new FightPress(1, Fire))).Why);
        Assert.Equal(FightEventKind.Began, Assert.Single(two.Run(176, new FightPress(1, Fire))).Kind);
    }

    // A step breaks the aim that he has: the first in the turn he marks another, and the new one after it. What it costs is the same.
    [Theory]
    [InlineData(103, 111u, 136u)]
    [InlineData(105, 113u, 138u)]
    public void AStepBreaksAnAimThatIsBegunOverToo(uint step, uint acts, uint ready)
    {
        var two = Two();
        two.Join(3, marks: 1);
        two.Run(101, new FightPress(1, Fire));
        two.One.Mark(3);
        if (step > 103)
        {
            Assert.Equal(FightEventKind.BeganOver, Assert.Single(two.Run(103)).Kind);
        }

        two.One.Movement = Movement.Walking;
        Assert.Equal(FightEventKind.Broke, Assert.Single(two.Run(step)).Kind);
        Assert.Equal((null, 750, acts, ready), (two.One.Aims, two.One.Heat, two.One.ActsFrom, two.One.ReadyFrom(Fire)));
        two.One.Movement = Movement.Still;
        Assert.Empty(two.Run(110));
    }

    // Where chance may take all of a hit away, one that gets there and is worth nothing has gone all the same.
    [Fact]
    public void AThrowOfNothingStopsNoHeavy()
    {
        var wild = F with { HarmVariesPerMille = 1000 };
        var goes = 107u;
        while (FightChance.Of(Seed, goes, 1, Fire, wild) != 0)
        {
            goes++;
        }

        var two = Two(wild);
        two.Run(goes - 6, new FightPress(1, Fire));
        Assert.Equal([new FightEvent(goes, 1, 2, FightEventKind.Went, Fire, At: 2)], two.Run(goes));
        Assert.Equal((2500, goes + 49), (two.One.Heat, two.One.ReadyFrom(Fire)));
    }

    [Fact]
    public void AQuickShotThatGetsNowhereCostsAll()
    {
        var two = Two();
        two.Ground.Gets[(1, 2)] = 0;
        Assert.Equal([new FightEvent(101, 1, 1, FightEventKind.Went, Burst, At: 2)], two.Run(101, new FightPress(1, Burst)));
        Assert.Equal((900, 111u, 141u), (two.One.Heat, two.One.ActsFrom, two.One.ShowsUntil));
        Assert.Equal((2000, 10_000), (two.Other.SuitTenths, two.Other.Lock));
    }

    // Half a shot from one whose lock has grown to a half: 210 x 0.5 x 0.5 is 52.5.
    [Fact]
    public void WhatGetsThereAndTheLockAreInTheHarm()
    {
        var two = Two();
        two.One.Lock = 4_800;
        two.Ground.Gets[(1, 2)] = 500;
        Assert.Equal(53, Assert.Single(two.Run(101, new FightPress(1, Burst))).HarmTenths);
    }

    // The heat that counts is what he had before his pulse in the same turn.
    [Fact]
    public void AHeavyDoesMoreToOneOverheated()
    {
        var two = Two();
        two.Other.Heat = 6_210;
        two.Run(101, new FightPress(1, Fire));
        var told = two.Run(107, new FightPress(2, Pulse));
        Assert.Equal(1250, Assert.Single(told, e => e.Who == 1).HarmTenths);
        Assert.Equal((750, 4_000), (two.Other.SuitTenths, two.Other.Heat));
    }

    [Fact]
    public void AHitCostsLockOnTheShooterAlone()
    {
        var two = Two();
        two.Run(101, new FightPress(1, Burst));
        Assert.Equal((10_000, 8_950), (two.One.Lock, two.Other.Lock));

        two = Two();
        two.Join(3, marks: 1);
        two.Other.Mark(3);
        two.Other.Lock = FightLock.Full;
        two.Run(101, new FightPress(1, Burst));
        Assert.Equal((1790, 10_000), (two.Other.SuitTenths, two.Other.Lock));
    }

    [Fact]
    public void AShotShowsHim()
    {
        var two = Two();
        two.Run(101, new FightPress(1, Burst));
        for (var turn = 102u; turn <= 141; turn++)
        {
            two.Other.Lock = 0;
            two.Run(turn);
            Assert.Equal((turn, turn <= 140 ? 800 : 200), (turn, two.Other.Lock));
        }
    }

    // Each lock goes by its own sight, and the ground is asked no more than it must.
    [Fact]
    public void ALockGoesByItsOwnSight()
    {
        var two = Two();
        (two.One.Lock, two.Other.Lock) = (5_000, 5_000);
        two.Ground.Sees[(1, 2)] = FightSight.Still;
        two.Ground.Sees[(2, 1)] = FightSight.Gone;
        two.Run(101, new(1, Burst), new(2, Burst));
        Assert.Equal((2, 1), (two.One.Marked, two.Other.Marked));
        Assert.Equal((5_000, 0), (two.One.Lock, two.Other.Lock));
        Assert.Equal((2, 2), (two.Ground.Locks, two.Ground.Shots));
    }

    // The first turn he is hidden in counts. The tests' figure is 25.
    [Fact]
    public void TheLockOnOneHiddenIsLostWhenItsTimeIsOutAndTheMarkIsKept()
    {
        var two = HiddenIn(101);
        for (var turn = 102u; turn <= 125; turn++)
        {
            two.Run(turn);
            Assert.Equal((turn, 5_000), (turn, two.One.Lock));
        }

        two.Run(126);
        Assert.Equal((2, 0), (two.One.Marked, two.One.Lock));
        two.Ground.Sees.Clear();
        two.Run(127);
        Assert.Equal((2, 200), (two.One.Marked, two.One.Lock));
    }

    [Fact]
    public void OneTurnInSightBeginsTheCountAnew()
    {
        var two = HiddenIn(101);
        two.Run(125);
        two.Ground.Sees.Clear();
        two.Run(126);
        Assert.Equal(5_200, two.One.Lock);
        two.Ground.Sees[(1, 2)] = FightSight.Still;
        two.Run(127);
        two.Run(151);
        Assert.Equal(5_200, two.One.Lock);
        two.Run(152);
        Assert.Equal(0, two.One.Lock);
    }

    // It is counted by the numbers of the turns: those that were left out count, but not from before he was found hidden, and one that
    // comes twice is one.
    [Fact]
    public void HowLongOneIsHiddenIsCountedByTheTurnsNumbers()
    {
        var two = HiddenIn(180);
        Assert.Equal(5_000, two.One.Lock);
        for (var again = 0; again < 40; again++)
        {
            two.Run(180);
        }

        Assert.Equal(5_000, two.One.Lock);
        two.Run(204);
        Assert.Equal(5_000, two.One.Lock);
        two.Run(230);
        Assert.Equal(0, two.One.Lock);
    }

    // A hit takes of it meanwhile, and what is left stands as still.
    [Fact]
    public void AHitCostsALockThatStandsStill()
    {
        var two = HiddenIn(101);
        two.Run(102, new FightPress(2, Burst));
        two.Run(103);
        Assert.Equal(5_000 - (210 * 5), two.One.Lock);
    }

    // Over to another server, or after the turns were begun anew.
    [Fact]
    public void HowLongOneHasBeenHiddenGoesAlong()
    {
        var two = HiddenIn(101);
        two.Run(110);
        Assert.Equal(101u, two.One.Save().HiddenSince);
        two.People[1] = Fighter.From(1, two.One.Save(), F, 112);
        two.Run(125);
        Assert.Equal(5_000, two.People[1].Lock);
        two.Run(126);
        Assert.Equal((2, 0), (two.People[1].Marked, two.People[1].Lock));

        two.People[1] = Fighter.From(1, two.One.Save() with { HiddenSince = 50_000 }, F, 200);
        Assert.Equal(200u, two.People[1].HiddenSince);

        // Who has marked nobody, or another than then, has nobody hidden from him.
        Assert.Equal(0u, Fighter.From(1, two.One.Save() with { Marked = 0 }, F, 200).HiddenSince);
        two.One.Mark(3);
        Assert.Equal(0u, two.One.HiddenSince);
    }

    [Fact]
    public void SkippedTurnsCount()
    {
        var two = Walked();
        Assert.Equal((2_850, 4_000, 105u), (two.One.Heat, two.One.Lock, two.One.Reckoned));
    }

    // His time goes on while he lies, or his first turn on his feet would give the lock all of it at once. His heat stands.
    [Fact]
    public void ALockGathersNothingFromTheTimeHeLayDown()
    {
        var two = Two();
        (two.Other.Heat, two.Other.BodyTenths) = (5_000, 0);
        two.Other.Mark(null);
        two.Run(101);
        two.Run(200);
        Assert.Equal((5_000, 200u), (two.Other.Heat, two.Other.Reckoned));

        two.Other.BodyTenths = 500;
        two.Other.Mark(1);
        two.Run(201);
        Assert.Equal((4_970, 200), (two.Other.Heat, two.Other.Lock));
    }

    // The pause is counted from when the heavy was to go, not from when it did.
    [Theory]
    [InlineData(116, false)]
    [InlineData(117, true)]
    public void AfterAStallAsLongAsThePauseAQuickShotGoesWithTheLateHeavy(uint next, bool goes)
    {
        var two = Two();
        two.Run(101, new FightPress(1, Fire));
        var told = two.Run(next, new FightPress(1, Burst));
        Assert.Equal([(FightEventKind.Went, Fire), (goes ? FightEventKind.Went : FightEventKind.Refused, Burst)], told.Select(e => (e.Kind, e.Ability!.Value)));
    }

    [Theory]
    [InlineData(105)]
    [InlineData(103)]
    public void ATurnThatComesAgainAddsNothing(uint again)
    {
        var two = Walked();
        two.Run(again);
        Assert.Equal((2_850, 4_000, 105u), (two.One.Heat, two.One.Lock, two.One.Reckoned));
        Assert.Equal(FightEventKind.Went, Assert.Single(two.Run(again, new FightPress(1, Burst))).Kind);
        Assert.Equal((3_750, 4_000, 105u), (two.One.Heat, two.One.Lock, two.One.Reckoned));
        two.Run(106);
        Assert.Equal((3_720, 4_800, 106u), (two.One.Heat, two.One.Lock, two.One.Reckoned));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ALockGoesWithItsTarget(bool falls)
    {
        var two = Two();
        if (falls)
        {
            (two.Other.SuitTenths, two.Other.BodyTenths) = (0, 200);
            two.Run(101, new FightPress(1, Burst));
            Assert.Equal((2, 10_000), (two.One.Marked, two.One.Lock));
            Assert.Null(two.Other.Marked);
            Assert.Equal(0, two.Other.Lock);
        }
        else
        {
            two.People.Remove(2);
        }

        Assert.Empty(two.Run(102));
        Assert.Null(two.One.Marked);
        Assert.Equal(0, two.One.Lock);
    }

    [Fact]
    public void JunkStopsNobody()
    {
        var two = Two();
        var told = two.Run(101, new(1, (FightAbility)99), new(77, Burst), new(2, Burst));
        Assert.Equal(
            [
                new FightEvent(101, 1, 1, FightEventKind.Refused, (FightAbility)99, Why: FightRefusal.NoSuchAbility),
                new FightEvent(101, 2, 1, FightEventKind.Went, Burst, At: 1, HarmTenths: 210, Heft: FightHeft.Hit),
            ],
            told);
    }

    [Fact]
    public void OneWhoIsDownDoesNothing()
    {
        var two = Two();
        two.Other.Heat = 3_000;
        (two.Other.SuitTenths, two.Other.BodyTenths) = (0, 200);
        two.Run(101, new FightPress(2, Fire));
        Assert.Equal(2, two.Run(103, new FightPress(1, Burst)).Count);
        Assert.Null(two.Other.Aims);
        Assert.Equal(2_910, two.Other.Heat);

        Assert.Equal([new FightEvent(104, 2, 3, FightEventKind.Refused, Pulse, Why: FightRefusal.Down)], two.Run(104, new FightPress(2, Pulse)));
        Assert.Empty(two.Run(107));
        Assert.Equal((2_910, 2000), (two.Other.Heat, two.One.SuitTenths));
    }

    // What he does in the turn he falls in counts, and once only.
    [Fact]
    public void TheHeatOfHisLastTurnIsAddedOnce()
    {
        var two = Two();
        (two.Other.SuitTenths, two.Other.BodyTenths) = (0, 200);
        two.Run(101, new(1, Burst), new(2, Burst));
        Assert.Equal((900, 1790), (two.Other.Heat, two.One.SuitTenths));
        two.Run(102);
        Assert.Equal((900, 870), (two.Other.Heat, two.One.Heat));
    }

    // Each presses twice a turn, and each press has its answer. The heavy of 2 goes once, and then he falls.
    [Fact]
    public void TheNumbersRunWithoutAGap()
    {
        var two = Two();
        two.Other.SuitTenths = 0;
        var numbers = new Dictionary<int, uint> { [1] = 0, [2] = 0 };
        for (var turn = 101u; turn <= 160; turn++)
        {
            foreach (var told in two.Run(turn, new(1, Burst), new(2, Fire), new(2, Pulse), new(1, Fire)))
            {
                Assert.Equal(++numbers[told.Who], told.Number);
            }
        }

        Assert.Equal((120u, 122u), (numbers[1], numbers[2]));
        Assert.Equal((120u, 122u), (two.One.Told, two.Other.Told));
    }

    [Fact]
    public void TheListIsTheCallers()
    {
        var two = Two();
        var before = new FightEvent(7, 7, 7, FightEventKind.Fell);
        var events = new List<FightEvent> { before };
        two.Turn.Run(101, two.People, [new FightPress(1, Pulse)], two.Ground, events);
        Assert.Equal([before, new FightEvent(101, 1, 1, FightEventKind.Went, Pulse)], events);
    }

    [Fact]
    public void TheThrowIsInTheHarm()
    {
        var varied = F with { HarmVariesPerMille = 350 };
        var harms = Harms(Seed);
        for (var i = 0; i < harms.Length; i++)
        {
            var gets = FightShare.Whole.Times(1000).Times(FightChance.Of(Seed, Shot(i), 1, Burst, varied));
            Assert.Equal(FightHarm.Of(varied.Of(Burst)!, FightLock.Full, 0, 0, gets, varied), harms[i]);
        }

        Assert.True(harms.Distinct().Count() > 1);
        Assert.NotEqual(harms, Harms(Seed + 1));

        static uint Shot(int i) => 101 + (10 * (uint)i);

        int[] Harms(ulong seed)
        {
            var two = Two(varied, seed);
            var harms = new int[50];
            for (var i = 0; i < harms.Length; i++)
            {
                (two.One.Heat, two.Other.SuitTenths) = (0, 2000);
                harms[i] = Assert.Single(two.Run(Shot(i), new FightPress(1, Burst))).HarmTenths;
            }

            return harms;
        }
    }

    // The same throws from one with a full lock and one with a tenth of it: a tenth of the harm, and the same hefts.
    [Fact]
    public void TheHeftIsThatOfTheThrowAndNotOfTheHarm()
    {
        var varied = F with { HarmVariesPerMille = 350, LockGrowsSlow = 0 };
        var (full, tenth) = (Shots(10_000), Shots(1_000));
        Assert.Equal(full.Select(e => e.Heft), tenth.Select(e => e.Heft));
        Assert.All(full, e => Assert.Equal(FightChance.HeftOf(FightChance.Of(Seed, e.Turn, 1, Burst, varied), varied), e.Heft));
        Assert.Equal([FightHeft.Graze, FightHeft.Hit, FightHeft.Bite], full.Select(e => e.Heft).Distinct().Order());
        Assert.All(full.Zip(tenth), pair => Assert.InRange(pair.First.HarmTenths - (10 * pair.Second.HarmTenths), -5, 5));

        List<FightEvent> Shots(int lockThen)
        {
            var two = Two(varied);
            var shots = new List<FightEvent>();
            for (var turn = 101u; turn <= 401; turn += 10)
            {
                (two.One.Heat, two.One.Lock, two.Other.SuitTenths) = (0, lockThen, 2000);
                shots.Add(Assert.Single(two.Run(turn, new FightPress(1, Burst))));
            }

            return shots;
        }
    }

    // Neither one that is stopped on its way nor one that is worth less than half a tenth. The least that is worth one has.
    [Fact]
    public void NothingThatGotThereHasNoHeft()
    {
        var two = Two();
        two.Ground.Gets[(1, 2)] = 0;
        Assert.Equal([new FightEvent(101, 1, 1, FightEventKind.Went, Burst, At: 2, HarmTenths: 0, Heft: FightHeft.None)], two.Run(101, new FightPress(1, Burst)));

        two = Two();
        two.Ground.Sees[(1, 2)] = FightSight.Gone;
        Assert.Equal([new FightEvent(101, 1, 1, FightEventKind.Went, Burst, At: 2, HarmTenths: 0, Heft: FightHeft.None)], two.Run(101, new FightPress(1, Burst)));

        foreach (var (lockThen, harm, heft) in new[] { (23, 0, FightHeft.None), (24, 1, FightHeft.Hit) })
        {
            two = Two(F with { LockGrowsSlow = 0 });
            two.One.Lock = lockThen;
            Assert.Equal([new FightEvent(101, 1, 1, FightEventKind.Went, Burst, At: 2, HarmTenths: harm, Heft: heft)], two.Run(101, new FightPress(1, Burst)));
        }
    }

    // His own server takes it from him. Here one is told what the shot was worth, and no more.
    [Fact]
    public void WhoStandsElsewhereIsNotHarmedHere()
    {
        var two = Two();
        var stand = Fighter.Elsewhere(2, F);
        two.People[2] = stand;
        (stand.SuitTenths, stand.BodyTenths) = (0, 200);

        Assert.Equal([new FightEvent(101, 1, 1, FightEventKind.Went, Burst, At: 2, HarmTenths: 210, Heft: FightHeft.Hit)], two.Run(101, new FightPress(1, Burst)));
        Assert.Equal((0, 200, 0u), (stand.SuitTenths, stand.BodyTenths, stand.Told));

        // Nor does he press anything here: his events are numbered where he is.
        Assert.Empty(two.Run(102, new FightPress(2, Pulse)));

        // The lock on him grows by what is seen of him, and goes when he is seen to lie.
        two.One.Lock = 0;
        stand.SeenAs(isDown: false, showsUntil: 104);
        two.Run(103);
        Assert.Equal(800, two.One.Lock);
        two.Run(104);
        Assert.Equal(1_000, two.One.Lock);
        stand.SeenAs(isDown: true, showsUntil: 0);
        two.Run(105);
        Assert.Null(two.One.Marked);
    }

    // The same hit twice over: once from a shot in the turn, and once told by another server after it. The one hit takes aim.
    [Theory]
    [InlineData(2000, 500, 1, false)]
    [InlineData(2000, 500, 3, false)]
    [InlineData(130, 500, 1, false)]
    [InlineData(0, 500, 1, false)]
    [InlineData(0, 211, 1, false)]
    [InlineData(0, 210, 1, true)]
    [InlineData(50, 100, 3, true)]
    public void AHitFromElsewhereIsTakenAsOneFromHere(int suit, int body, int marks, bool falls)
    {
        var (here, there) = (Before(), Before());
        var shot = here.Run(103, new FightPress(1, Burst));
        Assert.Equal(210, shot[0].HarmTenths);

        var told = there.Run(103);
        Assert.Empty(told);
        there.Turn.Take(103, there.Other, 1, 210, Burst, told);

        Assert.Equal(shot[1..], told);
        Assert.Equal(falls ? [new FightEvent(103, 2, 2, FightEventKind.Fell)] : [], told);
        Assert.Equal(State(here.Other), State(there.Other));
        Assert.Equal(falls, there.Other.IsDown);

        // He lies already: a second one makes him fall no more.
        there.Turn.Take(103, there.Other, 1, 10_000, Burst, told);
        there.Turn.Take(103, there.Other, 1, 10_000, Burst, told);
        Assert.Equal(new FightEvent(103, 2, 2, FightEventKind.Fell), Assert.Single(told));

        Fight Before()
        {
            var two = Two();
            two.Join(3, marks: 1);
            two.Other.Mark(marks);
            two.Other.Lock = FightLock.Full;
            two.Run(101, new FightPress(2, Fire));
            (two.Other.SuitTenths, two.Other.BodyTenths) = (suit, body);
            return two;
        }

        static object State(Fighter he) => ((he.SuitTenths, he.BodyTenths, he.Heat, he.Lock), (he.Marked, he.Aims, he.GoesAt, he.ActsFrom, he.Told));
    }

    [Fact]
    public void AHitOnNobodyOrBelowNoughtIsRefusedAndOneOnSomebodyElsewhereDoesNothing()
    {
        var two = Two();
        var stand = Fighter.Elsewhere(3, F);
        Named("target", Assert.Throws<ArgumentNullException>(() => two.Turn.Take(101, null!, 1, 10, Burst, [])));
        Named("events", Assert.Throws<ArgumentNullException>(() => two.Turn.Take(101, two.Other, 1, 10, Burst, null!)));
        Named("harmTenths", Assert.Throws<ArgumentOutOfRangeException>(() => two.Turn.Take(101, two.Other, 1, -1, Burst, [])));
        Named("ability", Assert.Throws<ArgumentOutOfRangeException>(() => two.Turn.Take(101, two.Other, 1, 10, (FightAbility)99, [])));
        Assert.Equal(0, two.Turn.Take(101, stand, 1, 5_000, Fire, [])); // he is not here either: nothing is done to him
        Assert.Equal(0u, stand.OnlyWalksUntil);
        Assert.Equal((2000, 500, 2000, 500), (two.Other.SuitTenths, two.Other.BodyTenths, stand.SuitTenths, stand.BodyTenths));
    }

    [Fact]
    public void WhoIsHitByAHeavyOnlyWalks()
    {
        var two = Two();
        two.Run(101, new FightPress(1, Fire));
        two.Run(106);
        Assert.Equal((0u, false), (two.Other.OnlyWalksUntil, two.Other.OnlyWalks(106)));
        two.Run(107);
        Assert.Equal((true, true, false), (two.Other.OnlyWalks(107), two.Other.OnlyWalks(107 + Walks - 1), two.Other.OnlyWalks(107 + Walks)));
        Assert.Equal(0u, two.One.OnlyWalksUntil);
    }

    // A server that has just begun counts its turns from the first: whoever was never slowed waits for no rest.
    [Fact]
    public void WhoWasNeverSlowedIsSlowedInTheFirstTurns()
    {
        var two = Two();
        two.Turn.Take(3, two.Other, 1, 100, Fire, []);
        Assert.Equal(3 + Walks, two.Other.OnlyWalksUntil);
    }

    [Theory]
    [InlineData(107)] // both in one turn
    [InlineData(112)]
    [InlineData(107 + Walks - 1)]
    public void AnotherHitDoesNotMakeItLonger(uint second)
    {
        var two = Two();
        two.Join(3, marks: 2);
        Hit(two, [(1, 107), (3, second)]);
        Assert.Equal((0, 107 + Walks), (two.Other.SuitTenths, two.Other.OnlyWalksUntil));
    }

    // So too when he crossed a border or was saved in between: how long he is let be is reckoned from when his walk ended, and that goes along.
    [Theory]
    [InlineData(Walks, 0, false)]
    [InlineData(Walks + Rests - 1, 0, false)]
    [InlineData(Walks + Rests - 1, 110, false)]
    [InlineData(Walks + Rests - 1, 107 + Walks + 1, false)]
    [InlineData(Walks + Rests, 0, true)]
    [InlineData(Walks + Rests, 107 + Walks + 1, true)]
    public void WhoHasJustBeenSlowedIsLetBe(uint after, uint savedIn, bool anew)
    {
        var two = Two();
        two.Join(3, marks: 2);
        Hit(two, [(1, 107), (3, 107 + after)], savedIn);
        var he = two.People[2];
        Assert.Equal((0, (anew ? 107 + after : 107) + Walks), (he.SuitTenths, he.OnlyWalksUntil));
        Assert.Equal(anew, he.OnlyWalks(107 + after));
    }

    // It is the ability that slows, and not its kind: a heavy without the figure does not, and a quick shot with it does.
    [Fact]
    public void OnlyTheAbilityThatSaysSoSlows()
    {
        var turned = F with
        {
            Abilities = new Dictionary<FightAbility, FightAbilityFigures>(F.Abilities)
            {
                [Fire] = F.Of(Fire)! with { OnlyWalksTurns = 0 },
                [Burst] = F.Of(Burst)! with { OnlyWalksTurns = 7 },
            },
        };
        var two = Two(turned);
        two.Run(101, new FightPress(1, Fire));
        two.Run(107);
        Assert.Equal((1000, 0u), (two.Other.SuitTenths, two.Other.OnlyWalksUntil));
        two.Turn.Take(107, two.Other, 1, 100, Fire, []);
        Assert.Equal((900, 0u), (two.Other.SuitTenths, two.Other.OnlyWalksUntil));

        two.Run(117, new FightPress(1, Burst));
        Assert.Equal(124u, two.Other.OnlyWalksUntil);
    }

    [Fact]
    public void ABurstThatDidNothingSlowsNobody()
    {
        var two = Two();
        two.Ground.Sees[(1, 2)] = FightSight.Gone;
        two.Run(101, new FightPress(1, Fire));
        Assert.Equal([new FightEvent(107, 1, 2, FightEventKind.Went, Fire, At: 2)], two.Run(107));
        two.Turn.Take(107, two.Other, 1, 0, Fire, []);
        Assert.Equal((2000, 0u), (two.Other.SuitTenths, two.Other.OnlyWalksUntil));
    }

    [Fact]
    public void TheLightBurstSlowsNobody()
    {
        var two = Two();
        two.Run(101, new FightPress(1, Burst));
        two.Turn.Take(101, two.Other, 1, 210, Burst, []);
        Assert.Equal((1580, 0u), (two.Other.SuitTenths, two.Other.OnlyWalksUntil));
    }

    // Whoever falls to the shot that would slow him, or while he only walks, has nothing of it left when he stands up.
    [Theory]
    [InlineData(1000)]
    [InlineData(1001)]
    public void WhoFallsOrIsMadeWholeWalksAsHeLikes(int left)
    {
        var two = Two();
        (two.Other.SuitTenths, two.Other.BodyTenths) = (left - 500, 500);
        two.Run(101, new FightPress(1, Fire));
        two.Run(107);
        Assert.Equal((left == 1000, left == 1000 ? 0 : 107 + Walks), (two.Other.IsDown, two.Other.OnlyWalksUntil));
        two.Run(117, new FightPress(1, Burst));
        Assert.Equal((true, 0u), (two.Other.IsDown, two.Other.OnlyWalksUntil));
        two.Turn.Take(118, two.Other, 1, 100, Fire, []); // he lies already
        Assert.Equal(0u, two.Other.OnlyWalksUntil);

        two.Other.Mend(F);
        two.Turn.Take(119, two.Other, 1, 100, Fire, []); // no rest is left either
        Assert.Equal(119 + Walks, two.Other.OnlyWalksUntil);
        two.Other.MakeWhole(F, 119);
        Assert.Equal((0u, false), (two.Other.OnlyWalksUntil, two.Other.OnlyWalks(119)));
    }

    // Only his own server knows how hot he is, so what it is worth to him is reckoned there. He cools by 30 first.
    [Theory]
    [InlineData(Fire, 6_030, 1000)]
    [InlineData(Fire, 6_029, 800)]
    [InlineData(Burst, 6_030, 800)]
    public void AHeavyFromElsewhereDoesMoreToOneOverheated(FightAbility ability, int heat, int worth)
    {
        var two = Two();
        two.Other.Heat = heat;
        two.Run(101);
        Assert.Equal(worth, two.Turn.Take(101, two.Other, 1, 800, ability, []));
        Assert.Equal((2000 - worth, FightLock.Full - (5 * worth)), (two.Other.SuitTenths, two.Other.Lock));
    }

    // What he himself pressed in the same turn neither saves him from it nor brings it on him, as when the one who fires stands here.
    [Theory]
    [InlineData(6_210, Pulse, 1250)]
    [InlineData(5_900, Burst, 1000)]
    [InlineData(10_000, Burst, 1250)]
    public void HisOwnPressInTheSameTurnChangesNothingOfAHeavyFromElsewhere(int heat, FightAbility own, int worth)
    {
        var (here, there) = (Two(), Two());
        (here.Other.Heat, there.Other.Heat) = (heat, heat);
        here.Run(101, new FightPress(1, Fire));
        there.Run(101);
        Assert.Equal(worth, Assert.Single(here.Run(107, new FightPress(2, own)), e => e.Who == 1).HarmTenths);
        there.Run(107, new FightPress(2, own));
        Assert.Equal(worth, there.Turn.Take(107, there.Other, 1, 1000, Fire, []));
        Assert.Equal(
            (here.Other.SuitTenths, here.Other.Heat, here.Other.Lock, here.Other.OnlyWalksUntil),
            (there.Other.SuitTenths, there.Other.Heat, there.Other.Lock, there.Other.OnlyWalksUntil));
    }

    [Theory]
    [InlineData(1001)]
    [InlineData(-1)]
    public void AGroundThatSaysMoreThanAllIsRefused(int gets)
    {
        var two = Two();
        two.Ground.Gets[(1, 2)] = gets;
        Assert.Throws<ArgumentOutOfRangeException>(() => two.Run(101, new(2, Burst), new(1, Burst)));

        // What the turn had not come to is not left for the next: neither the hit on 1 nor the heat of the two.
        two.Ground.Gets[(1, 2)] = 1000;
        Assert.Empty(two.Run(102));
        Assert.Equal((2000, 0, 0), (two.One.SuitTenths, two.One.Heat, two.Other.Heat));
    }

    [Fact]
    public void ATurnOfNothingIsRefused()
    {
        var two = Two();
        Named("people", Assert.Throws<ArgumentNullException>(() => two.Turn.Run(101, null!, [], two.Ground, [])));
        Named("ground", Assert.Throws<ArgumentNullException>(() => two.Turn.Run(101, two.People, [], null!, [])));
        Named("events", Assert.Throws<ArgumentNullException>(() => two.Turn.Run(101, two.People, [], two.Ground, null!)));
        Assert.Equal(100u, two.One.Reckoned);
    }

    // Everything that can happen but a fall, turn after turn. The first two hundred turns are not counted: what is made once is made in them.
    [Fact]
    public void ATurnAllocatesNothing()
    {
        var two = Two(F with { HarmVariesPerMille = 350 });
        FightPress[] presses = [new(1, Burst), new(2, Fire), new(2, Pulse), new(1, (FightAbility)99), new(77, Burst)];
        var events = new List<FightEvent>(64);
        var kinds = new int[7];
        var turn = 100u;
        Fight(200);

        Array.Clear(kinds);
        var before = GC.GetAllocatedBytesForCurrentThread();
        Fight(1000);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.DoesNotContain(0, kinds[1..6]);

        void Fight(int turns)
        {
            for (var i = 0; i < turns; i++)
            {
                turn++;
                (two.One.SuitTenths, two.Other.SuitTenths) = (2000, 2000);
                two.Other.Movement = turn % 80 == 0 ? Movement.Walking : Movement.Still;
                two.Ground.Gets[(2, 1)] = turn % 200 < 100 ? 0 : 700;
                events.Clear();
                if (turn % 10 == 0)
                {
                    GC.Collect(); // what .NET keeps only until the next collection is then built anew, and counted
                }

                two.Turn.Run(turn, two.People, presses, two.Ground, events);
                foreach (var told in events)
                {
                    kinds[(int)told.Kind]++;
                }
            }
        }
    }

    // Hits and falls. The first round is not counted: what is made once is made in it.
    [Fact]
    public void NothingIsAllocatedByAHitFromElsewhere()
    {
        var two = Two();
        var events = new List<FightEvent>(4);
        var (falls, slowed) = (0, 0);
        Take(100);

        (falls, slowed) = (0, 0);
        var before = GC.GetAllocatedBytesForCurrentThread();
        Take(1000);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal((1000, 1000), (falls, slowed));

        void Take(int times)
        {
            for (var i = 0; i < times; i++)
            {
                (two.Other.SuitTenths, two.Other.BodyTenths, two.Other.Heat) = (100, 200, 6_000);
                events.Clear();
                if (i % 100 == 0)
                {
                    GC.Collect(); // what .NET keeps only until the next collection is then built anew, and counted
                }

                two.Turn.Take(101, two.Other, 1, 168, Fire, events); // 210 to one overheated, and he only walks
                slowed += two.Other.OnlyWalksUntil == 116 ? 1 : 0;
                two.Turn.Take(101, two.Other, 1, 210, Burst, events);
                falls += events.Count;
            }
        }
    }

    // Every turn until the last of these heavies has hit, each in the turn it is given. In one of them 2 is saved and read back.
    private static void Hit(Fight two, (int Who, uint In)[] heavies, uint savedIn = 0)
    {
        var aim = (uint)F.Of(Fire)!.AimTurns;
        for (var turn = 101u; turn <= heavies.Max(h => h.In); turn++)
        {
            two.Run(turn, [.. heavies.Where(h => h.In - aim == turn).Select(h => new FightPress(h.Who, Fire))]);
            if (turn == savedIn)
            {
                two.People[2] = Fighter.From(2, two.People[2].Save(), F, turn);
            }
        }
    }

    // 1 is hot and has no lock on 2, who walks; turns 101 and 105 have been, and none between them.
    private static Fight Walked()
    {
        var two = Two();
        (two.One.Heat, two.One.Lock) = (3_000, 0);
        two.Other.Movement = Movement.Walking;
        two.Run(101);
        Assert.Equal((2_970, 800), (two.One.Heat, two.One.Lock));
        two.Run(105);
        return two;
    }

    // Two who stand and have a full lock on each other. All of a shot gets there. They came at turn 100; the first turn is 101.
    private static Fight Two(FightFigures? figures = null, ulong seed = Seed)
    {
        var two = new Fight(figures ?? F, seed);
        two.Join(1, marks: 2);
        two.Join(2, marks: 1);
        return two;
    }

    // The first of them has half a lock, and does not see the other from this turn on.
    private static Fight HiddenIn(uint turn)
    {
        var two = Two();
        two.One.Lock = 5_000;
        two.Ground.Sees[(1, 2)] = FightSight.Still;
        two.Run(turn);
        return two;
    }

    private sealed class Fight(FightFigures figures, ulong seed)
    {
        // Kept, so that one who is taken out can still be looked at.
        private Fighter? _one;
        private Fighter? _other;

        public FightTurn Turn { get; } = new(figures, seed);

        public Dictionary<int, Fighter> People { get; } = [];

        public Open Ground { get; } = new();

        public Fighter One => _one!;

        public Fighter Other => _other!;

        public Fighter Join(int id, int marks)
        {
            var he = new Fighter(id, figures, 100);
            he.Mark(marks);
            he.Lock = FightLock.Full;
            People.Add(id, he);
            (_one, _other) = (_one ?? he, id == 2 ? he : _other);
            return he;
        }

        public List<FightEvent> Run(uint turn, params ReadOnlySpan<FightPress> presses)
        {
            var events = new List<FightEvent>();
            Turn.Run(turn, People, presses, Ground, events);
            return events;
        }
    }

    // Open ground, but for the pairs told otherwise. It counts how often it is asked.
    private sealed class Open : IFightGround
    {
        public Dictionary<(int From, int To), FightSight> Sees { get; } = [];

        public Dictionary<(int From, int To), int> Gets { get; } = [];

        public int Locks { get; private set; }

        public int Shots { get; private set; }

        public FightSight Sight(int from, int at)
        {
            Locks++;
            return Sees.GetValueOrDefault((from, at), FightSight.Clear);
        }

        public int GetsThere(int from, int at)
        {
            Shots++;
            return Gets.GetValueOrDefault((from, at), 1000);
        }
    }
}
