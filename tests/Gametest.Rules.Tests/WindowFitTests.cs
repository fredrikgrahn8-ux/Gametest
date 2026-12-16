namespace Gametest.Rules.Tests;

public class WindowFitTests
{
    private static readonly ScreenBox Area = new(0, 0, 1366, 728);

    [Fact]
    public void AWindowInsideStaysWhereItIs() =>
        Assert.Equal(new ScreenBox(683, 0, 683, 728), WindowFit.Into(new ScreenBox(683, 0, 683, 728), Area));

    [Fact]
    public void AWindowPastTheRightEdgeIsMovedBackIn() =>
        Assert.Equal(new ScreenBox(675, 0, 691, 728), WindowFit.Into(new ScreenBox(683, 0, 691, 728), Area));

    [Fact]
    public void AWindowTallerThanTheAreaIsShrunk() =>
        Assert.Equal(new ScreenBox(683, 0, 683, 728), WindowFit.Into(new ScreenBox(683, 0, 683, 759), Area));

    [Fact]
    public void AWindowOffTheTopLeftIsMovedIn() =>
        Assert.Equal(new ScreenBox(0, 0, 640, 400), WindowFit.Into(new ScreenBox(-3000, -50, 640, 400), Area));

    [Fact]
    public void AnAreaNotAtTheOriginIsRespected() =>
        Assert.Equal(
            new ScreenBox(2400, 40, 800, 600),
            WindowFit.Into(new ScreenBox(5000, 0, 800, 600), new ScreenBox(1920, 40, 1280, 984)));
}
