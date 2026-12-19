namespace Gametest.Logic.Tests;

public class SenseMemoryTests
{
    [Fact]
    public void TheMemoryIsTwentyTurns() => Assert.Equal(20, SenseMemory.MemoryTurns);

    [Fact]
    public void ANoticedChannelIsReturnedAtOnce()
    {
        var memory = new SenseMemory();

        Assert.Equal(Channels.Heat, memory.Decide(100, Channels.Heat));
    }

    [Fact]
    public void ANeverNoticedChannelIsNeverReturned()
    {
        var memory = new SenseMemory();

        Assert.Equal(Channels.None, memory.Decide(0, Channels.None));
        Assert.Equal(Channels.None, memory.Decide(5, Channels.None));
        Assert.Equal(Channels.None, memory.Decide(100, Channels.None));
    }

    [Fact]
    public void AChannelNoticedAtTurnZeroIsKeptUntilTurnNineteen()
    {
        var memory = new SenseMemory();
        memory.Decide(0, Channels.Sound);

        Assert.Equal(Channels.Sound, memory.Decide(19, Channels.None));
        Assert.Equal(Channels.None, memory.Decide(20, Channels.None));
    }

    [Fact]
    public void AChannelIsKeptThroughThreeDecisionsAndGoneAtTheFourth()
    {
        var memory = new SenseMemory();
        memory.Decide(100, Channels.Heat);

        Assert.Equal(Channels.Heat, memory.Decide(105, Channels.None));
        Assert.Equal(Channels.Heat, memory.Decide(110, Channels.None));
        Assert.Equal(Channels.Heat, memory.Decide(115, Channels.None));
        Assert.Equal(Channels.None, memory.Decide(120, Channels.None));
    }

    [Fact]
    public void ANoticedAgainChannelStartsItsTwentyTurnsOver()
    {
        var memory = new SenseMemory();
        memory.Decide(100, Channels.Heat);
        memory.Decide(115, Channels.Heat);

        Assert.Equal(Channels.Heat, memory.Decide(130, Channels.None));
        Assert.Equal(Channels.Heat, memory.Decide(134, Channels.None));
        Assert.Equal(Channels.None, memory.Decide(135, Channels.None));
    }

    [Fact]
    public void EachChannelIsRememberedOnItsOwn()
    {
        var memory = new SenseMemory();
        memory.Decide(100, Channels.Heat);
        memory.Decide(110, Channels.Sound);

        Assert.Equal(Channels.Heat | Channels.Sound, memory.Decide(115, Channels.None));
        Assert.Equal(Channels.Sound, memory.Decide(120, Channels.None));
        Assert.Equal(Channels.Sound, memory.Decide(129, Channels.None));
        Assert.Equal(Channels.None, memory.Decide(130, Channels.None));
    }

    [Fact]
    public void ASetOfChannelsIsRememberedTogether()
    {
        var memory = new SenseMemory();

        Assert.Equal(
            Channels.Sound | Channels.Vibration | Channels.Light,
            memory.Decide(7, Channels.Sound | Channels.Vibration | Channels.Light));
        Assert.Equal(Channels.Sound | Channels.Vibration | Channels.Light, memory.Decide(8, Channels.None));
    }

    [Fact]
    public void AChannelNotedNowIsInTheVerdictEvenWhenOthersFade()
    {
        var memory = new SenseMemory();
        memory.Decide(0, Channels.Heat);

        Assert.Equal(Channels.Sound, memory.Decide(50, Channels.Sound));
    }

    [Fact]
    public void ATurnNearTheTopOfTheRangeDoesNotOverflow()
    {
        var memory = new SenseMemory();
        memory.Decide(uint.MaxValue - 5, Channels.Heat);

        Assert.Equal(Channels.Heat, memory.Decide(uint.MaxValue, Channels.None));
    }

    [Fact]
    public void ANewMemoryHoldsNothingFromAnother()
    {
        var first = new SenseMemory();
        first.Decide(100, Channels.Heat);

        Assert.Equal(Channels.None, new SenseMemory().Decide(105, Channels.None));
    }
}
