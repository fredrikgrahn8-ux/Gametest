namespace Gametest.Rules.Tests;

public class SecondWindowTests
{
    [Fact]
    public void TheEngineArgumentsAreKeptAndTheLogSlotAndAddressAdded() =>
        Assert.Equal(
            ["--path", "client", "--log-file", "/home/a/logs/test-match-slot-2.log", "--", "--test-match-slot=2", "--address=192.168.50.55"],
            SecondWindow.Arguments(["--path", "client", "--", "--smoke"], "/home/a/logs/test-match-slot-2.log", "192.168.50.55"));

    [Fact]
    public void TheFirstWindowsOwnLogFileIsNotCarriedOver() =>
        Assert.Equal(
            ["--verbose", "--log-file", @"C:\Users\A B\logs\test-match-slot-2.log", "--", "--test-match-slot=2", "--address=10.0.0.2"],
            SecondWindow.Arguments(["--log-file", "first.log", "--verbose"], @"C:\Users\A B\logs\test-match-slot-2.log", "10.0.0.2"));

    [Fact]
    public void NoEngineArgumentsGiveOnlyTheLogSlotAndAddress() =>
        Assert.Equal(
            ["--log-file", "x.log", "--", "--test-match-slot=2", "--address=10.0.0.2"],
            SecondWindow.Arguments([], "x.log", "10.0.0.2"));
}
