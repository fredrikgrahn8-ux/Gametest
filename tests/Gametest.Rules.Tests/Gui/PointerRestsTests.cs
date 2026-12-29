using Gametest.Logic.Things;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// The squares move under a pointer that stands still: what slides in under it was never pointed at.
public class PointerRestsTests
{
    private static readonly BagSquares Squares = BagSquares.In(173, 245, 1024, 2, 120, 104, 0);

    private readonly PointerRests pointer = new();

    [Fact]
    public void BeforeItMovesItIsOnNothing()
    {
        Assert.Null(pointer.At);
        pointer.Shifted();
        Assert.Null(pointer.At);
    }

    [Fact]
    public void ItIsWhereItWasMoved()
    {
        pointer.Moved(12, 34);
        Assert.Equal((12f, 34f), pointer.At);
        pointer.Moved(-5, 2_000);
        Assert.Equal((-5f, 2_000f), pointer.At);
    }

    // The bag shuts and opens again with the second square where the pointer stands: a press there is on nothing, and a pixel to the side on it.
    [Fact]
    public void ASquareThatSlidInIsNotPointedAt()
    {
        var (left, top, _, _) = Squares.Of(1);
        pointer.Moved(left + 5, top + 5);
        Assert.Equal(1, Under());
        pointer.Shifted();
        Assert.Null(Under());
        pointer.Moved(left + 6, top + 5);
        Assert.Equal(1, Under());
    }

    // A comrade gives a thing, or puts one in the silo, and it takes the first free square: just where the pointer rests. What was chosen
    // stays so, and an E on its way is for that, until the pointer moves. What the player has put there is chosen already, and lifted again at once.
    [Fact]
    public void AGiftThatLandsUnderItIsNotChosen()
    {
        const int InSilo = Spots.BoxFirst - 2;
        var before = BagDropTests.AtTheSilo with { ChosenSlot = 0 };
        var given = before with { Carried = [.. before.Carried, new(41, GearThings.CuttingTorch, GearPlace.None)], Slots = [.. new BagSlots().Look([.. before.Carried], before.Ore), new(9, ThingKind.Torch, [41], 0)] };
        Assert.True(GuiMatch.CameUnder(before, given, 9));
        Assert.False(GuiMatch.CameUnder(before, given, 8));
        Assert.False(GuiMatch.CameUnder(before, given, 1));
        Assert.False(GuiMatch.CameUnder(before, given, null));
        Assert.False(GuiMatch.CameUnder(given, given, 9));
        Assert.False(GuiMatch.CameUnder(before, given with { ChosenSlot = 9 }, 9));

        var put = before with { Beside = BagDropTests.Told(25, (22, GearThings.CuttingTorch, 0)) };
        Assert.True(GuiMatch.CameUnder(before with { Beside = BagDropTests.Told(25) }, put, Spots.BoxFirst - 1));
        Assert.False(GuiMatch.CameUnder(before with { Beside = BagDropTests.Told(25) }, put, InSilo));
    }

    private int? Under() => pointer.At is var (x, y) ? Squares.SlotAt(x, y) : null;
}
