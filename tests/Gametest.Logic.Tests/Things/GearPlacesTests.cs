using Gametest.Logic.Things;
using Xunit;

namespace Gametest.Logic.Tests.Things;

public class GearPlacesTests
{
    [Fact]
    public void ThereAreSeventeenPlacesInFourGroups()
    {
        Assert.Equal(17, GearPlaces.All.Count);
        Assert.Equal(17, GearPlaces.Count);
        Assert.Equal(8, GearPlaces.In(GearGroup.Armour).Count);
        Assert.Equal(4, GearPlaces.In(GearGroup.LayersAndCarriers).Count);
        Assert.Equal(2, GearPlaces.In(GearGroup.Modules).Count);
        Assert.Equal(3, GearPlaces.In(GearGroup.Hands).Count);
        var together = new[] { GearGroup.Armour, GearGroup.LayersAndCarriers, GearGroup.Modules, GearGroup.Hands }
            .SelectMany(GearPlaces.In);
        Assert.Equal(GearPlaces.All, together);
    }

    [Fact]
    public void ThePlacesKeepTheConceptsOrder()
    {
        Assert.Equal(GearPlace.Helmet, GearPlaces.All[0]);
        Assert.Equal(1, (byte)GearPlace.Helmet);
        Assert.Equal(GearPlace.Belt, GearPlaces.All[7]);
        Assert.Equal(8, (byte)GearPlace.Belt);
        Assert.Equal(GearPlace.Backpack, GearPlaces.All[11]);
        Assert.Equal(12, (byte)GearPlace.Backpack);
        Assert.Equal(GearPlace.Tool, GearPlaces.All[16]);
        Assert.Equal(17, (byte)GearPlace.Tool);
        Assert.Equal(GearGroup.Armour, GearPlaces.GroupOf(GearPlace.Belt));
        Assert.Equal(GearGroup.Armour, GearPlaces.GroupOf(GearPlace.Helmet));
        Assert.Equal(GearGroup.LayersAndCarriers, GearPlaces.GroupOf(GearPlace.Undersuit));
        Assert.Equal(GearGroup.LayersAndCarriers, GearPlaces.GroupOf(GearPlace.Backpack));
        Assert.Equal(GearGroup.Modules, GearPlaces.GroupOf(GearPlace.SuitModule1));
        Assert.Equal(GearGroup.Modules, GearPlaces.GroupOf(GearPlace.SuitModule2));
        Assert.Equal(GearGroup.Hands, GearPlaces.GroupOf(GearPlace.MainWeapon));
        Assert.Equal(GearGroup.Hands, GearPlaces.GroupOf(GearPlace.Tool));
    }

    [Fact]
    public void NoneIsNotAPlace()
    {
        Assert.False(GearPlaces.IsPlace(0));
        Assert.False(GearPlaces.IsPlace(18));
        Assert.True(GearPlaces.IsPlace(1));
        Assert.True(GearPlaces.IsPlace(17));
        Assert.Throws<ArgumentOutOfRangeException>(() => GearPlaces.GroupOf(GearPlace.None));
        Assert.Throws<ArgumentOutOfRangeException>(() => GearPlaces.GroupOf((GearPlace)18));
    }

    [Fact]
    public void TheTestToolGoesInTheToolHandOnly()
    {
        Assert.Equal([GearPlace.Tool], GearPlaces.PlacesFor(ThingKind.Tool));
        Assert.True(GearPlaces.Goes(ThingKind.Tool, GearPlace.Tool));
        Assert.False(GearPlaces.Goes(ThingKind.Tool, GearPlace.MainWeapon));
        Assert.False(GearPlaces.Goes(ThingKind.Tool, GearPlace.Sidearm));
    }

    [Fact]
    public void TheTestSuitGoesInTheChestPlateOnly()
    {
        Assert.Equal([GearPlace.ChestPlate], GearPlaces.PlacesFor(ThingKind.Suit));
        Assert.True(GearPlaces.Goes(ThingKind.Suit, GearPlace.ChestPlate));
        Assert.False(GearPlaces.Goes(ThingKind.Suit, GearPlace.Undersuit));
    }

    [Fact]
    public void CratesAndCellsGoNowhere()
    {
        Assert.Empty(GearPlaces.PlacesFor(ThingKind.Crate));
        Assert.Empty(GearPlaces.PlacesFor(ThingKind.Pack));
        Assert.Empty(GearPlaces.PlacesFor(ThingKind.Cassette));
        Assert.False(GearPlaces.Goes(ThingKind.Pack, GearPlace.Belt));
    }

    [Fact]
    public void AHandMoveTakesThreeSecondsAndAnyOtherTen()
    {
        Assert.Equal(3, GearPlaces.HandSeconds);
        Assert.Equal(10, GearPlaces.WornSeconds);
        Assert.Equal(3, GearPlaces.MoveSeconds(GearPlace.None, GearPlace.Tool));
        Assert.Equal(3, GearPlaces.MoveSeconds(GearPlace.Tool, GearPlace.None));
        Assert.Equal(10, GearPlaces.MoveSeconds(GearPlace.None, GearPlace.ChestPlate));
        Assert.Equal(10, GearPlaces.MoveSeconds(GearPlace.ChestPlate, GearPlace.None));
        Assert.Throws<ArgumentException>(() => GearPlaces.MoveSeconds(GearPlace.None, GearPlace.None));
    }

    [Fact]
    public void TheTorchGoesOnlyInTheToolHand()
    {
        Assert.Equal([GearPlace.Tool], GearPlaces.PlacesFor(ThingKind.Torch));
        Assert.True(GearPlaces.Goes(ThingKind.Torch, GearPlace.Tool));
        foreach (var place in GearPlaces.All.Where(p => p != GearPlace.Tool))
        {
            Assert.False(GearPlaces.Goes(ThingKind.Torch, place));
        }
    }

    [Fact]
    public void ASwapTakesFourSeconds()
    {
        Assert.Equal(4, GearPlaces.SwapSeconds);
        Assert.Equal(4, GearPlaces.SecondsOf(new GearMove(8, GearPlace.None, GearPlace.Tool, 140, 7)));
        Assert.Equal(3, GearPlaces.SecondsOf(new GearMove(8, GearPlace.None, GearPlace.Tool, 140)));
        Assert.Equal(10, GearPlaces.SecondsOf(new GearMove(6, GearPlace.None, GearPlace.ChestPlate, 140)));
    }
}
