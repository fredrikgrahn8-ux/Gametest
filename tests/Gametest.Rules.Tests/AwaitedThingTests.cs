using Gametest.Logic.Outposts;
using Gametest.Logic.Things;

namespace Gametest.Rules.Tests;

public class AwaitedThingTests
{
    [Theory]
    [InlineData(0.0, false)]
    [InlineData(0.99, false)]
    [InlineData(1.0, true)]
    [InlineData(40.0, true)]
    public void AThingIsUnseenForASecondAtTheMost(double seconds, bool isBox)
    {
        Assert.Equal(isBox, AwaitedThing.ShowsBox(CrateRecipe.Heavy, seconds, isLost: false));
        Assert.Equal(isBox, AwaitedThing.ShowsBox(GearThings.CuttingTorch, seconds, isLost: false));
    }

    [Fact]
    public void ABackpackIsNeverABoxWhileItsFormIsStillToCome()
    {
        Assert.False(AwaitedThing.ShowsBox(Backpacks.Recipe, 60, isLost: false));
        Assert.True(AwaitedThing.ShowsBox(Backpacks.Recipe, 0, isLost: true));
    }

    [Fact]
    public void WhatNeverGetsAFormIsABoxAtOnce() => Assert.True(AwaitedThing.ShowsBox(CrateRecipe.First, 0, isLost: true));
}
