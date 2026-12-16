namespace Gametest.Rules.Tests;

public class DrillDuplicatedTests
{
    [Fact]
    public void TheTwoCopiesAgree()
    {
        Assert.Equal(DrillDuplicated.First(3, 5, 7), DrillDuplicated.Second(3, 5, 7));
    }

    [Fact]
    public void NothingInGivesNothingOut()
    {
        Assert.Equal(0, DrillDuplicated.First(0, 0, 0));
    }
}
