using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

/// <summary>What a click on a thing marks, and when that is let go: see <see cref="ThingMark"/>.</summary>
public class ThingMarkTests
{
    private const int Far = 5_000;
    private static readonly Pointed Tool = new(PointedKind.Thing, 4);
    private static readonly Pointed Torch = new(PointedKind.Thing, 5);
    private static readonly Pointed TheSilo = new(PointedKind.Silo);
    private static readonly Pointed TheBoard = new(PointedKind.Place, (int)OutpostPlace.Board);
    private static readonly int Pack = Backpacks.IdOf(2, 1);

    // The player stands at 0, 0, with a tool in reach of the hand and a torch far off.
    private static readonly ClientSees Sees = new()
    {
        WorldAtMs = null, E = EHeld.No, HasSilo = true, HasOutpost = true,
        Things = [new(4, 100, 0, CrateRecipeWire.Of(GearThings.TestTool)), new(5, Far, 0, CrateRecipeWire.Of(GearThings.CuttingTorch))],
    };

    public static TheoryData<PointedKind, int> AllThatIsMarked => new()
    {
        { Tool.Kind, Tool.Id }, { Torch.Kind, Torch.Id }, { TheSilo.Kind, TheSilo.Id }, { TheBoard.Kind, TheBoard.Id }, { PointedKind.Buoy, 1 },
    };

    [Fact]
    public void AClickMarksAndAnotherMovesIt()
    {
        var mark = new ThingMark();
        Assert.Equal(default, mark.Held);
        foreach (var what in new[] { Tool, Torch, TheSilo, TheBoard, new Pointed(PointedKind.Buoy, 1), Tool })
        {
            mark.Click(what, 0);
            Assert.Equal(what, mark.Held);
        }
    }

    [Theory]
    [MemberData(nameof(AllThatIsMarked))]
    public void EmptyGroundLosesNothing(PointedKind kind, int id)
    {
        var what = new Pointed(kind, id);
        var mark = new ThingMark();
        mark.Click(what, 0);
        mark.Click(default, 10);
        Assert.Equal(what, mark.Held);
    }

    [Fact]
    public void APersonIsNotAThing()
    {
        var mark = new ThingMark();
        mark.Click(new(PointedKind.Player, 7), 0);
        Assert.Equal(default, mark.Held);
        mark.Click(Tool, 0);
        mark.Click(new(PointedKind.Player, 7), 10);
        Assert.Equal(Tool, mark.Held);
    }

    [Fact]
    public void GoneIsLetGo()
    {
        // Taken up by oneself, where the picture of the ground has it still, or gone from the ground.
        Assert.Equal(default, After(Tool, Sees with { Carried = [new(4, GearThings.TestTool, GearPlace.None)] }));
        Assert.Equal(default, After(Tool, Sees with { Things = [Sees.Things[1]] }));
        Assert.Equal(default, After(TheSilo, Sees with { HasSilo = false }));
        Assert.Equal(default, After(TheBoard, Sees with { HasOutpost = false }));
        Assert.Equal(default, After(new(PointedKind.Buoy, 99), Sees));
        Assert.Equal((Tool, Torch, TheSilo, TheBoard, new(PointedKind.Buoy, 1)), (After(Tool, Sees), After(Torch, Sees), After(TheSilo, Sees), After(TheBoard, Sees), After(new(PointedKind.Buoy, 1), Sees)));
    }

    // No click marks in silence: a buoy stands in every world, also in one without the town.
    [Fact]
    public void WhateverHasItsNameSaidIsThereToMark()
    {
        foreach (var sees in new[] { Sees, Sees with { HasOutpost = false }, Sees with { HasSilo = false }, Sees with { HasOutpost = false, HasSilo = false, Things = [] } })
        {
            var all = new[] { Tool, Torch, TheSilo, TheBoard }.Concat(BuoyLine.WithWorld.Select(b => new Pointed(PointedKind.Buoy, b.Id))).ToList();
            Assert.Contains(all, what => GuiPointed.Says(sees, what) is not null);
            Assert.All(all.Where(what => GuiPointed.Says(sees, what) is not null), what => Assert.Equal(what, After(what, sees)));
        }
    }

    [Theory]
    [MemberData(nameof(AllThatIsMarked))]
    public void TenSecondsOutOfReachIsLetGo(PointedKind kind, int id)
    {
        var what = new Pointed(kind, id);
        var (away, near) = (Sees with { XCm = 20_000, ZCm = 20_000 }, At(what));
        var mark = new ThingMark();
        mark.Click(what, 1_000);
        mark.Look(away, 1_000 + ThingMark.AwayMs - 1);
        Assert.Equal(what, mark.Held);
        if (near is null)
        {
            // Nothing is ever done with it, and it goes also from under one's feet.
            mark.Look(Sees with { XCm = BuoyLine.WithWorld.Single(b => b.Id == 1).XCm, ZCm = BuoyLine.WithWorld.Single(b => b.Id == 1).ZCm }, 1_000 + ThingMark.AwayMs);
            Assert.Equal(default, mark.Held);
            return;
        }

        // Within reach meanwhile: it begins anew.
        mark.Look(near, 11_000);
        mark.Look(near, 90_000);
        mark.Look(away, 90_000 + ThingMark.AwayMs - 1);
        Assert.Equal(what, mark.Held);
        mark.Look(away, 90_000 + ThingMark.AwayMs);
        Assert.Equal(default, mark.Held);
    }

    [Fact]
    public void WalkingUpToItWithinTheTimeKeepsIt()
    {
        var mark = new ThingMark();
        mark.Click(Torch, 0);
        for (var ms = 0; ms <= 60_000; ms += 50)
        {
            mark.Look(Sees with { XCm = Math.Min(Far, ms / 2) }, ms);
            Assert.Equal(Torch, mark.Held);
        }
    }

    // As for a person: the time is counted from the first click, and after it is let go a click marks it anew.
    [Fact]
    public void AClickOnItAgainDoesNothing()
    {
        var mark = new ThingMark();
        Assert.True(mark.Click(Torch, 0));
        Assert.False(mark.Click(Torch, 9_000));
        mark.Look(Sees, ThingMark.AwayMs - 1);
        Assert.Equal(Torch, mark.Held);
        mark.Look(Sees, ThingMark.AwayMs);
        Assert.Equal(default, mark.Held);
        Assert.True(mark.Click(Torch, 11_000));
        Assert.True(mark.Click(Tool, 11_100));
        Assert.False(mark.Click(default, 11_200));
        Assert.False(mark.Click(new(PointedKind.Player, 7), 11_300));
        Assert.Equal(Tool, mark.Held);
    }

    [Fact]
    public void LetGoLeavesNothing()
    {
        var mark = new ThingMark();
        mark.LetGo();
        mark.Click(Tool, 0);
        mark.LetGo();
        Assert.Equal(default, mark.Held);
        mark.Look(Sees, 10);
        Assert.Equal(default, mark.Held);
    }

    // A thing by the hand's reach, the silo by its own, a place by whose turn it is, and a backpack as the server says that it can be emptied.
    [Fact]
    public void WhatIsInReachIsWhatEIsFor()
    {
        bool Reaches(ClientSees sees, Pointed what) => GuiMatch.IsInReach(sees, what);
        Assert.True(Reaches(Sees with { XCm = 100 - Cell.PickUpReachCm }, Tool));
        Assert.False(Reaches(Sees with { XCm = 99 - Cell.PickUpReachCm }, Tool));
        Assert.True(Reaches(Sees with { XCm = Silo.XCm - Silo.ReachCm, ZCm = Silo.ZCm }, TheSilo));
        Assert.False(Reaches(Sees with { XCm = Silo.XCm - Silo.ReachCm - 1, ZCm = Silo.ZCm }, TheSilo));

        var atTheBoard = At(TheBoard)!;
        Assert.True(Reaches(atTheBoard, TheBoard));
        Assert.False(Reaches(atTheBoard, new(PointedKind.Place, (int)OutpostPlace.Bank)));
        Assert.False(Reaches(atTheBoard with { HasOutpost = false }, TheBoard));

        var lies = Sees with { Things = [new(Pack, 100, 0, CrateRecipeWire.Of(Backpacks.Recipe))] };
        Assert.False(Reaches(lies, new(PointedKind.Thing, Pack)));
        var told = new DistressFacts();
        told.Take(new BackpackNear(Pack, 2, 450, []), 0);
        Assert.True(Reaches(lies with { Distress = told }, new(PointedKind.Thing, Pack)));

        // Another's lies there too, and the server tells of the one.
        var other = new Pointed(PointedKind.Thing, Backpacks.IdOf(3, 1));
        Assert.False(Reaches(lies with { Distress = told, Things = [.. lies.Things, new(other.Id, 100, 0, CrateRecipeWire.Of(Backpacks.Recipe))] }, other));

        Assert.False(Reaches(Sees with { Others = [new(7, 2, 0, 0)] }, new(PointedKind.Player, 7)));
        Assert.False(Reaches(Sees, default));
    }

    private static Pointed After(Pointed what, ClientSees sees)
    {
        var mark = new ThingMark();
        mark.Click(what, 0);
        mark.Look(sees, 50);
        return mark.Held;
    }

    // Where one stands with it in reach; null for what never is.
    private static ClientSees? At(Pointed what) => what.Kind switch
    {
        PointedKind.Thing => Sees with { XCm = Sees.Things.Single(t => t.Id == what.Id).XCm },
        PointedKind.Silo => Sees with { XCm = Silo.XCm - 200, ZCm = Silo.ZCm },
        PointedKind.Place => Sees with { XCm = Outpost.Of((OutpostPlace)what.Id).XCm, ZCm = Outpost.Of((OutpostPlace)what.Id).ZCm },
        _ => null,
    };
}
