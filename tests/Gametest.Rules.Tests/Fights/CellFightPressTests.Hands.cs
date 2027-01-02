using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests.Fights;

// A heavy shot and the hands: none is begun with hands that are at work, and whoever puts them to work in the middle of his aim has let go of it. He ends it
// himself, as one who asks to log out does: he pays no heat, and waits as long as if it had gone. And he is told, as of every other aim that comes to nothing.
public partial class CellFightPressTests
{
    // As for the light one: he holds the work and goes on holding it.
    [Fact]
    public void NoAimIsTakenWithWorkHeld()
    {
        var (cell, turn) = AtTheSilo();
        Assert.Empty(Works(cell, ++turn, holds: true));

        cell.Press(One, Heavy, 7, ++turn);
        for (var stop = turn + Stops; turn < stop; turn++)
        {
            Assert.Empty(Works(cell, turn, holds: true));
        }

        Assert.Equal([(One, No(7, FightRefusal.HandsBusy))], Works(cell, turn, holds: true));
        for (var end = turn + 20; turn < end;)
        {
            Assert.Empty(Works(cell, ++turn, holds: true));
            Assert.Null(cell.FighterOf(One)!.Aims);
        }

        Assert.Equal(0u, ShotTurnOf(cell, One));
    }

    // He lets go and presses in the same moment, and the state that says so comes after the press.
    [Theory]
    [InlineData(1, true)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    public void WhoHasJustLetGoOfTheWorkGetsHisAim(uint later, bool goes)
    {
        var (cell, turn) = AtTheSilo();
        Works(cell, ++turn, holds: true);

        var pressed = turn + 1;
        cell.Press(One, Heavy, 1, pressed);
        var answered = pressed + Math.Min(later, Stops);
        while (++turn < answered)
        {
            Assert.Empty(Works(cell, turn, holds: true));
        }

        Assert.Equal([(One, goes ? Went(1, Recovers) : No(1, FightRefusal.HandsBusy))], Works(cell, turn, holds: turn < pressed + later));
        while (++turn < answered + (2 * Aim))
        {
            Assert.Empty(Works(cell, turn, holds: turn < pressed + later));
        }

        Assert.Equal(goes ? answered + Aim : 0u, ShotTurnOf(cell, One));
    }

    // The fall is said before the hands, and the hands before that he moves: it is they that hold him there.
    [Theory]
    [InlineData("lies there", FightRefusal.Down)]
    [InlineData("jogs", FightRefusal.HandsBusy)]
    [InlineData("has marked nobody", FightRefusal.HandsBusy)]
    public void WhatIsSaidOfAnAimBeforeTheHands(string he, FightRefusal why)
    {
        var (cell, turn) = AtTheSilo();
        Works(cell, ++turn, holds: true);
        if (he == "lies there")
        {
            Fells(cell, ++turn, One);
        }
        else if (he == "has marked nobody")
        {
            Assert.True(cell.ClearMark(One));
        }

        cell.Press(One, Heavy, 9, ++turn);
        var at = AtIt;
        for (var stop = why == FightRefusal.HandsBusy ? turn + Stops : turn; turn < stop; turn++)
        {
            at = at with { ZCm = at.ZCm + (he == "jogs" ? 40 : 0) };
            Says(cell, turn, at, holds: true);
            Assert.Empty(Turn(cell, turn));
        }

        // Of one who lies there no state is taken.
        if (he != "lies there")
        {
            Says(cell, turn, at with { ZCm = at.ZCm + (he == "jogs" ? 40 : 0) }, holds: true);
        }

        Assert.Equal([(One, No(9, why))], Turn(cell, turn));
    }

    public static TheoryData<string, uint> HandsThatEndAnAim()
    {
        var data = new TheoryData<string, uint>();
        foreach (var how in new[] { "holds the work", "runs it by itself", "opens the silo" })
        {
            foreach (var after in new[] { 1u, 3u, Aim })
            {
                data.Add(how, after);
            }
        }

        return data;
    }

    // In the turn the shot was to go in as well: nothing is fired from hands at work. He keeps his mark and his lock.
    [Theory]
    [MemberData(nameof(HandsThatEndAnAim))]
    public void WhoPutsHisHandsToSomethingLetsGoOfHisAim(string how, uint after)
    {
        var (cell, turn) = StandsAtTheSilo(how);
        var pressed = turn + 1;
        cell.Press(One, Heavy, 1, pressed);
        for (turn = pressed; turn < pressed + after; turn++)
        {
            // The silo is counted after the fight in a turn, so it runs by itself from the next.
            Assert.True(how != "runs it by itself" || turn != pressed + after - 1 || cell.AskSafely(One, true));
            Assert.Equal(turn == pressed ? [(One, Went(1, Recovers))] : [], Works(cell, turn, holds: false));
        }

        if (how == "opens the silo")
        {
            cell.TryBeside(One, new((byte)BesideDo.Open, (byte)BesideKind.Silo), OutpostWorld.By(), turn);
        }

        Assert.Equal([(One, No(0, FightRefusal.HandsBusy, (ushort)(Recovers - after)))], Works(cell, turn, holds: how == "holds the work"));
        Assert.True(cell.HandsAreBusy(One));

        var he = cell.FighterOf(One)!;
        Assert.Equal(((FightAbility?)null, 0u, 0), (he.Aims, he.GoesAt, he.Heat));
        Assert.Equal((pressed + Aim + Pause, pressed + Recovers), (he.ActsFrom, he.ReadyFrom(FightAbility.CoveringFire)));
        Assert.Equal((Two, FightLock.Full), (he.Marked, he.Lock));

        // He is told once, also while they stay there.
        for (var end = turn + Recovers; turn < end;)
        {
            Assert.Empty(Works(cell, ++turn, holds: how == "holds the work"));
            Assert.Empty(cell.ShotsToTell());
        }

        Assert.Equal((0u, 0), (ShotTurnOf(cell, One), he.Heat));
    }

    // The silo stands open to whoever is at it, and the server takes its ore out for one who has not opened it: by the press, or by the
    // message that empties a backpack. That too is hands put to it.
    [Theory]
    [InlineData("by the press")]
    [InlineData("as a backpack is emptied")]
    public void WhoTakesOreOutOfTheSiloLetsGoOfHisAim(string how)
    {
        var (cell, turn) = StandsAtTheSilo("opens the silo");
        var pressed = turn + 1;
        cell.Press(One, Heavy, 1, pressed);
        Assert.Equal([(One, Went(1, Recovers))], Works(cell, pressed, holds: false));

        // The host books what the silo lost in a turn; until it has, no ore is taken out.
        Assert.Empty(cell.OreLosses(pressed));
        var (booking, told) = how == "by the press"
            ? cell.TryBesideOre(One, new((byte)BesideDo.Out, (byte)BesideKind.Silo, Ore: 13), OutpostWorld.By(), pressed)
            : cell.TryFetchOre(One, OutpostWorld.By(), pressed);

        Assert.NotNull(booking);
        Assert.Null(told);
        Assert.Equal([(One, No(0, FightRefusal.HandsBusy, Recovers - 1))], Works(cell, pressed + 1, holds: false));
        Assert.Equal(((FightAbility?)null, 0), (cell.FighterOf(One)!.Aims, cell.FighterOf(One)!.Heat));
        NothingIsFired(cell, pressed + 1, Recovers);
    }

    // A step and the work in one turn: it is the work that is said, as of a press, and one end is all it has.
    [Fact]
    public void AStepAtTheWorkIsNotSaidOfAnAim()
    {
        var (cell, turn) = StandsAtTheSilo();
        var pressed = turn + 1;
        cell.Press(One, Heavy, 1, pressed);
        Assert.Equal([(One, Went(1, Recovers))], Works(cell, pressed, holds: false));
        Says(cell, pressed + 1, AtIt with { ZCm = AtIt.ZCm + 40 }, holds: true);
        Assert.Equal([(One, No(0, FightRefusal.HandsBusy, Recovers - 1))], Turn(cell, pressed + 1));
        Assert.Equal(0, cell.FighterOf(One)!.Heat);
        NothingIsFired(cell, pressed + 1, Recovers);
    }

    // When they are free again and he has waited, he takes the next. Before that he waits for nothing but his recovery.
    [Fact]
    public void TheNextAimIsTakenWhenTheHandsAreFree()
    {
        var (cell, turn) = StandsAtTheSilo();
        var pressed = turn + 1;
        cell.Press(One, Heavy, 1, pressed);
        Works(cell, pressed, holds: false);
        Works(cell, pressed + 1, holds: true);
        for (turn = pressed + 2; turn < pressed + Aim + Pause; turn++)
        {
            Assert.Empty(Works(cell, turn, holds: false));
        }

        cell.Press(One, Burst, 2, turn);
        Assert.Equal([(One, Went(2))], Works(cell, turn, holds: false));
        while (++turn < pressed + Recovers)
        {
            Assert.Empty(Works(cell, turn, holds: false));
        }

        cell.Press(One, Heavy, 3, turn);
        Assert.Equal([(One, Went(3, Recovers))], Works(cell, turn, holds: false));
        Assert.Equal(turn, cell.FighterOf(One)!.AimsFrom);
    }

    // The one works, and the other, who guards him, takes his aim to the end.
    [Fact]
    public void AnothersHandsEndNoAim()
    {
        var (cell, turn) = StandsAtTheSilo();
        var there = AtIt with { XCm = AtIt.XCm - 2_000 };
        Assert.Equal(One, cell.Mark(Two, cell.Turn));
        Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(1, there)));
        Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(2, there)));
        turn = Run(cell, turn, FullOnStill, out _);
        var pressed = turn + 1;
        cell.Press(Two, Heavy, 1, pressed);
        Assert.Equal([(Two, Went(1, Recovers))], Works(cell, pressed, holds: false));
        for (turn = pressed + 1; turn < pressed + Aim; turn++)
        {
            Assert.Empty(Works(cell, turn, holds: true));
        }

        Assert.True(cell.HandsAreBusy(One));
        Works(cell, turn, holds: true);
        Assert.Equal(pressed + Aim, ShotTurnOf(cell, Two));
    }

    // A click on another in the middle of an aim, or in the turn it was done in: the aim begins over at him, whose lock begins at nothing. He is told of it as
    // of every aim, and it is he who is fired at when the whole of it is done. The one it was at first is never hit.
    [Theory]
    [InlineData(1)]
    [InlineData(Aim - 1)]
    [InlineData(Aim)]
    public void TheOneMarkedWhenItIsDoneIsFiredAt(uint after)
    {
        const int three = 3;
        var (cell, turn, _) = Stands();
        cell.Join(three, new State(1_500, 1_000, 0), "abc");
        turn = Run(cell, turn, FullOnStill, out _);
        var pressed = turn + 1;
        Assert.Equal([(One, Went(1, Recovers))], PressesHeavy(cell, pressed, 1));
        Assert.Empty(Run(cell, pressed, after - 1));

        var (he, first) = (cell.FighterOf(One)!, cell.FighterOf(Two)!);
        var left = (first.SuitTenths, first.BodyTenths);
        Assert.Equal((Two, FightLock.Full), (he.Marked, he.Lock));
        Assert.Equal(three, cell.Mark(One, cell.Turn, three));
        Assert.Equal((three, 0, pressed + Aim), (he.Marked, he.Lock, he.GoesAt));
        var marked = turn = pressed + after;
        Assert.Equal([(One, Went(0, Recovers))], Turn(cell, turn));
        Assert.Equal((marked + Aim, marked + Aim + Pause, marked + Recovers, 0), (he.GoesAt, he.ActsFrom, he.ReadyFrom(FightAbility.CoveringFire), he.Heat));
        while (++turn < marked + Aim)
        {
            Assert.Empty(Turn(cell, turn));
        }

        var went = Assert.Single(cell.RunFight(turn));
        Assert.Equal((FightEventKind.Went, One, three), (went.Kind, went.Who, went.At));
        Assert.Empty(cell.AnswersToTell());
        Assert.Equal((int)(Aim + 1) * Ours.LockGrowsSlow, he.Lock);
        Assert.InRange(went.HarmTenths, 1, 799); // with the full lock it is no less than 800: TwoTakesAimAndGoesWhenItIsDone
        Assert.Equal(left, (first.SuitTenths, first.BodyTenths));
    }

    // Where he stood when he pressed is where he stands, also when it has begun over: he does not go a little way for each one he marks.
    [Fact]
    public void ToMarkAnotherGivesNoNewPlaceToStandIn()
    {
        const int three = 3;
        var (cell, turn, feet) = Stands();
        cell.Join(three, new State(1_500, 1_000, 0), "abc");
        PressesHeavy(cell, ++turn, 1);
        feet.Steps(20, 30);
        Assert.Empty(Turn(cell, ++turn));
        Assert.Equal(three, cell.Mark(One, cell.Turn, three));
        Assert.Equal([(One, Went(0, Recovers))], Turn(cell, ++turn));
        feet.Steps(20, 11);
        Assert.Equal([(One, No(0, FightRefusal.Broke, RecoversWhenItCameToNothing))], Turn(cell, ++turn));
    }

    // Two states or three come in a turn, and it is enough that his hands were there in one of them. So with a silo that he opens and shuts again.
    [Theory]
    [InlineData("holds the work", 1)]
    [InlineData("holds the work", Aim)]
    [InlineData("opens the silo", 1)]
    [InlineData("opens the silo", Aim)]
    public void HandsThatWereAtWorkBetweenTwoTurnsEndItToo(string how, uint after)
    {
        var (cell, turn) = StandsAtTheSilo(how);
        var pressed = turn + 1;
        cell.Press(One, Heavy, 1, pressed);
        for (turn = pressed; turn < pressed + after; turn++)
        {
            Assert.Equal(turn == pressed ? [(One, Went(1, Recovers))] : [], Works(cell, turn, holds: false));
        }

        Taps(cell, turn, how);
        Assert.False(cell.HandsAreBusy(One));
        Assert.Equal([(One, No(0, FightRefusal.HandsBusy, (ushort)(Recovers - after)))], Turn(cell, turn));
        Assert.Equal((null, 0), (cell.FighterOf(One)!.Aims, cell.FighterOf(One)!.Heat));
        NothingIsFired(cell, turn, Recovers);
    }

    // He pressed, and put his hands to something before the server had begun the aim: he has let go of it, though they are free again when it is asked.
    // It is so too while the press waits for a pause. It costs him nothing.
    [Theory]
    [InlineData("holds the work", false)]
    [InlineData("opens the silo", false)]
    [InlineData("holds the work", true)]
    [InlineData("opens the silo", true)]
    public void HandsPutToWorkAfterThePressDropIt(string how, bool waits)
    {
        var (cell, turn) = StandsAtTheSilo(how);
        if (waits)
        {
            cell.Press(One, Burst, 1, ++turn);
            Assert.Equal([(One, Went(1))], Works(cell, turn, holds: false));
            turn = Run(cell, turn, Pause - Kept - 1, out _);
        }

        cell.Press(One, Heavy, 2, ++turn);
        if (waits)
        {
            Assert.Empty(Works(cell, turn++, holds: false));
        }

        Taps(cell, turn, how);
        Assert.False(cell.HandsAreBusy(One));
        Assert.Equal([(One, No(2, FightRefusal.HandsBusy, waits ? Kept - 1 : 0))], Turn(cell, turn));
        var before = ShotTurnOf(cell, One);
        turn = Run(cell, turn, Recovers, out _);
        Assert.Equal((before, null), (ShotTurnOf(cell, One), cell.FighterOf(One)!.Aims));
        cell.Press(One, Heavy, 3, ++turn);
        Assert.Equal([(One, Went(3, Recovers))], Turn(cell, turn));
    }

    // A light one takes no aim that he could let go of, and goes when they are free.
    [Fact]
    public void ALightOneWaitsForTheHandsAsBefore()
    {
        var (cell, turn) = StandsAtTheSilo();
        cell.Press(One, Burst, 1, ++turn);
        Taps(cell, turn, "holds the work");
        Assert.Equal([(One, Went(1))], Turn(cell, turn));
    }

    // What they did before he pressed says nothing of the aim, and what is far from the silo is no work.
    [Fact]
    public void WorkFromBeforeThePressEndsNoAim()
    {
        var (cell, turn) = StandsAtTheSilo();
        Says(cell, (2 * ++turn) + 1, AtIt, holds: true);
        Says(cell, (2 * turn) + 2, AtIt, holds: false);
        cell.Press(One, Heavy, 1, turn);
        Assert.Equal([(One, Went(1, Recovers))], Turn(cell, turn));
        Assert.Empty(Run(cell, turn, Aim));
        Assert.Equal(turn + Aim, ShotTurnOf(cell, One));

        var (away, then, _) = Stands();
        away.Press(One, Heavy, 1, ++then);
        Turn(away, then);
        Assert.Equal(UpdateResult.Updated, away.Update(One, PlayerState.Of(5_000, away.SaveOf(One)!.State, false, true, (byte)WorkWay.Fast)));
        Assert.Empty(Turn(away, then + 1));
    }

    // His hands are at something and free again, all between two turns.
    private static void Taps(Cell cell, uint turn, string how)
    {
        if (how == "opens the silo")
        {
            cell.TryBeside(One, new((byte)BesideDo.Open, (byte)BesideKind.Silo), OutpostWorld.By(), turn);
            cell.TryBeside(One, new((byte)BesideDo.Close, (byte)BesideKind.Silo), OutpostWorld.By(), turn);
        }
        else
        {
            Says(cell, (2 * turn) + 1, AtIt, holds: true);
        }

        Says(cell, (2 * turn) + 2, AtIt, holds: false);
    }

    // As AtTheSilo, and player 1 has sent the states that show it standing. The silo is as far come as it must be for what he is to do:
    // finished, so that it can be opened, or with the loud first step done and the other out of hearing, so that it runs by itself.
    private static (Cell Cell, uint Turn) StandsAtTheSilo(string how = "holds the work")
    {
        var (cell, turn) = how switch
        {
            "opens the silo" => AtTheSiloWith(2_000, 0, 1, 2, 3),
            "runs it by itself" => AtTheSiloWith(4_000, 0),
            _ => AtTheSilo(),
        };
        Works(cell, ++turn, holds: false);
        Works(cell, ++turn, holds: false);
        return (cell, turn);
    }

    private static (Cell Cell, uint Turn) AtTheSiloWith(int otherAwayCm, params byte[] stepsDone)
    {
        var cell = new Cell { Fight = World(Ours), Silo = true, TakesOre = true };
        cell.Tick(1);
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(new(stepsDone, 25, 100, 100, 0, false, 0, [], [], [])));
        cell.Join(One, AtIt, "abc");
        cell.Join(Two, AtIt with { XCm = AtIt.XCm - otherAwayCm }, "abc");
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        return (cell, Run(cell, 1, FullOnStill, out _));
    }
}
