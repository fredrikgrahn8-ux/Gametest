using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// A member presses an ability of the tool in its tool hand: the cell says which, or why not, and changes nothing.
public class CellAbilityTests
{
    private const int Tool = 5;
    private const int Torch = 7;
    private const int Suit = 6;
    private const int Crate = 2;

    private static (int Id, int XCm, int ZCm, CrateRecipe Recipe)[] Things(int x) =>
    [
        (Tool, x + 100, 0, GearThings.TestTool),
        (Torch, x + 100, 0, GearThings.CuttingTorch),
        (Suit, x + 100, 0, GearThings.TestSuit),
        (Crate, x + 100, 0, CrateRecipe.First),
    ];

    // The breaching tool, the torch, the test suit and a crate a metre east of member 1 at x; member 2 two metres east.
    private static Cell Laid(int x = 0, bool silo = false)
    {
        var cell = new Cell { GroundThings = Things(x), Silo = silo };
        cell.Join(1, new State(x, 0, 0), "abc");
        cell.Join(2, new State(x + 200, 0, 0), "abc");
        cell.TakeThings(new ThingsReply([]), 0);
        return cell;
    }

    private static void PickUp(Cell cell, int thing, uint turn)
    {
        var action = cell.TryPickUp(1, thing, turn);
        Assert.Equal(ThingRefusal.None, action.Refusal);
        cell.Settle(action.Booking!.Key, BookOutcome.Booked, turn);
    }

    // Member 1 carrying these things, all in the backpack, at turn 2.
    private static Cell Carrying(params int[] things)
    {
        var cell = Laid();
        cell.Tick(1);
        foreach (var thing in things)
        {
            PickUp(cell, thing, 1);
        }

        cell.Tick(2);
        return cell;
    }

    // Ticks from one turn to another, both included, ending the moves whose turn has come.
    private static void Run(Cell cell, uint from, uint to)
    {
        for (var turn = from; turn <= to; turn++)
        {
            cell.Tick(turn);
            cell.FinishMoves(turn);
        }
    }

    // Puts a thing of member 1's in a place, starting at the turn, and runs until the move has ended; returns the turn after.
    private static uint Place(Cell cell, int thing, GearPlace place, uint turn)
    {
        cell.Tick(turn);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, thing, (byte)place, turn));
        var seconds = GearPlaces.MoveSeconds(cell.PlaceOf(1, thing), place);
        var end = turn + (uint)(seconds * 10);
        Run(cell, turn + 1, end);
        Assert.Equal(place, cell.PlaceOf(1, thing));
        return end + 1;
    }

    private static AbilityPress Heard(ThingKind tool, ToolAbility ability) => new(ThingRefusal.None, tool, ability);

    [Fact]
    public void TheBreachingToolInHandGivesItsTwo()
    {
        var cell = Carrying(Tool);
        Place(cell, Tool, GearPlace.Tool, 3);

        Assert.Equal(Heard(ThingKind.Tool, ToolAbility.FreezeTheCounter), cell.TryUseAbility(1, Tool, 1));
        Assert.Equal(Heard(ThingKind.Tool, ToolAbility.ReadTheLock), cell.TryUseAbility(1, Tool, 2));
    }

    [Fact]
    public void TheTorchInHandGivesItsTwo()
    {
        var cell = Carrying(Torch);
        Place(cell, Torch, GearPlace.Tool, 3);

        Assert.Equal(Heard(ThingKind.Torch, ToolAbility.CoolTheCut), cell.TryUseAbility(1, Torch, 1));
        Assert.Equal(Heard(ThingKind.Torch, ToolAbility.Brace), cell.TryUseAbility(1, Torch, 2));
    }

    [Fact]
    public void APressNamesTheToolInHand()
    {
        var cell = Carrying(Tool, Torch);
        Place(cell, Tool, GearPlace.Tool, 3);

        Assert.Equal(GearPlace.None, cell.PlaceOf(1, Torch));
        Assert.Equal(ThingRefusal.NotInHand, cell.TryUseAbility(1, Torch, 1)!.Value.Refusal);
        Assert.Equal(Heard(ThingKind.Tool, ToolAbility.FreezeTheCounter), cell.TryUseAbility(1, Tool, 1));
    }

    [Fact]
    public void APressDuringAChangeIsTheToolStillInHand()
    {
        var cell = Carrying(Tool, Torch);
        var t = Place(cell, Tool, GearPlace.Tool, 3);

        cell.Tick(t);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Tool, 0, t));
        Run(cell, t + 1, t + 10);
        Assert.Equal(Heard(ThingKind.Tool, ToolAbility.FreezeTheCounter), cell.TryUseAbility(1, Tool, 1));

        Run(cell, t + 11, t + 30);
        Assert.Equal(GearPlace.None, cell.PlaceOf(1, Tool));
        Assert.Equal(ThingRefusal.NotInHand, cell.TryUseAbility(1, Tool, 1)!.Value.Refusal);

        Run(cell, t + 31, t + 31);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, t + 31));
        Run(cell, t + 32, t + 40);
        Assert.Equal(ThingRefusal.NotInHand, cell.TryUseAbility(1, Torch, 2)!.Value.Refusal);

        Run(cell, t + 41, t + 61);
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, Torch));
        Assert.Equal(Heard(ThingKind.Torch, ToolAbility.Brace), cell.TryUseAbility(1, Torch, 2));
    }

    [Fact]
    public void EveryBadPressIsARefusal()
    {
        var cell = Carrying(Tool, Suit);
        var next = Place(cell, Tool, GearPlace.Tool, 3);
        next = Place(cell, Suit, GearPlace.ChestPlate, next);
        PickUp(cell, Crate, next);

        Assert.Equal(ThingRefusal.NoSuchAbility, cell.TryUseAbility(1, Tool, 0)!.Value.Refusal);
        Assert.Equal(ThingRefusal.NoSuchAbility, cell.TryUseAbility(1, Tool, 3)!.Value.Refusal);
        Assert.Equal(ThingRefusal.NoSuchAbility, cell.TryUseAbility(1, Tool, 255)!.Value.Refusal);
        Assert.Equal(ThingRefusal.NotYours, cell.TryUseAbility(1, 0, 1)!.Value.Refusal);
        Assert.Equal(ThingRefusal.NotYours, cell.TryUseAbility(1, -1, 1)!.Value.Refusal);
        Assert.Equal(ThingRefusal.NotYours, cell.TryUseAbility(1, 99, 1)!.Value.Refusal);
        Assert.Equal(ThingRefusal.NotYours, cell.TryUseAbility(1, Torch, 1)!.Value.Refusal);
        Assert.Equal(ThingRefusal.NotYours, cell.TryUseAbility(1, int.MinValue, 2)!.Value.Refusal);
        Assert.Equal(ThingRefusal.NotInHand, cell.TryUseAbility(1, Crate, 1)!.Value.Refusal);
        Assert.Equal(ThingRefusal.NotInHand, cell.TryUseAbility(1, Suit, 1)!.Value.Refusal);
        Assert.Null(cell.TryUseAbility(3, Tool, 1));
        Assert.Null(cell.TryUseAbility(3, Tool, 0));

        Assert.NotNull(cell.TryGive(1, Crate, 2, next).Booking);
        Assert.Equal(ThingRefusal.NotFree, cell.TryUseAbility(1, Crate, 1)!.Value.Refusal);
        Assert.Equal(ThingRefusal.NoSuchAbility, cell.TryUseAbility(1, Crate, 0)!.Value.Refusal);
        Assert.Equal(Heard(ThingKind.Tool, ToolAbility.ReadTheLock), cell.TryUseAbility(1, Tool, 2));
    }

    [Fact]
    public void AnAbilityChangesNothingYet()
    {
        var pressed = Laid(Silo.XCm, silo: true);
        var twin = Laid(Silo.XCm, silo: true);
        List<JobNow> pressedJobs = [];
        List<JobNow> twinJobs = [];
        foreach (var cell in new[] { pressed, twin })
        {
            cell.Tick(1);
            PickUp(cell, Tool, 1);
            PickUp(cell, Suit, 1);
            cell.Tick(2);
            var next = Place(cell, Tool, GearPlace.Tool, 3);
            cell.Tick(next);
            Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Suit, (byte)GearPlace.ChestPlate, next));
        }

        var start = 3u + 31u;
        List<OwnSignature?> pressedSignatures = [];
        List<OwnSignature?> twinSignatures = [];
        for (var turn = start + 1; turn <= start + 10; turn++)
        {
            foreach (var cell in new[] { pressed, twin })
            {
                cell.Update(1, PlayerState.Of(turn, new State(Silo.XCm, 0, 0), false, true, (byte)WorkWay.Fast));
                if (cell == pressed)
                {
                    Assert.Equal(ThingRefusal.None, cell.TryUseAbility(1, Tool, (byte)(1 + (turn % 2)))!.Value.Refusal);
                }

                (cell == pressed ? pressedJobs : twinJobs).AddRange(cell.Work(turn).Where(s => s.PlayerId == 1).Select(s => s.Message));
                var you = cell.Tick(turn).Single(t => t.PlayerId == 1).Message.You!;
                (cell == pressed ? pressedSignatures : twinSignatures).Add(you.Signature);
                cell.FinishMoves(turn);
            }
        }

        Assert.Equal(twinSignatures, pressedSignatures);
        Assert.Equal(twinJobs, pressedJobs);
        Assert.Equal(twin.JobOf(1), pressed.JobOf(1));
        Assert.True(pressed.JobOf(1)!.Working);
        Assert.Equal(twin.SiloOre, pressed.SiloOre);
        Assert.Equal(twin.Members, pressed.Members);
        Assert.Equal(twin.MovementOf(1), pressed.MovementOf(1));
        Assert.Equal(twin.CarriedBy(1), pressed.CarriedBy(1));
        Assert.Equal(twin.CarriedG(1), pressed.CarriedG(1));
        var (a, b) = (twin.BackpackOf(1)!, pressed.BackpackOf(1)!);
        Assert.Equal(a.Places, b.Places);
        Assert.Equal(Suit, b.MovingThingId);
        Assert.Equal(a.MovingThingId, b.MovingThingId);
        Assert.Equal(a.MovingTo, b.MovingTo);
        Assert.Equal(a.MovingTurnsLeft, b.MovingTurnsLeft);
        Assert.Equal(a.Refusal, b.Refusal);
    }

    [Fact]
    public void ThePressHoldsNothingAcrossAHandOver()
    {
        var cell = Carrying(Tool);
        Place(cell, Tool, GearPlace.Tool, 3);
        Assert.Equal(Heard(ThingKind.Tool, ToolAbility.ReadTheLock), cell.TryUseAbility(1, Tool, 2));

        var handOver = cell.Release(1)!;
        var taker = new Cell { GroundThings = Things(0) };
        taker.Adopt(handOver);

        Assert.Equal(Heard(ThingKind.Tool, ToolAbility.ReadTheLock), taker.TryUseAbility(1, Tool, 2));
        Assert.Equal(Heard(ThingKind.Tool, ToolAbility.FreezeTheCounter), taker.TryUseAbility(1, Tool, 1));
    }
}
