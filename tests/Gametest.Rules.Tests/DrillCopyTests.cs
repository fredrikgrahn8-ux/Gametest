namespace Gametest.Rules.Tests;

public class DrillCopyTests
{
    [Fact]
    public void TheTwoCopiesAgree()
    {
        Assert.Equal(DrillCopyOne.Mix(3, 5, 7), DrillCopyTwo.Mix(3, 5, 7));
    }
}
