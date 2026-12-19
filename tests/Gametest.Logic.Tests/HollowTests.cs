namespace Gametest.Logic.Tests;

public class HollowTests
{
    [Fact]
    public void ClampRuns() => Hollow.Clamp(5, 0, 10);
}
