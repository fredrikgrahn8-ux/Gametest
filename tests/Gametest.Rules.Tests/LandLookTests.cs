namespace Gametest.Rules.Tests;

public class LandLookTests
{
    [Fact]
    public void WhatAPersonStartsIsRich()
    {
        Assert.Equal(LandLook.Rich, LandLooks.Asked([]));
        Assert.Equal(LandLook.Rich, LandLooks.Asked(["--test-match-slot=2", "--address=192.168.0.9"]));
        Assert.Equal(LandLook.Rich, LandLooks.Asked(["--address=192.168.0.9"]));
    }

    [Fact]
    public void TheStartOfTheFramesJobKeepsTheOldLook() =>
        // Word for word what tools/draw-frames.sh gives the client.
        Assert.Equal(LandLook.Old, LandLooks.Asked(["--address=127.0.0.1", "--timeline=/work/cluster/presets/two-close.json"]));

    [Fact]
    public void ATimelineIsDrawnInAnotherLookWhenThatIsAskedFor() =>
        Assert.Equal(LandLook.Middle, LandLooks.Asked(["--address=127.0.0.1", "--timeline=a.json", "--look=middle"]));

    [Theory]
    [InlineData("rich", LandLook.Rich)]
    [InlineData("middle", LandLook.Middle)]
    [InlineData("cheap", LandLook.Cheap)]
    [InlineData("old", LandLook.Old)]
    public void EachIsAskedForByItsName(string word, LandLook look)
    {
        Assert.Equal(look, LandLooks.Asked([$"--look={word}"]));
        Assert.Equal(word, LandLooks.Word(look));
    }

    [Fact]
    public void AWordThatIsNoLookIsAsIfItWereNotThere()
    {
        Assert.Equal(LandLook.Rich, LandLooks.Asked(["--look=splendid"]));
        Assert.Equal(LandLook.Old, LandLooks.Asked(["--timeline=a.json", "--look="]));
    }

    [Fact]
    public void TheKeyGoesRoundAmongThreeAndNeverToTheOldOne()
    {
        Assert.Equal([LandLook.Rich, LandLook.Middle, LandLook.Cheap], LandLooks.Round);
        Assert.Equal([LandLook.Middle, LandLook.Cheap, LandLook.Rich], LandLooks.Round.Select(LandLooks.Next));
        Assert.Equal(LandLook.Rich, LandLooks.Next(LandLook.Old));
    }
}
