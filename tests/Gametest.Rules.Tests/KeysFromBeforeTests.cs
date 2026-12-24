namespace Gametest.Rules.Tests;

public class KeysFromBeforeTests
{
    private readonly HashSet<string> down = [];
    private float strength = 1;
    private readonly KeysFromBefore keys;

    public KeysFromBeforeTests() => keys = new KeysFromBefore(["fire", "run"], down.Contains, _ => strength);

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
    public void AStickThatNeverComesToRestIsReadWhenItIsPushedAnew()
    {
        down.Add("run");
        strength = 0.3f;
        keys.Look(covered: true);
        strength = 0.35f;
        keys.Look(covered: false);
        Assert.False(keys.IsDown("run"));
        strength = 0.8f;
        keys.Look(covered: false);
        Assert.True(keys.IsDown("run"));
        strength = 0.3f;
        keys.Look(covered: false);
        Assert.True(keys.IsDown("run"));
    }

    [Fact]
    public void AStickThatWasPushedBehindTheScreenMustComeBackSomeOfTheWayFirst()
    {
        down.Add("run");
        strength = 0.3f;
        keys.Look(covered: true);
        strength = 1;
        keys.Look(covered: true);
        keys.Look(covered: false);
        Assert.False(keys.IsDown("run"));
        strength = 0.4f;
        keys.Look(covered: false);
        Assert.False(keys.IsDown("run"));
        strength = 0.9f;
        keys.Look(covered: false);
        Assert.True(keys.IsDown("run"));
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
