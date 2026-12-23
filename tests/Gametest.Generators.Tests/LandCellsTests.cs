namespace Gametest.Generators.Tests;

public class LandCellsTests
{
    [Fact]
    public void AllWithinReachAreMadeTheNearestFirst()
    {
        var cells = new LandCells(4, 30);
        var (come, go) = cells.Follow(-1101.2, 3.4);
        Assert.Empty(go);
        Assert.Equal((-276, 0), come[0]);
        var away = come.Select(c => cells.Away(c, -1101.2, 3.4)).ToArray();
        Assert.Equal(away.Order(), away);
        Assert.InRange(away[^1], 26, 30);
        Assert.InRange(come.Count * 16, Math.PI * 30 * 30, Math.PI * 37 * 37);
    }

    [Fact]
    public void OneWhoStandsStillHasNothingMadeAgain()
    {
        var cells = new LandCells(4, 30);
        cells.Follow(10, 10);
        var (come, go) = cells.Follow(10, 10);
        Assert.Empty(come);
        Assert.Empty(go);
    }

    [Fact]
    public void WalkingToAndFroOverABorderMakesNothingTwice()
    {
        var cells = new LandCells(4, 30);
        cells.Follow(7.9, 0);
        cells.Follow(8.3, 0);
        var (come, go) = cells.Follow(7.9, 0);
        Assert.Empty(come);
        Assert.Empty(go);
    }

    /// <summary>One looks back before the first answer is in: both answers come, and what is put there twice is never taken away again.</summary>
    [Fact]
    public void ACellThatGoesAndComesBackWhileItIsMadeIsPutInOnce()
    {
        var cells = new LandCells(4, 30);
        var cell = cells.Follow(0, 0).Come[0];
        Assert.Contains(cell, cells.Follow(500, 0).Go);
        Assert.False(cells.Take(cell));
        Assert.Contains(cell, cells.Follow(0, 0).Come);
        Assert.True(cells.Take(cell));
        Assert.False(cells.Take(cell));
        Assert.Contains(cell, cells.Follow(500, 0).Go);
        cells.Follow(0, 0);
        Assert.True(cells.Take(cell));
    }

    [Fact]
    public void WhatIsFarBehindGoes()
    {
        var cells = new LandCells(4, 30);
        var first = cells.Follow(0, 0).Come;
        Assert.Equal(first.Count, cells.Follow(500, 0).Go.Count);
        Assert.All(cells.There, c => Assert.InRange(cells.Away(c, 500, 0), 0, 34));
        cells.Forget();
        Assert.Empty(cells.There);
    }
}
