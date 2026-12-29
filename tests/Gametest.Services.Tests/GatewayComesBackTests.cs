using Gametest.Logic;
using Gametest.Rules;
using Gametest.Rules.Protocol;

namespace Gametest.Services.Tests;

/// <summary>
/// A player's body may be there when its window is not, and the next window comes to it (step E6): a real gateway with real
/// connections, and the cell servers in the test's hand (<see cref="Cluster"/>). The place of a welcome says whose welcome it is.
/// </summary>
public class GatewayComesBackTests
{
    private static readonly LastSeen Last = new(new State(-110_000, -500, 0), 60, (byte)BodyState.Damaged);

    private static string Joined { get; } = Subjects.Cell(1, "joined");

    private static string Left { get; } = Subjects.Cell(1, "left");

    private static string Back { get; } = Subjects.Cell(1, "back");

    private static Welcome At(int xCm) => new(1, 5, new State(xCm, 0, 0), "abc");

    // A window that is let in and welcomed.
    private static async Task<Window> PlaysAsync(Cluster world)
    {
        var window = await world.OpenAsync();
        await world.LetInAsync();
        world.Tells(1, At(1), window: 1);
        await Cluster.UntilAsync(() => window.WelcomedAt.Count == 1);
        return window;
    }

    [Fact]
    public async Task TheRouteStandsUntilTheCellSaysGone()
    {
        await using var world = new Cluster();
        await (await PlaysAsync(world)).DisposeAsync();

        await world.UntilSentAsync(Left);
        await Task.Delay(200);
        Assert.Empty(world.Sent(Subjects.WorldLeft));
        Assert.Empty(world.Sent(Subjects.WorldNeverIn));

        // It goes over a border while nobody sits there, and only the server that has it can say that it is gone.
        world.TakesOver(1, 2);
        await world.UntilSentAsync(Subjects.Cell(2, "left"));
        world.SaysGone(1);
        await using (await world.OpenAsync())
        {
            Assert.Equal(2, (await world.UntilSentAsync(Subjects.Cell(2, "back"))).Window);
        }

        await world.UntilSentAsync(Subjects.Cell(2, "left"), 2);
        world.SaysGone(1, server: 2);
        await Task.Delay(100);
        await using (await world.OpenAsync())
        {
            await world.LetInAsync();
        }

        Assert.Equal(2, world.Asked);
    }

    [Fact]
    public async Task AWindowOpenedWhileTheBodyStandsGoesToItsServer()
    {
        await using var world = new Cluster();
        await (await PlaysAsync(world)).DisposeAsync();
        await world.UntilSentAsync(Left);

        await using var window = await world.OpenAsync();
        var back = await world.UntilSentAsync(Back);

        Assert.Equal((1, 2), (back.PlayerId, back.Window));

        // What was for the window before does not come to this one: not even its welcome.
        world.Tells(1, At(7), window: 1);
        world.Tells(1, new LetInSoon(1));
        world.Tells(1, At(2), window: 2);
        world.Tells(1, new PlayerLeft(9));
        await Cluster.UntilAsync(() => window.Received.OfType<PlayerLeft>().Any());
        Assert.Equal([typeof(Welcome), typeof(PlayerLeft)], window.Received.Select(m => m.GetType()));
        Assert.Equal([2], window.WelcomedAt);

        // And what it does goes to the body's server.
        window.Send(new CallForHelp());
        await world.UntilSentAsync(Subjects.Cell(1, "state"));
        Assert.Equal(1, world.Asked);
        Assert.Single(world.Sent(Joined));
        Assert.Empty(world.Sent(Subjects.WorldNeverIn));
    }

    // "Back" and "gone" cross each other on the way.
    [Fact]
    public async Task AWindowOpenedAsTheBodyGoesIsLetInOnce()
    {
        await using var world = new Cluster();
        await (await PlaysAsync(world)).DisposeAsync();
        await world.UntilSentAsync(Left);
        await using var window = await world.OpenAsync();
        await world.UntilSentAsync(Back);

        world.GoesFrom(1, Last);
        world.SaysGone(1);

        var (playerId, reply) = await world.LetInWhoAsync();
        Assert.Equal((1, Last.Place, Last.Suit, true), (playerId, reply.Place, reply.Suit, reply.Returns));
        Assert.True(window.HasToWait);

        // The word that it is gone comes once more, about the window that asked for the old body; that one is welcomed by now.
        world.Tells(1, At(2), window: 2);
        await Cluster.UntilAsync(() => window.WelcomedAt.Count == 1);
        world.SaysGone(1, window: 2);
        world.Tells(1, new PlayerLeft(9));
        await Cluster.UntilAsync(() => window.Received.OfType<PlayerLeft>().Any());
        await Task.Delay(200);
        Assert.True(window.IsOpen);
        Assert.Equal((2, 2), (world.Asked, world.Sent(Joined).Count));
        Assert.Equal(2, world.Sent(Joined)[1].Window);
    }

    // Three windows with one key, as when somebody clicks three times.
    [Fact]
    public async Task OnlyTheNewestWindowGetsItsOwnWelcome()
    {
        await using var world = new Cluster();
        await using var first = await PlaysAsync(world);
        await using var second = await world.OpenAsync();
        await world.UntilSentAsync(Back);
        await using var third = await world.OpenAsync();
        Assert.Equal(3, (await world.UntilSentAsync(Back, 2)).Window);

        // The server answers both, and in between with what it had already said.
        world.Tells(1, At(2), window: 2);
        world.Tells(1, new PlayerLeft(8));
        world.Tells(1, At(3), window: 3);
        world.Tells(1, new PlayerLeft(9));

        await Cluster.UntilAsync(() => third.Received.OfType<PlayerLeft>().Any());
        Assert.Equal([3], third.WelcomedAt);
        Assert.Equal([9], third.Received.OfType<PlayerLeft>().Select(l => l.PlayerId));
        await Cluster.UntilAsync(() => first.Farewell is not null && second.Farewell is not null);
        Assert.Equal((AgainText.OlderWindow, AgainText.OlderWindow), (first.Farewell, second.Farewell));
        Assert.Equal([1], first.WelcomedAt);
        Assert.Empty(second.Received);

        // That the older ones are closed says nothing of the newest.
        await first.DisposeAsync();
        await second.DisposeAsync();
        await Task.Delay(200);
        Assert.Empty(world.Sent(Left));
        Assert.True(third.IsOpen);
        Assert.Equal(1, world.Asked);
    }

    [Fact]
    public async Task OneWhoLoggedOutIsToldSoAndLetGo()
    {
        using var log = new StringWriter();
        await using (var world = new Cluster(log: log))
        {
            await using var window = await PlaysAsync(world);

            world.GoesFrom(1, Last);

            await Cluster.UntilAsync(() => window.Farewell is not null);
            Assert.Equal("you have logged out", window.Farewell);
            Assert.Equal(AgainText.LoggedOut, window.Farewell);
            await Task.Delay(100);
            Assert.Empty(world.Sent(Left));

            // The same key is the same player, and it comes to where it was.
            await using var again = await world.OpenAsync();
            Assert.Equal(Last.Place, (await world.LetInAsync()).Place);
        }

        Assert.Contains("client 1 has logged out", log.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(Convert.ToHexString(Cluster.Key), log.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ABodyWithoutAWindowThatChangesServerIsToldOfThere()
    {
        await using var world = new Cluster();
        await (await PlaysAsync(world)).DisposeAsync();
        await world.UntilSentAsync(Left);

        // Handed over.
        world.TakesOver(1, 2);
        var left = await world.UntilSentAsync(Subjects.Cell(2, "left"));
        Assert.Equal((1, false), (left.PlayerId, left.Gone));

        // Its server falls: the next one hears with the same word that nobody sits there.
        var map = Partition.SplitAtX(0, 1, 3).ToMap(2, [new ServerFence(1, 1, 1, false), new ServerFence(2, 1, 1, true), new ServerFence(3, 1, 1, false)]);
        world.Changes(new PartitionChanged(map, [new Move(2, 3)]));
        var taken = await world.UntilSentAsync(Subjects.Cell(3, "taken"));
        Assert.True(Codec.TryDecodeInternal<Taken>(taken.Payload)!.Away);

        // It was on its way when that server fell, and another has it: the one that was told to take it up hears that too.
        world.TakesOver(1, 1);
        Assert.Equal((1, true), ((await world.UntilSentAsync(Subjects.Cell(3, "left"))).PlayerId, world.Sent(Subjects.Cell(3, "left"))[0].Gone));
        await world.UntilSentAsync(Left, 2);
        Assert.False(world.Sent(Left)[1].Gone);
    }

    // One sits there, or waits to: the next server is told as ever, or hears of the window that waits too.
    [Fact]
    public async Task ABodyWithAWindowThatChangesServerGoesOnThere()
    {
        await using var world = new Cluster();
        await using var window = await PlaysAsync(world);
        world.TakesOver(1, 2);
        var map = Partition.SplitAtX(0, 1, 3).ToMap(2, [new ServerFence(1, 1, 1, false), new ServerFence(2, 1, 1, true), new ServerFence(3, 1, 1, false)]);
        await Task.Delay(100);
        world.Changes(new PartitionChanged(map, [new Move(2, 3)]));
        Assert.Empty((await world.UntilSentAsync(Subjects.Cell(3, "taken"))).Payload);

        await using var next = await world.OpenAsync();
        await world.UntilSentAsync(Subjects.Cell(3, "back"));
        world.TakesOver(1, 1);
        Assert.Equal(2, (await world.UntilSentAsync(Back)).Window);
        Assert.Empty(world.Sent(Subjects.Cell(2, "left")).Concat(world.Sent(Left)));

        // The one that was to take it up expects it no more.
        Assert.True(Assert.Single(world.Sent(Subjects.Cell(3, "left"))).Gone);
    }

    [Fact]
    public async Task AFencedServersGoneIsNotHeard()
    {
        using var log = new StringWriter();
        await using var world = new Cluster(log: log);
        await using var window = await PlaysAsync(world);
        world.Changes(new PartitionChanged(Partition.SingleServer().ToMap(2, [new ServerFence(1, 5, 5, false)]), []));
        await Task.Delay(100);

        world.SaysGone(1);

        await Cluster.UntilAsync(() => log.ToString().Contains("refused a message from cell server 1: fencing number 1 is old", StringComparison.Ordinal));
        await Task.Delay(100);
        Assert.True(window.IsOpen);
        await window.DisposeAsync();
        await world.UntilSentAsync(Left);
        await using var next = await world.OpenAsync();
        await world.UntilSentAsync(Back);
        Assert.Equal(1, world.Asked);
    }

    // It waits for a body that the server does not know, as when the server began again: the gateway hears so, and it is let in.
    [Fact]
    public async Task AWindowWhoseServerKnowsNoBodyIsLetIn()
    {
        await using var world = new Cluster();
        await (await PlaysAsync(world)).DisposeAsync();
        await world.UntilSentAsync(Left);
        await using var window = await world.OpenAsync();
        await world.UntilSentAsync(Back);

        world.SaysGone(1, window: 1);
        await Task.Delay(200);
        Assert.Equal(1, world.Asked);
        world.SaysGone(1, window: 2);

        await world.LetInAsync();
        Assert.Equal(2, world.Asked);
    }
}
