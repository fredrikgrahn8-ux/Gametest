namespace Gametest.Rules.Tests;

public class HandoffPortsTests
{
    [Fact]
    public void TheFirstFreePairIsTaken()
    {
        Assert.Equal(7_779, HandoffPorts.Choose(_ => true));
        Assert.Equal(7_781, HandoffPorts.Choose(p => p is not (7_779 or 7_780)));
        Assert.Equal(7_783, HandoffPorts.Choose(p => p is not (7_780 or 7_781)));
        Assert.Equal(7_779, HandoffPorts.Choose(_ => false));
        Assert.Equal((7_781, 7_782), (HandoffPorts.Of(1, 7_781), HandoffPorts.Of(2, 7_781)));
    }

    [Fact]
    public void TheSecondWindowIsToldThePairOnlyWhenItIsNotTheFirst()
    {
        Assert.Equal(
            ["--log-file", "x.log", "--", "--test-match-slot=2", "--address=10.0.0.2", "--handoff-port=7781"],
            SecondWindow.Arguments(null, "", "", "x.log", "10.0.0.2", handoffPort: 7_781));
        Assert.DoesNotContain("--handoff-port=7779", SecondWindow.Arguments(null, "", "", "x.log", "10.0.0.2", handoffPort: 7_779));
    }

    [Theory]
    [InlineData("--handoff-port=7781", 7_781)]
    [InlineData("--handoff-port=7780", 7_779)]
    [InlineData("--handoff-port=80", 7_779)]
    [InlineData("--handoff-port=x", 7_779)]
    [InlineData("--smoke", 7_779)]
    public void ThePairIsReadAndAnythingElseIsTheFirst(string argument, int pair) => Assert.Equal(pair, ClientOptions.Parse([argument]).HandoffPort);
}
