using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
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
    public void AHoldOfTwoSecondsIsTheCall()
    {
        var facts = After(Down);
        Assert.Null(facts.Key(false, 0));
        Assert.Null(facts.Key(true, 100));
        Assert.Null(facts.Key(true, 1_100));
        Assert.InRange(facts.HoldShare(1_100), 0.49, 0.51);
        Assert.Null(facts.Key(true, 2_099));
        Assert.NotNull(facts.Key(true, 2_100));
        Assert.Null(facts.Key(true, 4_200));
        Assert.Null(facts.Key(true, 9_000));
        facts.Take(Called, 9_100);
        facts.Key(false, 9_200);
        facts.Key(true, 9_300);
        Assert.Null(facts.Key(true, 19_000));
    }

    // The cell server it was sent to is gone, and the next one says anew that one is down, or nothing at all.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACallThatIsLostIsMadeAgainByANewHold(bool nextServerSpeaks)
    {
        var facts = After(Down);
        facts.Key(true, 0);
        Assert.NotNull(facts.Key(true, 2_000));
        Assert.True(facts.IsCalling(2_000));
        Assert.Equal("Calling for help", Line(facts, 2_100));
        if (nextServerSpeaks)
        {
            facts.Take(Down, 3_000);
            Assert.False(facts.IsCalling(3_000));
        }

        Assert.False(facts.IsCalling(4_000));
        Assert.Equal((false, true), (facts.WasLost(3_900), facts.WasLost(4_000)));
        Assert.StartsWith("You are down. Hold E: call for help", Line(facts, 4_000), StringComparison.Ordinal);
        facts.Key(false, 4_100);
        facts.Key(true, 4_200);
        Assert.NotNull(facts.Key(true, 6_200));
        Assert.False(facts.WasLost(6_250));
        facts.Take(Called, 6_300);
        Assert.False(facts.IsCalling(6_300));
        Assert.False(facts.WasLost(60_000));

        // Answered by a server that fell before it had saved it: the next one says that one is just down again.
        facts.Take(Down, 60_500);
        Assert.True(facts.WasLost(60_500));

        // Down another time: that call is not this one's.
        facts.Take(new DistressNow((byte)DistressState.Up), 61_000);
        facts.Take(Down, 90_000);
        Assert.False(facts.WasLost(99_000));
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
        Assert.Equal("You are down. Hold E: call for help. Awake in 180 s", Line(After(Down)));
        Assert.Equal("You are down. Hold E: call for help. Awake in 171 s", Line(After(Down), 9_100));
        Assert.Equal("You are down. You wake soon", Line(After(Down), 180_000));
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

    // That the hold counts is seen while it does, as at the silo.
    [Fact]
    public void WhileItIsHeldTheLineCounts()
    {
        var facts = After(Down);
        facts.Key(true, 0);
        Assert.Equal("Keep holding E: calling for help, 2 s", Line(facts, 100));
        Assert.Equal("Keep holding E: calling for help, 1 s", Line(facts, 1_000));
        facts.Key(false, 1_100);
        Assert.Equal("You are down. Hold E: call for help. Awake in 179 s", Line(facts, 1_100));
    }

    // Two of one's own things and not room: one who looks for weight to put down looks in vain.
    [Fact]
    public void WhatStaysForTheLimitOfTwoIsSaidToDoSo()
    {
        var (along, both) = ((byte)EmptiedStays.Along, (byte)(EmptiedStays.Along | EmptiedStays.Room));
        Assert.Equal("Only two things go with you: 1 thing stays here", Line(After(new Emptied((byte)EmptiedWhat.EnoughAlong, 0, 0, 0, 1, along))));
        Assert.Equal("Only two things go with you: 2 things stay here", Line(After(new Emptied((byte)EmptiedWhat.EnoughAlong, 0, 0, 0, 2, along))));
        Assert.Equal("It is too heavy, and only two things go with you: 250 ore and 2 things left", Line(After(new Emptied((byte)EmptiedWhat.NoRoom, 0, 0, 250, 2, both))));
        Assert.Equal("You took 100 ore; 2 things left: only two things go with you", Line(After(new Emptied((byte)EmptiedWhat.Took, 100, 0, 0, 2, along))));
        Assert.Equal("You took 250 ore; 250 ore and 1 thing left: it is too heavy, and only two things go with you", Line(After(new Emptied((byte)EmptiedWhat.Took, 250, 0, 250, 1, both))));
        Assert.Equal("You took 100 ore; 250 ore left: it is too heavy", Line(After(new Emptied((byte)EmptiedWhat.Took, 100, 0, 250, 0, (byte)EmptiedStays.Room))));
    }

    // Where it is the squares that stop the ore, that is said, and until the news is over also when some have been emptied since.
    [Fact]
    public void WhereNoSlotIsFreeTheLineSaysThatThereIsNoRoom()
    {
        var both = (byte)(EmptiedStays.Along | EmptiedStays.Room);
        Assert.Equal("You have no room, and only two things go with you: 250 ore and 2 things left", NoSlot(new Emptied((byte)EmptiedWhat.NoRoom, 0, 0, 250, 2, both)));
        Assert.Equal("You took 250 ore; 250 ore and 1 thing left: you have no room, and only two things go with you", NoSlot(new Emptied((byte)EmptiedWhat.Took, 250, 0, 250, 1, both)));
        Assert.Equal("You took 250 ore; 500 ore left: you have no room", NoSlot(new Emptied((byte)EmptiedWhat.Took, 250, 0, 500, 0, (byte)EmptiedStays.Room)));
        Assert.Equal("You have no room for it: 500 ore left", NoSlot(new Emptied((byte)EmptiedWhat.NoRoom, 0, 0, 500, 0, (byte)EmptiedStays.Room)));

        static string NoSlot(Emptied told)
        {
            var facts = After(told);
            facts.LookAtBag(BackpackFit.NoSlot);
            facts.LookAtBag(BackpackFit.TooHeavy);
            facts.LookAtBag(BackpackFit.Fits);
            return Line(facts);
        }
    }

    [Fact]
    public void AtABackpackTheLineSaysWhatIsInItAndWhatCameOfThePress()
    {
        var thing = new ThingSeen(1, 0, 0, CrateRecipeWire.Of(Backpacks.Recipe));
        Assert.Equal("A backpack: 500 ore and 2 things. E: take what you can carry", Line(After(Lies, new BackpackNear(7, 1, 500, [thing, thing]))));
        Assert.Equal("A backpack: 1 thing. E: take what you can carry", Line(After(Lies, new BackpackNear(7, 1, 0, [thing]))));
        Assert.Equal("Your backpack: 810 m to the south", Line(After(Lies, new BackpackNear(7, 1, 0, [thing]), new BackpackNear(0, 0, 0, []))));
        Assert.Equal("You took 250 ore; 250 ore and 1 thing left", Line(After(new Emptied((byte)EmptiedWhat.Took, 250, 0, 250, 1))));
        Assert.Equal("You took 500 ore and 1 thing; nothing is left", Line(After(new Emptied((byte)EmptiedWhat.Took, 500, 1))));
        Assert.Equal("Wait a moment, then press again", Line(After(new Emptied((byte)EmptiedWhat.OneAtATime))));
        Assert.Equal("There is nothing within reach", Line(After(new Emptied((byte)EmptiedWhat.NotHere))));
        Assert.Equal("Too heavy for the backpack: 500 ore left", Line(After(new Emptied((byte)EmptiedWhat.NoRoom, 0, 0, 500, 0, (byte)EmptiedStays.Room))));
        Assert.Equal("Somebody else was at it first", Line(After(new Emptied((byte)EmptiedWhat.SomebodyWasFirst))));
        Assert.Equal("", Line(After(new Emptied((byte)EmptiedWhat.SomebodyWasFirst)), DistressFacts.NewsMs));
    }
}
