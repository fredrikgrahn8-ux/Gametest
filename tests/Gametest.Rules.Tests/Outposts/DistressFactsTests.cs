using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

public class DistressFactsTests
{
    private static readonly DistressNow Down = new((byte)DistressState.Down, 1_800, 1_800);
    private static readonly DistressNow Called = new((byte)DistressState.Called, 200, 200);
    private static readonly DistressNow Up = new((byte)DistressState.Up);
    private static readonly DistressNow Lies = new((byte)DistressState.Up, 0, 0, 7, -1_000, 81_000);

    private static DistressFacts After(params IMessage[] messages)
    {
        var facts = new DistressFacts();
        foreach (var message in messages)
        {
            facts.Take(message, 0);
        }

        return facts;
    }

    private static string Line(DistressFacts facts, long nowMs = 0, int x = 0, int z = 0) => DistressText.Line(facts, x, z, nowMs);

    [Fact]
    public void AHoldOfTwoSecondsIsTheCallAndOnce()
    {
        var facts = After(Down);
        Assert.Null(facts.Key(false, 0));
        Assert.Null(facts.Key(true, 100));
        Assert.Null(facts.Key(true, 1_100));
        Assert.InRange(facts.HoldShare(1_100), 0.49, 0.51);
        Assert.Null(facts.Key(true, 2_099));
        Assert.NotNull(facts.Key(true, 2_100));
        Assert.Null(facts.Key(true, 4_200));
        facts.Key(false, 4_300);
        facts.Key(true, 4_400);
        Assert.Null(facts.Key(true, 9_000));
    }

    [Fact]
    public void LettingGoBeginsAnewAndAnUpPlayerCallsNobody()
    {
        var facts = After(Down);
        facts.Key(true, 0);
        facts.Key(true, 1_900);
        facts.Key(false, 1_950);
        Assert.Null(facts.Key(true, 2_000));
        Assert.Null(facts.Key(true, 3_900));
        Assert.NotNull(facts.Key(true, 4_000));

        var up = After(Up);
        up.Key(true, 0);
        Assert.Null(up.Key(true, 5_000));
    }

    // Picking something up when the shot comes is no call.
    [Fact]
    public void AKeyHeldFromBeforeTheFallCallsNobody()
    {
        var facts = After(Up);
        facts.Key(true, 0);
        facts.Take(Down, 500);
        Assert.Null(facts.Key(true, 600));
        Assert.Null(facts.Key(true, 9_000));
        Assert.InRange(facts.HoldShare(9_000), 0, 0);
        facts.Key(false, 9_100);
        facts.Key(true, 9_200);
        Assert.NotNull(facts.Key(true, 11_200));
    }

    [Fact]
    public void OneWhoFallsAgainCallsAgain()
    {
        var facts = After(Down);
        facts.Key(true, 0);
        Assert.NotNull(facts.Key(true, 2_000));
        facts.Take(Called, 2_100);
        facts.Take(Up, 22_000);
        facts.Take(Down, 90_000);
        facts.Key(false, 90_100);
        facts.Key(true, 90_200);
        Assert.NotNull(facts.Key(true, 92_200));
    }

    [Fact]
    public void OnlyFromDownToUpIsAWaking()
    {
        Assert.Null(After(Up).WokeAtMs);
        Assert.Null(After(Lies).WokeAtMs);
        Assert.Equal(0, After(Down, Lies).WokeAtMs);
        Assert.Equal((-1_000, 81_000), After(Down, Lies).Own);
        Assert.Null(After(Down, Up).Own);
    }

    [Fact]
    public void TheLineSaysOneThingAtATime()
    {
        Assert.Equal("", Line(new DistressFacts()));
        Assert.Equal("", Line(After(Up)));
        Assert.Equal("You are down. Hold E: call for help", Line(After(Down)));
        Assert.Equal("Help is on its way: 20 s", Line(After(Called)));
        Assert.Equal("Help is on its way: 14 s", Line(After(Called), 6_100));
        Assert.Equal("Help is on its way", Line(After(Called), 30_000));
        Assert.Equal("You woke in the outpost", Line(After(Called, Up)));
        Assert.Equal("You woke in the outpost. Your backpack lies where you fell", Line(After(Called, Lies)));
        Assert.Equal("Your backpack: 810 m to the south", Line(After(Called, Lies), DistressFacts.NewsMs));
        Assert.Equal("Your backpack: 810 m to the south", Line(After(Lies)));
        Assert.Equal("Your backpack: 60 m to the west", Line(After(Lies), 0, 5_000, 81_000));
        Assert.Equal("", Line(After(Lies), 0, -900, 81_000));
    }

    // Two of one's own things and not room: one who looks for weight to put down looks in vain.
    [Fact]
    public void WhatStaysForTheLimitOfTwoIsSaidToDoSo()
    {
        var (along, both) = ((byte)EmptiedStays.Along, (byte)(EmptiedStays.Along | EmptiedStays.Room));
        Assert.Equal("Only two things go with you: 1 thing stays here", Line(After(new Emptied((byte)EmptiedWhat.EnoughAlong, 0, 0, 0, 1, along))));
        Assert.Equal("Only two things go with you: 2 things stay here", Line(After(new Emptied((byte)EmptiedWhat.EnoughAlong, 0, 0, 0, 2, along))));
        Assert.Equal("You have no room, and only two things go with you: 250 ore and 2 things left", Line(After(new Emptied((byte)EmptiedWhat.NoRoom, 0, 0, 250, 2, both))));
        Assert.Equal("You took 100 ore; 2 things left: only two things go with you", Line(After(new Emptied((byte)EmptiedWhat.Took, 100, 0, 0, 2, along))));
        Assert.Equal("You took 100 ore; 250 ore left", Line(After(new Emptied((byte)EmptiedWhat.Took, 100, 0, 250, 0, (byte)EmptiedStays.Room))));
    }

    [Fact]
    public void AtABackpackTheLineSaysWhatIsInItAndWhatCameOfThePress()
    {
        var thing = new ThingSeen(1, 0, 0, CrateRecipeWire.Of(Backpacks.Recipe));
        Assert.Equal("A backpack: 500 ore and 2 things. E: take what you can carry", Line(After(Lies, new BackpackNear(7, 1, 500, [thing, thing]))));
        Assert.Equal("A backpack: 1 thing. E: take what you can carry", Line(After(Lies, new BackpackNear(7, 1, 0, [thing]))));
        Assert.Equal("Your backpack: 810 m to the south", Line(After(Lies, new BackpackNear(7, 1, 0, [thing]), new BackpackNear(0, 0, 0, []))));
        Assert.Equal("You took 250 ore; 250 ore and 1 thing left", Line(After(new Emptied((byte)EmptiedWhat.Took, 250, 0, 250, 1))));
        Assert.Equal("You took 500 ore and 1 thing; the backpack is empty", Line(After(new Emptied((byte)EmptiedWhat.Took, 500, 1))));
        Assert.Equal("You have no room for it: 500 ore left", Line(After(new Emptied((byte)EmptiedWhat.NoRoom, 0, 0, 500, 0, (byte)EmptiedStays.Room))));
        Assert.Equal("Somebody else was at it first", Line(After(new Emptied((byte)EmptiedWhat.SomebodyWasFirst))));
        Assert.Equal("", Line(After(new Emptied((byte)EmptiedWhat.SomebodyWasFirst)), DistressFacts.NewsMs));
    }
}
