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
        Assert.Equal(
            "usage: Gametest.Bot [--address <ip>] --count <n> --seconds <s> [--report <path>] [--walk border|corner|crowd|town] [--cheat <n>] [--crates yes|no] [--breaks yes|no]\n"
            + "       Gametest.Bot [--address <ip>] --trade silo --count 1|2 [--seconds <s>] [--diary <path>] [--day 1..28] [--habit safe|fast|quiet] [--keys <path>]",
            BotOptions.Usage);
    }

    [Fact]
    public void ATradeIsRead()
    {
        Assert.Equal(
            new BotOptions(null, 2, 1500, null, Trade: "silo", Diary: "d.jsonl", Day: 3),
            BotOptions.Parse(["--trade", "silo", "--count", "2", "--day", "3", "--diary", "d.jsonl"]));
        Assert.Equal(
            new BotOptions(IPAddress.Loopback, 1, 90, null, Trade: "silo", Keys: "k", HabitName: "quiet"),
            BotOptions.Parse(["--address", "127.0.0.1", "--trade", "silo", "--count", "1", "--seconds", "90", "--keys", "k", "--habit", "quiet"]));
        Assert.Equal(28, BotOptions.Parse(["--trade", "silo", "--count", "1", "--day", "28"])!.Day);
        Assert.Null(BotOptions.Parse(["--count", "5", "--seconds", "9"])!.Trade);
    }

    [Theory]
    [InlineData("--trade silo --count 3")]
    [InlineData("--trade silo --count 0")]
    [InlineData("--trade silo")]
    [InlineData("--trade silo --count 2 --seconds 0")]
    [InlineData("--trade silo --count 2 --walk town")]
    [InlineData("--trade silo --count 2 --crates yes")]
    [InlineData("--trade silo --count 2 --cheat 1")]
    [InlineData("--trade silo --count 2 --breaks yes")]
    [InlineData("--trade silo --count 2 --report r")]
    [InlineData("--trade smith --count 2")]
    [InlineData("--trade silo --count 2 --day 0")]
    [InlineData("--trade silo --count 2 --day 29")]
    [InlineData("--trade silo --count 2 --day x")]
    [InlineData("--trade silo --count 2 --habit loud")]
    [InlineData("--count 2 --seconds 9 --diary x")]
    [InlineData("--count 2 --seconds 9 --day 1")]
    [InlineData("--count 2 --seconds 9 --keys k")]
    [InlineData("--count 2 --seconds 9 --habit safe")]
    public void RefusesATradeThatIsNotOne(string line) => Assert.Null(BotOptions.Parse(line.Split(' ')));

    [Theory]
    [InlineData("--diary")]
    [InlineData("--keys")]
    public void RefusesAnEmptyPathOfATrade(string flag) => Assert.Null(BotOptions.Parse(["--trade", "silo", "--count", "2", flag, ""]));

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
