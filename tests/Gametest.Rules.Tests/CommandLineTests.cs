namespace Gametest.Rules.Tests;

public class CommandLineTests
{
    [Fact]
    public void ASlotAndAnAddressAreRead() =>
        Assert.Equal(
            new ClientOptions(2, "192.168.50.55", false),
            ClientOptions.Parse(["--test-match-slot=2", "--address=192.168.50.55"]));

    [Fact]
    public void SmokeAloneIsRead() =>
        Assert.Equal(new ClientOptions(null, null, true), ClientOptions.Parse(["--smoke"]));

    [Fact]
    public void UnknownArgumentsAreIgnored() =>
        Assert.Equal(
            new ClientOptions(1, null, false),
            ClientOptions.Parse(["--verbose", "--test-match-slot=1", "play", "--address"]));

    [Fact]
    public void NoArgumentsMeanTheMenu() =>
        Assert.Equal(new ClientOptions(null, null, false), ClientOptions.Parse([]));

    [Theory]
    [InlineData("--test-match-slot=3")]
    [InlineData("--test-match-slot=0")]
    [InlineData("--test-match-slot=two")]
    public void ASlotOtherThanOneOrTwoIsRefused(string argument) =>
        Assert.Null(ClientOptions.Parse([argument]).TestMatchSlot);

    [Fact]
    public void AnEmptyAddressIsNoAddress() =>
        Assert.Null(ClientOptions.Parse(["--address="]).Address);
}
