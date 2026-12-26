using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// What the client picks from what it sees.
public class ThingPickTests
{
    private static ThingSeen At(int id, int x, int z) => new(id, x, z, default);

    [Fact]
    public void TheNearestCrateWithinReachIsPicked() =>
        Assert.Equal(2, ThingPick.NearestCrate([At(1, 150, 0), At(2, 50, 50)], 0, 0, 200));

    [Fact]
    public void ACrateOutsideReachIsNotPickedSoTheServerChooses() =>
        Assert.Equal(0, ThingPick.NearestCrate([At(1, 201, 0)], 0, 0, 200));

    [Fact]
    public void ACrateExactlyAtReachIsPicked() =>
        Assert.Equal(1, ThingPick.NearestCrate([At(1, 200, 0)], 0, 0, 200));

    [Fact]
    public void NothingSeenIsZero() =>
        Assert.Equal(0, ThingPick.NearestCrate([], 0, 0, 200));

    [Fact]
    public void TheNearestPlayerIsPickedEvenOutOfReach() =>
        Assert.Equal(7, ThingPick.NearestPlayer([(5, 900, 0), (7, 400, 0)], 0, 0));

    [Fact]
    public void NoPlayerIsZero() =>
        Assert.Equal(0, ThingPick.NearestPlayer([], 0, 0));

    [Fact]
    public void ACrateAlreadyCarriedIsNotPicked()
    {
        var recipe = CrateRecipeWire.Of(Gametest.Logic.Things.CrateRecipe.First);
        ThingSeen[] seen = [new(1, 10, 0, recipe), new(2, 50, 0, recipe)];

        Assert.Equal(2, ThingPick.NearestCrate(seen, 0, 0, 200, [1]));
        Assert.Equal(0, ThingPick.NearestCrate(seen, 0, 0, 200, [1, 2]));
        Assert.Equal(1, ThingPick.NearestCrate(seen, 0, 0, 200, []));
    }

    private static readonly CrateRecipe Crate = CrateRecipe.First;
    private static readonly CrateRecipe Tool = GearThings.TestTool;
    private static readonly CrateRecipe Torch = GearThings.CuttingTorch;

    [Fact]
    public void HandWithNoToolInTheToolHandAsksTheServer()
    {
        Assert.Equal((0, (byte)17), ThingPick.ForHand([5, 6], [Crate, Crate], [0, 3], 0));
        Assert.Equal((0, (byte)17), ThingPick.ForHand([5, 6], [Crate, Crate], null, 0));
    }

    [Fact]
    public void HandWithTwoToolsSwaps()
    {
        Assert.Equal((6, (byte)17), ThingPick.ForHand([5, 6], [Tool, Torch], [17, 0], 0));
        Assert.Equal((4, (byte)17), ThingPick.ForHand([5, 6, 4], [Tool, Torch, Tool], [0, 17, 0], 0));
        Assert.Equal((6, (byte)17), ThingPick.ForHand([5, 6, 4], [Tool, Torch, Tool], [17, 0, 0], 0));
    }

    [Fact]
    public void HandWithOneToolPutsItBack() =>
        Assert.Equal((5, (byte)0), ThingPick.ForHand([5, 4], [Tool, Crate], [17, 0], 0));

    [Fact]
    public void HandTakesTheNextToolAfterTheLastHeld()
    {
        IReadOnlyList<int> carried = [4, 5, 6];
        IReadOnlyList<CrateRecipe> recipes = [Crate, Tool, Torch];
        IReadOnlyList<byte> places = [0, 0, 0];

        Assert.Equal((5, (byte)17), ThingPick.ForHand(carried, recipes, places, 0));
        Assert.Equal((6, (byte)17), ThingPick.ForHand(carried, recipes, places, 5));
        Assert.Equal((5, (byte)17), ThingPick.ForHand(carried, recipes, places, 6));
    }

    [Fact]
    public void HandWithOneToolTakesIt() =>
        Assert.Equal((5, (byte)17), ThingPick.ForHand([4, 5], [Crate, Tool], [0, 0], 5));

    [Fact]
    public void HandWithNoToolAsksTheServer() =>
        Assert.Equal((0, (byte)17), ThingPick.ForHand([4, 5], [Crate, Crate], [0, 0], 0));

    [Fact]
    public void AStaleLastHeldStartsFromTheTop() =>
        Assert.Equal((5, (byte)17), ThingPick.ForHand([4, 5, 6], [Crate, Tool, Torch], [0, 0, 0], 99));

    [Fact]
    public void ShortRecipesAreRefused() =>
        Assert.Throws<ArgumentException>(() => ThingPick.ForHand([4, 5], [Crate], [0, 0], 0));

    [Fact]
    public void ABackpackAndTheOpenSiloAreEmptiedAndAnythingElseIsPickedUp()
    {
        var backpack = Gametest.Logic.Outposts.Backpacks.IdOf(1, 1);
        Assert.Equal(new EmptyBackpack(backpack), ThingPick.Take(backpack));
        Assert.Equal(new EmptyBackpack(Gametest.Logic.Work.Silo.ThingId), ThingPick.Take(Gametest.Logic.Work.Silo.ThingId));
        Assert.Equal(new PickUp(7), ThingPick.Take(7));
        Assert.Equal(new PickUp(0), ThingPick.Take(0));
    }

    [Fact]
    public void ForWearTakesOffTheFirstWornElsePutsOnInTheChestPlate()
    {
        Assert.Equal((6, (byte)0), ThingPick.ForWear([5, 6], [17, 3]));
        Assert.Equal((0, (byte)3), ThingPick.ForWear([5], [17]));
        Assert.Equal((0, (byte)3), ThingPick.ForWear([5, 6], null));
    }
}
