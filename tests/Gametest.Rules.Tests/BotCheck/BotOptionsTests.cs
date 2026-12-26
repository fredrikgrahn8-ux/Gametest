using System.Net;
using Gametest.Rules.BotCheck;

namespace Gametest.Rules.Tests.BotCheck;

public class BotOptionsTests
{
    [Fact]
    public void ParsesTheCheckForm()
    {
        var options = BotOptions.Parse(["--address", "127.0.0.1", "--count", "30", "--seconds", "60", "--report", "r"]);

        Assert.Equal(new BotOptions(IPAddress.Loopback, 30, 60, "r"), options);
    }

    [Fact]
    public void ParsesTheCommandForm()
    {
        var options = BotOptions.Parse(["--count", "40", "--seconds", "90"]);

        Assert.Equal(new BotOptions(null, 40, 90, null), options);
    }

    [Fact]
    public void ParsesHowManyBotsCheat()
    {
        Assert.Equal(0, BotOptions.Parse(["--count", "5", "--seconds", "9"])!.Cheaters);
        Assert.Equal(1, BotOptions.Parse(["--count", "5", "--seconds", "9", "--cheat", "1"])!.Cheaters);
        Assert.Equal(5, BotOptions.Parse(["--count", "5", "--seconds", "9", "--cheat", "5"])!.Cheaters);
        Assert.Null(BotOptions.Parse(["--count", "5", "--seconds", "9", "--cheat", "6"]));
        Assert.Null(BotOptions.Parse(["--count", "5", "--seconds", "9", "--cheat", "-1"]));
        Assert.Null(BotOptions.Parse(["--count", "5", "--seconds", "9", "--cheat", "x"]));
    }

    [Fact]
    public void ParsesTheLimits()
    {
        Assert.NotNull(BotOptions.Parse(["--count", "1", "--seconds", "1"]));
        Assert.NotNull(BotOptions.Parse(["--count", "300", "--seconds", "1"]));
    }

    [Theory]
    [InlineData("--count", "3", "--seconds")]
    [InlineData("--count", "0", "--seconds", "5")]
    [InlineData("--count", "301", "--seconds", "5")]
    [InlineData("--count", "3", "--seconds", "-1")]
    [InlineData("--count", "3", "--seconds", "0")]
    [InlineData("--count", "3", "--seconds", "5", "--speed", "3")]
    [InlineData("--count", "3", "--count", "4", "--seconds", "5")]
    [InlineData("--address", "nowhere", "--count", "3", "--seconds", "5")]
    [InlineData("--address", "3", "--count", "3", "--seconds", "5")]
    [InlineData("--address", "127.1", "--count", "3", "--seconds", "5")]
    [InlineData("--count", "3", "--seconds", "5", "--report", "")]
    [InlineData("--seconds", "5")]
    [InlineData("--count", "3")]
    public void RefusesBadArguments(params string[] args)
    {
        Assert.Null(BotOptions.Parse(args));
    }

    [Fact]
    public void TheUsageNamesTheFlags()
    {
        Assert.Equal("usage: Gametest.Bot [--address <ip>] --count <n> --seconds <s> [--report <path>] [--walk border|corner|crowd|town] [--cheat <n>] [--crates yes|no] [--breaks yes|no]", BotOptions.Usage);
    }

    [Fact]
    public void WalkFlagIsRead()
    {
        Assert.Equal(Walk.Corner, BotOptions.Parse(["--count", "5", "--seconds", "9", "--walk", "corner"])!.Walk);
        Assert.Equal(Walk.Border, BotOptions.Parse(["--count", "5", "--seconds", "9", "--walk", "border"])!.Walk);
        Assert.Equal(Walk.Border, BotOptions.Parse(["--count", "5", "--seconds", "9"])!.Walk);
    }

    [Fact]
    public void OptionsReadWalkCrowd()
    {
        Assert.Equal(Walk.Crowd, BotOptions.Parse(["--count", "300", "--seconds", "9", "--walk", "crowd"])!.Walk);
        Assert.Equal(Walk.Town, BotOptions.Parse(["--count", "12", "--seconds", "9", "--walk", "town"])!.Walk);
    }

    [Fact]
    public void UnknownWalkIsRefused()
    {
        Assert.Null(BotOptions.Parse(["--count", "5", "--seconds", "9", "--walk", "diagonal"]));
    }

    [Fact]
    public void TheCratesFlagIsReadAsYesOrNo()
    {
        Assert.False(BotOptions.Parse(["--count", "5", "--seconds", "9"])!.Crates);
        Assert.True(BotOptions.Parse(["--count", "5", "--seconds", "9", "--crates", "yes"])!.Crates);
        Assert.False(BotOptions.Parse(["--count", "5", "--seconds", "9", "--crates", "no"])!.Crates);
        Assert.Null(BotOptions.Parse(["--count", "5", "--seconds", "9", "--crates", "maybe"]));
        Assert.Contains("--crates yes|no", BotOptions.Usage, StringComparison.Ordinal);
    }
}
