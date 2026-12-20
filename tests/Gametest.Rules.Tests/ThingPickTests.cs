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

    [Fact]
    public void ForHandPutsAwayWhatIsInTheToolHandElseTakesInHand()
    {
        Assert.Equal((0, (byte)17), ThingPick.ForHand([5, 6], [0, 3]));
        Assert.Equal((5, (byte)0), ThingPick.ForHand([5, 6], [17, 3]));
        Assert.Equal((0, (byte)17), ThingPick.ForHand([5, 6], null));
    }

    [Fact]
    public void ForWearTakesOffTheFirstWornElsePutsOnInTheChestPlate()
    {
        Assert.Equal((6, (byte)0), ThingPick.ForWear([5, 6], [17, 3]));
        Assert.Equal((0, (byte)3), ThingPick.ForWear([5], [17]));
        Assert.Equal((0, (byte)3), ThingPick.ForWear([5, 6], null));
    }
}
