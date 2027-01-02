using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Bodies;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

/// <summary>
/// What a window draws its people doing, by what a real cell tells it. The cell has the silo side by side and with two hands: all who are at it stand on one side of it, within reach and in sight of each other. Members 1, 2 and 3 hold from turn 1 where it is said; fast, the
/// casing takes 400 turns, and the lock and the vessel 300 each.
/// </summary>
public class PersonDeedsTests
{
    private static readonly (int X, int Z)[] Places = [(Silo.XCm - 200, Silo.ZCm), (Silo.XCm - 200, Silo.ZCm - 100), (Silo.XCm - 200, Silo.ZCm + 100)];

    private static Cell AtTheSilo(int players = 3)
    {
        var cell = new Cell { Silo = true, SideBySide = true, TwoHands = true };
        for (var id = 1; id <= players; id++)
        {
            cell.Join(id, new State(Places[id - 1].X, Places[id - 1].Z, 0), "abc");
        }

        return cell;
    }

    private IReadOnlyList<(int PlayerId, WorldState Message)> tick = [];

    private uint Turns(Cell cell, uint from, int count, WorkWay way, params int[] holding)
    {
        for (var turn = from; turn < from + count; turn++)
        {
            for (var id = 1; id <= 3; id++)
            {
                cell.Update(id, PlayerState.Of(turn, new State(Places[id - 1].X, Places[id - 1].Z, 0), false, holding.Contains(id), (byte)way));
            }

            cell.Work(turn);
            tick = cell.Tick(turn);
            cell.FinishMoves(turn);
        }

        return from + (uint)count;
    }

    private static OwnKnown First(Cell cell, bool holds = false) => First(cell.JobOf(1), holds);

    private static OwnKnown First(JobNow? job, bool holds = false) =>
        new() { Job = job, IsConnected = true, HasSilo = true, HoldsWork = holds, XCm = Places[0].X, ZCm = Places[0].Z, Way = WorkWay.Safe };

    // As the server tells the first of another who stands still.
    private OtherKnown Told(int id) => OtherKnown.Of(tick.Single(t => t.PlayerId == 1).Message.Others.Single(o => o.PlayerId == id), 0);

    private Deed[] DeedsOfTheOthers(in OwnKnown own) => [.. PersonDeeds.OfOthers(own, [Told(2), Told(3)]).Select(s => s.Deed)];

    [Fact]
    public void LampAndCellsSayWhatIsToldOfOneselfAndNothingOfTheOthers()
    {
        var cell = AtTheSilo();
        _ = Turns(cell, 1, 1, WorkWay.Safe);
        var known = First(cell) with { IsLampLit = true, Charge = 0.4 };

        var own = PersonDeeds.OfOwn(known);

        Assert.True(own.IsLampLit);
        Assert.Equal(0.4, own.Charge, 9);
        Assert.All(PersonDeeds.OfOthers(known, [Told(2), Told(3)]), other => Assert.True(!other.IsLampLit && other.Charge <= 0));
    }

    [Fact]
    public void WhatIsLeftIsOfAllCellsTogether()
    {
        var full = CellThings.CapacityWh(ThingKind.Pack);
        var crate = new CrateRecipe(600, 400, 300, 30, 900, 1);

        Assert.Equal(0.25, PersonDeeds.ChargeLeft([crate, CellThings.Pack, CellThings.Pack], [0, full / 2, 0]), 2);
        Assert.Equal(1, PersonDeeds.ChargeLeft([CellThings.Pack], [full * 2]), 9);
        Assert.Equal(0, PersonDeeds.ChargeLeft([CellThings.Pack], null), 9);
        Assert.Equal(0, PersonDeeds.ChargeLeft([crate], [5]), 9);
        Assert.Equal(0, PersonDeeds.ChargeLeft([], []), 9);
    }

    // Proof A of the review.
    [Fact]
    public void InASafeRunOneIsSeenAtWorkWithTheKeyLetGo()
    {
        // Alone: nobody does it all safely where another hears it.
        var cell = AtTheSilo(1);
        var turn = Turns(cell, 1, 2, WorkWay.Safe, 1);
        Assert.True(cell.AskSafely(1, true));
        Turns(cell, turn, 20, WorkWay.Safe);

        var own = First(cell);
        Assert.True(own.Job is { Safely: true, Working: true });
        var seen = PersonDeeds.OfOwn(own);
        Assert.Equal(Deed.Cuts, seen.Deed);
        Assert.True(seen.GoesOn);
        Assert.True(seen.Share > 0);
    }

    // Proof B.
    [Fact]
    public void WhoOnlyStandsBesideAWorkerIsNotSeenAtWork()
    {
        var cell = AtTheSilo();
        Turns(cell, 1, 20, WorkWay.Fast, 3);

        var own = First(cell);
        Assert.Equal((byte)1, own.Job!.OthersOn);
        Assert.Equal([Deed.None, Deed.Cuts], DeedsOfTheOthers(own));
        Assert.All(PersonDeeds.OfOthers(own, [Told(2)]), s => Assert.False(s.GoesOn));
    }

    // Proof C.
    [Fact]
    public void TwoAtWorkAreNotTakenForEachOther()
    {
        var cell = AtTheSilo();
        var turn = Turns(cell, 1, 400, WorkWay.Fast, 1);
        // The third takes the lock, and the second then what is left.
        turn = Turns(cell, turn, 2, WorkWay.Fast, 3);
        Turns(cell, turn, 20, WorkWay.Fast, 2, 3);

        var own = First(cell);
        Assert.Equal((byte)0b110, own.Job!.OthersOn);
        Assert.Equal([Deed.Kneels, Deed.Unlocks], DeedsOfTheOthers(own));
    }

    // Proof D.
    [Fact]
    public void OneAloneAtTheLiftDoesNotStrain()
    {
        var cell = AtTheSilo();
        var turn = Turns(cell, 1, 700, WorkWay.Fast, 1, 2);
        Turns(cell, turn, 20, WorkWay.Fast, 3);

        var own = First(cell);
        Assert.Equal((byte)0b1000, own.Job!.OthersOn);
        Assert.False(own.Job.Working);
        var third = Assert.Single(PersonDeeds.OfOthers(own, [Told(3)]));
        Assert.Equal(Deed.Lifts, third.Deed);
        Assert.False(third.GoesOn);
    }

    [Fact]
    public void TwoWhoLiftTogetherBothStrain()
    {
        var cell = AtTheSilo();
        var turn = Turns(cell, 1, 700, WorkWay.Fast, 1, 2);
        Turns(cell, turn, 20, WorkWay.Fast, 1, 3);

        var own = First(cell, holds: true);
        Assert.True(own.Job!.Working);
        var third = Assert.Single(PersonDeeds.OfOthers(own, [Told(3)]));
        Assert.Equal((Deed.Lifts, true), (third.Deed, third.GoesOn));
        var mine = PersonDeeds.OfOwn(own);
        Assert.Equal((Deed.Lifts, true), (mine.Deed, mine.GoesOn));
        Assert.Equal(mine.Share, third.Share, 1e-9);
    }

    [Fact]
    public void WhoWorksIsSeenAtItWithWhatIsInTheHands()
    {
        var cell = AtTheSilo();
        Turns(cell, 1, 20, WorkWay.Fast, 3);

        var third = Assert.Single(PersonDeeds.OfOthers(First(cell), [Told(3)]));
        Assert.Equal((Deed.Cuts, true, InHand.Weapon), (third.Deed, third.GoesOn, third.Hand));
        Assert.Equal(InHand.Torch, OtherKnown.Of(tick[0].Message.Others[0] with { Hands = (byte)HandsHold.Torch }, 0).Hand);
        Assert.Equal(InHand.Tool, OtherKnown.Of(tick[0].Message.Others[0] with { Hands = (byte)HandsHold.Tool }, 0).Hand);
    }

    [Fact]
    public void WhoIsDownLiesAndOneTheServerHasSaidNothingOfOnlyStands()
    {
        var own = First(new JobNow(0, 0, false, 0, OthersOn: 1));
        var seen = PersonDeeds.OfOthers(own, [new() { IsDowned = true, Step = 0, StepGoes = true }, OtherKnown.Of(null, 1.5)]);

        Assert.Equal([(Deed.Lies, false), (Deed.None, false)], seen.Select(s => (s.Deed, s.GoesOn)));
        Assert.Equal(1.5, seen[1].Speed, 1e-9);
    }

    // How far the lock's repair is says nothing of the breaching, and a step that no job has is no step.
    [Fact]
    public void TheRepairIsAJobOfItsOwn()
    {
        var own = First(new JobNow(0, 100, true, 0, (byte)WorkWay.Fast));
        var mends = Assert.Single(PersonDeeds.OfOthers(own, [new() { Step = 0, StepGoes = true, IsRepair = true }]));
        Assert.Equal(Deed.Unlocks, mends.Deed);
        Assert.NotEqual(PersonDeeds.OfOthers(own, [new() { Step = 0, StepGoes = true }])[0].Share, mends.Share, 1e-9);
        var cell = AtTheSilo();
        Turns(cell, 1, 3, WorkWay.Fast);
        Assert.Null(OtherKnown.Of(tick[0].Message.Others[0] with { WorkStep = 9 }, 0).Step);
    }

    [Fact]
    public void WhenTheServerIsGoneNobodyWorksOn()
    {
        var own = First(new JobNow(0, 100, true, 0, OthersOn: 2), holds: true) with { IsConnected = false, SinceToldMs = 60_000 };

        Assert.Equal((Deed.None, false), (PersonDeeds.OfOwn(own).Deed, PersonDeeds.OfOwn(own).GoesOn));
        Assert.Equal(Deed.None, Assert.Single(PersonDeeds.OfOthers(own, [new() { Step = 0, StepGoes = true }])).Deed);
        Assert.Equal(Deed.Cuts, PersonDeeds.OfOwn(own with { IsConnected = true }).Deed);
    }

    [Fact]
    public void WorkThatIsHeldAwayFromTheSiloOrBeforeAnythingIsToldIsNoWork()
    {
        Assert.Equal(Deed.None, PersonDeeds.OfOwn(First((JobNow?)null, holds: true)).Deed);
        Assert.Equal(Deed.None, PersonDeeds.OfOwn(First(new JobNow(0, 0, true, 0), holds: true) with { XCm = Silo.XCm + 400 }).Deed);
        Assert.Equal(Deed.None, PersonDeeds.OfOwn(First(new JobNow(0, 0, true, 0), holds: true) with { HasSilo = false }).Deed);
        Assert.Equal(Deed.None, PersonDeeds.OfOwn(First(new JobNow(4, 0, false, 0), holds: true)).Deed);
        Assert.Equal((Deed.Lies, false), (PersonDeeds.OfOwn(First(new JobNow(0, 0, true, 0), holds: true) with { IsDowned = true }).Deed, PersonDeeds.OfOwn(First(new JobNow(0, 0, true, 0), holds: true) with { IsDowned = true }).GoesOn));
    }

    [Fact]
    public void TheShareGoesOnBetweenTwoWordsFromTheServerAndStopsWithTheWork()
    {
        // The casing in the fast way takes 40 s: 100 turns of it are a quarter.
        var own = First(new JobNow(0, 100, true, 0, (byte)WorkWay.Fast), holds: true);

        Assert.Equal(0.25, PersonDeeds.OfOwn(own).Share, 1e-9);
        Assert.Equal(0.3, PersonDeeds.OfOwn(own with { SinceToldMs = 2_000 }).Share, 1e-9);
        Assert.Equal(1, PersonDeeds.OfOwn(own with { SinceToldMs = 900_000 }).Share, 1e-9);
        Assert.Equal(0.25, PersonDeeds.OfOwn(own with { SinceToldMs = 2_000, Job = own.Job! with { Working = false } }).Share, 1e-9);
    }

    // By the steps' own names, so that a step that is moved or changed in the rules does not go on being drawn as another.
    [Fact]
    public void EachStepIsDrawnAsWhatItsNameSays()
    {
        static Deed Said(string name) => name.Split(' ')[0] switch { "break" => Deed.Cuts, "bypass" => Deed.Unlocks, "free" => Deed.Kneels, "lift" => Deed.Lifts, var other => throw new ArgumentException(other) };

        Assert.Equal(Silo.Steps.Select(s => Said(s.Name)), Silo.Steps.Select((_, i) => PersonBearing.OfStep(false, i)));
        Assert.All(LockRepair.Steps.Select((_, i) => PersonBearing.OfStep(true, i)), d => Assert.Equal(Deed.Unlocks, d));
        // Two lift; at all else one hand is enough.
        Assert.Equal(Silo.Steps.Select(s => s.Hands == 2), Silo.Steps.Select((_, i) => PersonBearing.OfStep(false, i) == Deed.Lifts));
    }

    [Fact]
    public void WhoMarksIsReadyAndAimsOnlyWithALockAndNotAtARun()
    {
        var own = First((JobNow?)null) with { Marks = true };
        Assert.Equal((true, false), (PersonDeeds.OfOwn(own).Ready, PersonDeeds.OfOwn(own).Aims));
        Assert.True(PersonDeeds.OfOwn(own with { Locks = true }).Aims);
        Assert.True(PersonDeeds.OfOwn(own with { Locks = true, Speed = 5 }).Aims);
        Assert.Equal((true, false), (PersonDeeds.OfOwn(own with { Locks = true, Speed = 8 }).Ready, PersonDeeds.OfOwn(own with { Locks = true, Speed = 8 }).Aims));
        Assert.Equal((true, true), PersonDeeds.OfOthers(own, [new() { LocksOnYou = true }]).Select(s => (s.Ready, s.Aims)).Single());
        Assert.Equal([(true, true), (true, false)], PersonDeeds.OfOthers(own, [new() { LocksOnYou = true, Speed = 5 }, new() { LocksOnYou = true, Speed = 8 }]).Select(s => (s.Ready, s.Aims)));
        Assert.False(PersonDeeds.OfOthers(own, [default]).Single().Ready);
    }

    // Whatever his lock is, and with nobody marked: the marked one may step out again.
    [Fact]
    public void WhoTakesAimAimsWithoutALock()
    {
        var own = First((JobNow?)null) with { Marks = true, TakesAim = true };
        Assert.Equal((true, true, true), Shown(PersonDeeds.OfOwn(own)));
        Assert.Equal((true, true, true), Shown(PersonDeeds.OfOwn(own with { Marks = false })));
        Assert.Equal((true, true, true), Shown(PersonDeeds.OfOthers(own, [new() { TakesAim = true, TakesAimAtYou = true }]).Single()));
        Assert.True(PersonDeeds.OfOthers(own, [new() { TakesAim = true, TakesAimAtYou = true }]).Single().MarksYou);

        // At a run nobody holds a sight before the eye.
        Assert.False(PersonDeeds.OfOwn(own with { Speed = 8 }).Aims);

        static (bool TakesAim, bool Ready, bool Aims) Shown(PersonSeen seen) => (seen.TakesAim, seen.Ready, seen.Aims);
    }

    [Fact]
    public void WhoTakesAimAtAnotherIsDrawnInTheStance()
    {
        var own = First((JobNow?)null);
        var other = PersonDeeds.OfOthers(own, [new() { TakesAim = true }]).Single();
        Assert.Equal((true, true, false), (other.TakesAim, other.Aims, other.MarksYou));

        // Whoever locks on this player is ready for him, as before.
        Assert.Equal((false, true, true), PersonDeeds.OfOthers(own, [new() { LocksOnYou = true }]).Select(s => (s.TakesAim, s.Ready, s.MarksYou)).Single());

        // Both windows turn him toward the one he has marked by that, and he turns to nobody who only stands near.
        Assert.Contains("nodes[i].Node.Marks) = (seen[i], seen[i].MarksYou ? own : null);", ClientProject.RepoFile("client", "Match.cs"), StringComparison.Ordinal);
        Assert.Contains("(now.Aims || now.Ready) && around.Marked != 0 && around.Near is { } other", ClientProject.RepoFile("client", "PersonFigure.cs"), StringComparison.Ordinal);
    }

    // The weapon is down from the picture where the hands are put to something: the stance ends with it, before any server has said so.
    [Fact]
    public void NobodyTakesAimWithTheHandsAtWork()
    {
        var own = First((JobNow?)null) with { Marks = true, Locks = true, TakesAim = true };
        Assert.Equal((true, true, true), Shown(PersonDeeds.OfOwn(own)));
        Assert.Equal((false, false, false), Shown(PersonDeeds.OfOwn(own with { HandsBusy = true })));

        OtherKnown aims = new() { TakesAim = true, TakesAimAtYou = true };
        foreach (var busy in new[] { aims with { HoldsNoWeapon = true }, aims with { Step = 0 } })
        {
            var other = PersonDeeds.OfOthers(own, [busy]).Single();
            Assert.Equal((false, false, false), Shown(other));
            Assert.False(other.MarksYou);
        }

        static (bool TakesAim, bool Ready, bool Aims) Shown(PersonSeen seen) => (seen.TakesAim, seen.Ready, seen.Aims);
    }

    [Fact]
    public void NobodyTakesAimWhoLiesOrIsNotConnected()
    {
        var own = First((JobNow?)null) with { TakesAim = true };
        OtherKnown aims = new() { TakesAim = true, TakesAimAtYou = true };
        Assert.True(PersonDeeds.OfOwn(own).TakesAim);
        foreach (var gone in new[] { own with { IsDowned = true }, own with { IsConnected = false } })
        {
            Assert.Equal((false, false), (PersonDeeds.OfOwn(gone).TakesAim, PersonDeeds.OfOwn(gone).Aims));
        }

        Assert.Equal((false, false), PersonDeeds.OfOthers(own, [aims with { IsDowned = true }]).Select(s => (s.TakesAim, s.Aims)).Single());
        Assert.Equal((false, false), PersonDeeds.OfOthers(own with { IsConnected = false }, [aims]).Select(s => (s.TakesAim, s.Aims)).Single());

        // What is told is the turn; whether it is over by the window's own clock is said beside it.
        var told = new Other(2, default, AimGoesAt: 30, AimsAtYou: true);
        Assert.Equal((true, true), (OtherKnown.Of(told, 0, takesAim: true).TakesAim, OtherKnown.Of(told, 0, takesAim: true).TakesAimAtYou));
        Assert.Equal((false, false), (OtherKnown.Of(told, 0).TakesAim, OtherKnown.Of(told, 0).TakesAimAtYou));
    }

    // Told in turn 94 that the shot goes in 100, and then nothing: five turns after that it is over, by the window's own clock.
    [Theory]
    [InlineData(0, true, 0.6)]
    [InlineData(250, true, 0.35)]
    [InlineData(500, true, 0.1)]
    [InlineData(600, true, 0.1)]
    [InlineData(899, true, 0.1)]
    [InlineData(900, true, 0.1)]
    [InlineData(1_099, true, 0.1)]
    [InlineData(1_100, false, 0)]
    public void AnAimWithNoMoreNewsEnds(long sinceMs, bool isOn, double left)
    {
        Assert.Equal(isOn, AimTold.IsOn(100, 94, sinceMs));
        Assert.Equal(left, AimTold.SecondsLeft(100, 94, sinceMs), 9);

        // One that nobody takes is not on, and one that is told of when the shot should have gone has what is left of the five turns.
        Assert.False(AimTold.IsOn(0, 94, sinceMs));
        Assert.Equal(0, AimTold.SecondsLeft(0, 94, sinceMs));
        Assert.Equal(sinceMs < 300, AimTold.IsOn(100, 102, sinceMs));
    }

    // A server that has taken up somebody in the middle of an aim fires up to three turns late, and what it tells is a little on its way.
    // So the window goes on for longer than the server, and what is shown of an aim never goes out just before the burst.
    [Fact]
    public void AWindowShowsAnAimForLongerThanAServerLetsItWait()
    {
        Assert.Equal((3, 5), (AimTold.LetGoAfterTurns, AimTold.EndsTurnsAfter));
        foreach (var goesAt in new[] { 100u, 1u, uint.MaxValue })
        {
            Assert.Equal([false, false, false, true, true], new[] { -6, 0, 3, 4, 40 }.Select(late => AimTold.IsTooLate(goesAt, unchecked((uint)(goesAt + late)))));

            // Told as it began, 0.6 s before; fired three turns late, and told 0.15 s after that.
            Assert.True(AimTold.IsOn(goesAt, unchecked(goesAt - 6), 600 + 300 + 150));
        }
    }

    // The turn that an aim was told in is tied to the client's clock by when that came, which may be late. Of two such pairs the one that leaves less came the sooner after its turn.
    [Theory]
    [InlineData(95, 100, false)] // in time, as the first
    [InlineData(95, 130, false)] // later than the first
    [InlineData(95, 70, true)] // sooner
    [InlineData(94, 200, false)] // the same turn told again
    [InlineData(97, 0, true)] // the first was 300 ms late
    public void WhatLeavesLessOfAnAimCameTheSooner(uint toldNow, long sinceMs, bool leavesLess)
    {
        Assert.Equal(leavesLess, AimTold.LeavesLess(100, 94, sinceMs, toldNow));

        // And over the turn's end, where the number begins again.
        Assert.Equal(leavesLess, AimTold.LeavesLess(2, unchecked(2u - 6), sinceMs, unchecked(2u - (100 - toldNow))));
    }

    // Wiring: the own aim is what the keys say, and another's what AimTold does; and both stand so while the long burst comes out.
    [Fact]
    public void TheMatchTellsWhoTakesAim()
    {
        var (match, fight) = (ClientProject.RepoFile("client", "Match.cs"), ClientProject.RepoFile("client", "Match.Fight.cs"));
        Assert.Contains("TakesAim = fight?.Aim is not null || shots.FiresLongAt(OwnId, now) is not null", match, StringComparison.Ordinal);
        Assert.Contains("OtherKnownNow(o.Told, o.Node.ShownSpeed, now)", match, StringComparison.Ordinal);
        Assert.Contains("AimTold.IsOn(aim.GoesAt, aim.ToldIn, now - aim.AtMs)", fight, StringComparison.Ordinal);
        Assert.Contains("shots.FiresLongAt(playerId, now)", fight, StringComparison.Ordinal);
        Assert.Contains("othersAim.Remove(playerId);", match, StringComparison.Ordinal);

        // What is told of each is taken, each time; the aim goes when he takes none, and the pair that leaves less is kept.
        Assert.Contains("othersTold[other.PlayerId] = other;\n            TakeAim(other, now);", match.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Contains("if (told.AimGoesAt == 0)\n        {\n            othersAim.Remove(told.PlayerId);", fight.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Contains("aim.GoesAt != told.AimGoesAt || AimTold.LeavesLess(aim.GoesAt, aim.ToldIn, now - aim.AtMs, serverTurn)", fight, StringComparison.Ordinal);
    }

    // The mark stands and the lock grows, but nothing is fired from hands at work: so no weapon is drawn at the eye, of oneself or of another. What they work at is drawn as before.
    [Fact]
    public void AtWorkTheWeaponIsNotAtTheEye()
    {
        static (bool Ready, bool Aims, Deed Deed) Drawn(PersonSeen seen) => (seen.Ready, seen.Aims, seen.Deed);
        static bool IsAway(PersonSeen seen) => WorkReach.Hands(seen, 0.5).PutsWeaponAway;

        var own = First(new JobNow(0, 0, true, 0)) with { Marks = true, Locks = true };
        Assert.Equal((true, true, Deed.None), Drawn(PersonDeeds.OfOwn(own)));
        Assert.Equal((false, false, Deed.None), Drawn(PersonDeeds.OfOwn(own with { HandsBusy = true })));
        Assert.Equal((false, false, Deed.Cuts), Drawn(PersonDeeds.OfOwn(own with { HandsBusy = true, HoldsWork = true })));

        (bool, bool, Deed) Other(OtherKnown other, bool isConnected = true) => Drawn(Assert.Single(PersonDeeds.OfOthers(own with { IsConnected = isConnected }, [other])));
        var locks = new OtherKnown { LocksOnYou = true };
        Assert.Equal((true, true, Deed.None), Other(locks));
        Assert.Equal((false, false, Deed.Cuts), Other(locks with { Step = 0, StepGoes = true }));
        Assert.Equal((false, false, Deed.Cuts), Other(locks with { Step = 0 }));
        Assert.Equal((false, false, Deed.None), Other(locks with { HoldsNoWeapon = true }));

        // It is on the back then, and at rest it is held as ever.
        Assert.Equal((false, true), (IsAway(PersonDeeds.OfOwn(own with { Marks = false })), IsAway(PersonDeeds.OfOwn(own with { HandsBusy = true }))));
        Assert.Equal([false, true, true], PersonDeeds.OfOthers(own, [default, new() { HoldsNoWeapon = true }, locks with { HoldsNoWeapon = true }]).Select(IsAway));

        // Whoever was at work when the server went does not raise a weapon because of it.
        Assert.Equal((false, false, Deed.None), Other(locks with { Step = 0, StepGoes = true }, isConnected: false));
    }

    [Theory]
    [InlineData(HandsHold.NotTold, false)]
    [InlineData(HandsHold.Nothing, true)]
    [InlineData(HandsHold.Carbine, false)]
    [InlineData(HandsHold.Torch, false)]
    [InlineData(HandsHold.Tool, false)]
    [InlineData(HandsHold.Load, true)]
    public void HandsWithoutAWeaponAreEmptyOrHaveTheLoad(HandsHold told, bool none) =>
        Assert.Equal(none, OtherKnown.Of(new Other(2, default, Hands: (byte)told), 0).HoldsNoWeapon);

    // The legs get both at once, so that they cannot be told the one without the other.
    [Fact]
    public void TheLegsAreToldTheSpeedAndTheWalkTogether() =>
        Assert.Equal(new Going(1.7, true), new PersonSeen { Speed = 1.7, Strolls = true }.Goes);

    // The picture's legs alone: by what he is said to do he creeps, and does not stroll.
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    public void WhoAimsTakesTheCalmWalksSteps(bool strolls, bool aims, bool calm)
    {
        var seen = new PersonSeen { Speed = 1.4, Strolls = strolls, Aims = aims };

        Assert.Equal(new Going(1.4, calm, IsShouldered: aims, Aims: aims), seen.Goes);
        Assert.Equal(strolls, seen.Strolls);
    }

    // By what is told and never by the speed alone: a creep and a stroll are as fast.
    [Fact]
    public void WhoIsSaidToStrollIsDrawnUprightAndWhoIsNotCreeps()
    {
        var own = First((JobNow?)null) with { Speed = 1.7, Marks = true, Locks = true };
        Assert.Equal((true, false, true), Shown(PersonDeeds.OfOwn(own)));
        Assert.Equal((false, true, true), Shown(PersonDeeds.OfOwn(own with { Strolls = true })));

        var told = new Other(2, default, WarnPercent: 80);
        Assert.Equal((true, false, true), Shown(PersonDeeds.OfOthers(own, [OtherKnown.Of(told, 1.7)]).Single()));
        Assert.Equal((false, true, true), Shown(PersonDeeds.OfOthers(own, [OtherKnown.Of(told with { Strolls = true }, 1.7)]).Single()));

        static (bool Creeps, bool Strolls, bool Aims) Shown(PersonSeen seen) => (seen.Creeps, seen.Strolls, seen.Aims);
    }

    [Fact]
    public void OneStoopsForWhatOneHasAskedForAndForNothingElse()
    {
        var stoops = new StoopsForThings();
        Assert.False(stoops.Carries([1, 2], 0), "what one comes into the match with");
        stoops.Asked(1_000);
        Assert.False(stoops.Carries([1, 2], 1_050), "nothing has changed yet");
        Assert.True(stoops.Carries([1, 2, 3], 1_200));
        Assert.False(stoops.Carries([1, 2], 1_300), "it was not asked for");
        stoops.Asked(2_000);
        Assert.True(stoops.Carries([1], 3_490), "the answer came in time, if late");
        stoops.Asked(4_000);
        Assert.False(stoops.Carries([1, 4], 5_510), "the answer came too late to be one");
    }
}
