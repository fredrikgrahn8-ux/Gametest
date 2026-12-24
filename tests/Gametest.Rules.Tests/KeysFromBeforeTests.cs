namespace Gametest.Rules.Tests;

public class KeysFromBeforeTests
{
    private readonly HashSet<string> down = [];
    private readonly KeysFromBefore keys;

    public KeysFromBeforeTests() => keys = new KeysFromBefore(["fire", "run"], down.Contains);

    [Fact]
    public void NothingIsReadBehindTheScreen()
    {
        down.Add("fire");
        keys.Look(covered: true);
        Assert.False(keys.IsDown("fire"));
    }

    [Fact]
    public void WhatWasHeldWhenTheScreenWentDoesNothingUntilItIsPressedAnew()
    {
        down.Add("fire");
        keys.Look(covered: true);
        keys.Look(covered: false);
        Assert.False(keys.IsDown("fire"));
        keys.Look(covered: false);
        Assert.False(keys.IsDown("fire"));
        down.Clear();
        keys.Look(covered: false);
        down.Add("fire");
        keys.Look(covered: false);
        Assert.True(keys.IsDown("fire"));
    }

    [Fact]
    public void WhatWasLetGoOfBehindTheScreenIsReadAtTheNextPress()
    {
        down.Add("fire");
        keys.Look(covered: true);
        down.Clear();
        keys.Look(covered: true);
        down.Add("fire");
        keys.Look(covered: false);
        Assert.True(keys.IsDown("fire"));
    }

    [Fact]
    public void OneKeyFromBeforeDoesNotHoldTheOthers()
    {
        down.Add("fire");
        keys.Look(covered: true);
        down.Add("run");
        keys.Look(covered: false);
        Assert.True(keys.IsDown("run"));
        Assert.False(keys.IsDown("fire"));
    }

    [Fact]
    public void WithoutAScreenEveryKeyIsReadAsItIs()
    {
        down.Add("fire");
        keys.Look(covered: false);
        Assert.True(keys.IsDown("fire"));
        Assert.False(keys.IsDown("run"));
    }
}
