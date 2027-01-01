using Gametest.Logic.Fights;
using Gametest.Rules.Fights;

namespace Gametest.Rules.Tests.Fights;

// The log's lines of what the one who keeps watch does.
public class WatchSaidTests
{
    [Fact]
    public void EachThingHeDoesHasALineOfItsOwn()
    {
        var lines = Enum.GetValues<WatchDid>().Select(did => (Did: did, Line: new WatchSaid(did, 7).Line())).ToList();

        Assert.Equal(lines.Count, lines.Select(l => l.Line).Distinct().Count());
        Assert.All(lines, l => Assert.DoesNotContain(WithoutALine(l.Did), l.Line, StringComparison.Ordinal));
    }

    // A server says what it can of a thing that nobody has written a line for, and runs on.
    [Fact]
    public void AThingWithoutALineIsSaidByItsName() =>
        Assert.Equal(WithoutALine((WatchDid)200), new WatchSaid((WatchDid)200, 7).Line());

    [Theory]
    [InlineData(3, FightRefusal.None, "press 3 goes")]
    [InlineData(3, FightRefusal.Pause, "press 3 is refused: Pause, 12 turns left")]
    [InlineData(0, FightRefusal.Stopped, "his aim comes to nothing: Stopped")]
    [InlineData(0, FightRefusal.None, "his aim begins over")]
    public void AnAnswerIsSaidWithTheNumberOfItsPress(byte number, FightRefusal why, string line) =>
        Assert.Equal(line, Watch.Line(new(number, (byte)why, 12)));

    [Fact]
    public void WhatHePressedIsSaidWithIt() =>
        Assert.Equal("press 3, CoveringFire at player 7", new WatchSaid(WatchDid.Presses, 7, FightAbility.CoveringFire, 3).Line());

    [Theory]
    [InlineData(WatchDid.TakesCover, "NW", "takes cover at NW")]
    [InlineData(WatchDid.LeavesCover, "NW", "leaves cover at NW")]
    [InlineData(WatchDid.ComesRound, null, "comes round player 7, who stays behind something")]
    [InlineData(WatchDid.Stuck, "NW", "gets nowhere on the way to NW")]
    [InlineData(WatchDid.Stuck, null, "gets nowhere, and gives it up")]
    public void ASpotIsSaidByItsName(WatchDid did, string? at, string line) =>
        Assert.Equal(line, new WatchSaid(did, 7, At: at).Line());

    private static string WithoutALine(WatchDid did) => $"{did}, player 7";
}
