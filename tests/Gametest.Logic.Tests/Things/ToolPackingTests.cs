using Gametest.Logic.Things;
using Xunit;

namespace Gametest.Logic.Tests.Things;

public class ToolPackingTests
{
    [Fact]
    public void InHandWins()
    {
        IReadOnlyList<(ThingKind, GearPlace)> carried = [(ThingKind.Torch, GearPlace.Tool), (ThingKind.Torch, GearPlace.None)];

        Assert.Equal(ToolWhere.InHand, ToolPacking.Where(ThingKind.Torch, carried, ThingKind.Torch));
    }

    [Fact]
    public void ComingToHand()
    {
        IReadOnlyList<(ThingKind, GearPlace)> carried = [(ThingKind.Torch, GearPlace.None), (ThingKind.Tool, GearPlace.Tool)];

        Assert.Equal(ToolWhere.ComingToHand, ToolPacking.Where(ThingKind.Torch, carried, ThingKind.Torch));
    }

    [Fact]
    public void PackedIsInTheBackpack()
    {
        IReadOnlyList<(ThingKind, GearPlace)> carried = [(ThingKind.Torch, GearPlace.None)];

        Assert.Equal(ToolWhere.Packed, ToolPacking.Where(ThingKind.Torch, carried, null));
    }

    [Fact]
    public void NotPackedWhenNoneIsCarried()
    {
        Assert.Equal(ToolWhere.NotPacked, ToolPacking.Where(ThingKind.Torch, [], null));
    }

    [Fact]
    public void AToolOfTheOtherKindDoesNotCount()
    {
        IReadOnlyList<(ThingKind, GearPlace)> carried = [(ThingKind.Tool, GearPlace.Tool)];

        Assert.Equal(ToolWhere.NotPacked, ToolPacking.Where(ThingKind.Torch, carried, null));
    }

    [Fact]
    public void NoCarriedListThrows()
    {
        Assert.Throws<ArgumentNullException>(() => ToolPacking.Where(ThingKind.Torch, null!, null));
    }
}
