using Gametest.Logic;

namespace Gametest.Rules.Tests;

public class StepGuardTests
{
    // On the small world's western shore at z = -830 m: dry ground east of x = -933.3 m, water west of -933.4 m.
    private const int ShoreZCm = -83_000;

    [Fact]
    public void AStepOnDryGroundIsAllowed() =>
        Assert.True(StepGuard.Allows(Ground.SmallWorld, -250, 0, 250, 0));

    [Fact]
    public void AStepIntoTheWaterIsNot() =>
        Assert.False(StepGuard.Allows(Ground.SmallWorld, -93_000, ShoreZCm, -94_000, ShoreZCm));

    [Fact]
    public void AStepAlongTheShoreOnDryGroundIsAllowed() =>
        Assert.True(StepGuard.Allows(Ground.SmallWorld, -93_000, ShoreZCm, -93_100, ShoreZCm + 50));

    [Fact]
    public void SpeedIsLeftToTheServer() =>
        Assert.True(StepGuard.Allows(Ground.SmallWorld, -250, 0, 4_000, 0));

    [Fact]
    public void ANullGroundIsRefused() =>
        Assert.Throws<ArgumentNullException>(() => StepGuard.Allows(null!, 0, 0, 0, 0));
}
