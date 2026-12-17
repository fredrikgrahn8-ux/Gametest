using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class FencingTests
{
    private static PartitionMap MapWith(ServerFence entry) => new(1, [], 1, [entry]);

    [Fact]
    public void NoMapRefusesNothing() => Assert.True(Fencing.IsCurrentInstance(null, 1, 1));

    [Fact]
    public void NoEntryRefusesNothing() => Assert.True(Fencing.IsCurrentInstance(MapWith(new ServerFence(2, 5, 5, true)), 1, 1));

    [Fact]
    public void AReplacedServerIsNotTheCurrentInstance() =>
        Assert.False(Fencing.IsCurrentInstance(MapWith(new ServerFence(1, 5, 5, true)), 1, 5));

    [Fact]
    public void AnEarlierInstanceIsNotTheCurrentInstance() =>
        Assert.False(Fencing.IsCurrentInstance(MapWith(new ServerFence(1, 8, 8, false)), 1, 5));

    [Fact]
    public void AFenceFromBeforeACellChangeIsStillTheInstance()
    {
        var entry = new ServerFence(1, 5, 9, false);
        Assert.True(Fencing.IsCurrentInstance(MapWith(entry), 1, 5));
        Assert.False(Fencing.AcceptsWrite(entry, 5));
        Assert.True(Fencing.AcceptsWrite(entry, 9));
    }

    [Fact]
    public void AReplacedServerWritesNothing() => Assert.False(Fencing.AcceptsWrite(new ServerFence(1, 5, 5, true), 5));
}
