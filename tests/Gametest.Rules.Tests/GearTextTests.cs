using Gametest.Logic.Things;

namespace Gametest.Rules.Tests;

// The words for the hands, what is worn, what is in the backpack, and a move's seconds left.
public class GearTextTests
{
    private static readonly CrateRecipe T = GearThings.TestTool;
    private static readonly CrateRecipe S = GearThings.TestSuit;
    private static readonly CrateRecipe C = CrateRecipe.First;

    [Fact]
    public void NothingCarriedHasNoHandsLine() =>
        Assert.Equal("", GearText.Hands([], null));

    [Fact]
    public void EmptyHandsAreNamed() =>
        Assert.Equal("hands: main weapon empty, sidearm empty, tool empty", GearText.Hands([T], [0]));

    [Fact]
    public void ThePlacedToolIsNamedInItsHand() =>
        Assert.Equal("hands: main weapon empty, sidearm empty, tool breaching tool", GearText.Hands([C, T], [0, 17]));

    [Fact]
    public void WithoutPlacesTheToolIsInTheBackpack() =>
        Assert.Equal("hands: main weapon empty, sidearm empty, tool empty", GearText.Hands([T], null));

    [Fact]
    public void NothingWornIsEmpty() =>
        Assert.Equal("", GearText.Worn([T, S], [17, 0]));

    [Fact]
    public void TheSuitIsWornOnTheChestPlate() =>
        Assert.Equal("worn: chest plate test suit", GearText.Worn([T, S], [17, 3]));

    [Fact]
    public void WornThingsComeInPlaceOrder() =>
        Assert.Equal("worn: helmet crate, chest plate test suit", GearText.Worn([S, C], [3, 1]));

    [Fact]
    public void NothingCarriedHasNoBackpackLine() =>
        Assert.Equal("", GearText.InBackpack([], null));

    [Fact]
    public void ThingsInNoPlaceAreListedInCarriedOrder() =>
        Assert.Equal("in the backpack: breaching tool, crate, cell pack", GearText.InBackpack([T, C, CellThings.Pack], [0, 0, 0]));

    [Fact]
    public void EverythingPlacedLeavesNothing() =>
        Assert.Equal("in the backpack: nothing", GearText.InBackpack([T], [17]));

    [Fact]
    public void ANullPlacesListReadsAsAllInTheBackpack() =>
        Assert.Equal("in the backpack: breaching tool", GearText.InBackpack([T], null));

    [Fact]
    public void ATakeInHandReadsItsSeconds() =>
        Assert.Equal("taking the breaching tool in hand: 3 s", GearText.Moving(T, GearPlace.None, GearPlace.Tool, 3));

    [Fact]
    public void APutAwayFromAHandReadsItsSeconds() =>
        Assert.Equal("putting the breaching tool in the backpack: 2 s", GearText.Moving(T, GearPlace.Tool, GearPlace.None, 2));

    [Fact]
    public void PuttingOnReadsItsSeconds() =>
        Assert.Equal("putting on the test suit: 10 s", GearText.Moving(S, GearPlace.None, GearPlace.ChestPlate, 10));

    [Fact]
    public void TakingOffReadsItsSeconds() =>
        Assert.Equal("taking off the test suit: 1 s", GearText.Moving(S, GearPlace.ChestPlate, GearPlace.None, 1));

    [Fact]
    public void ASwapIsNamed()
    {
        Assert.Equal(
            "swapping the breaching tool for the cutting torch: 3 s",
            GearText.Swapping(T, GearThings.CuttingTorch, 3));
        Assert.Equal(
            "swapping the cutting torch for the breaching tool: 1 s",
            GearText.Swapping(GearThings.CuttingTorch, T, 1));
    }

    [Fact]
    public void ASwapWithoutARecipeThrows()
    {
        Assert.Throws<ArgumentException>(() => GearText.Swapping(null!, T, 3));
        Assert.Throws<ArgumentException>(() => GearText.Swapping(T, null!, 3));
    }

    [Fact]
    public void AMoveWithANullRecipeThrows() =>
        Assert.Throws<ArgumentException>(() => GearText.Moving(null!, GearPlace.None, GearPlace.Tool, 3));

    [Theory]
    [InlineData(30, 0L, 3)]
    [InlineData(30, 1L, 3)]
    [InlineData(31, 0L, 4)]
    [InlineData(30, 2000L, 1)]
    [InlineData(30, 2001L, 1)]
    [InlineData(30, 3000L, 0)]
    [InlineData(30, 9000L, 0)]
    public void SecondsLeftRoundsUpAndStopsAtZero(int turnsLeft, long msSince, int expected) =>
        Assert.Equal(expected, GearText.SecondsLeft(turnsLeft, msSince));

    [Theory]
    [InlineData(GearPlace.Helmet, "helmet")]
    [InlineData(GearPlace.ShoulderGuards, "shoulder guards")]
    [InlineData(GearPlace.ChestPlate, "chest plate")]
    [InlineData(GearPlace.ArmGuards, "arm guards")]
    [InlineData(GearPlace.Gloves, "gloves")]
    [InlineData(GearPlace.LegGuards, "leg guards")]
    [InlineData(GearPlace.Boots, "boots")]
    [InlineData(GearPlace.Belt, "belt")]
    [InlineData(GearPlace.Undersuit, "undersuit")]
    [InlineData(GearPlace.Cloak, "cloak")]
    [InlineData(GearPlace.Harness, "harness")]
    [InlineData(GearPlace.Backpack, "backpack")]
    [InlineData(GearPlace.SuitModule1, "suit module 1")]
    [InlineData(GearPlace.SuitModule2, "suit module 2")]
    [InlineData(GearPlace.MainWeapon, "main weapon")]
    [InlineData(GearPlace.Sidearm, "sidearm")]
    [InlineData(GearPlace.Tool, "tool")]
    public void EachPlaceHasItsWord(GearPlace place, string expected) =>
        Assert.Equal(expected, GearText.PlaceName(place));

    [Fact]
    public void NoPlaceHasNoName() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => GearText.PlaceName(GearPlace.None));
}
