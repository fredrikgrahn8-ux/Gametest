using Gametest.Logic;
using Gametest.Rules.Protocol;
using Gametest.ServiceHost;
using NATS.Net;

namespace Gametest.Rules.Tests.Services;

// What the world module hears of a leave: from the cell server that the body is gone, and where it was; from the gateway only of a
// window that was gone before its player came in.
public class WorldHostLeftTests
{
    private const string Json = """{ "name": "one", "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] }""";

    private static readonly LastSeen Last = new(new State(90_000, 4_000, 0), 35, (byte)BodyState.Downed);

    private static (WorldHost Host, World World) Started(NatsClient nats, bool logOut = false)
    {
        var preset = Preset.Parse(Json) with { LogOut = logOut };
        var registry = new Registry(preset.Partition, preset.CellManager);
        var world = new World(preset, registry);
        var host = new WorldHost(world, registry, new MemoryRegistryStore(), Json, nats, TextWriter.Null, TimeProvider.System);
        host.Register(1, 1);
        world.Join(7);
        return (host, world);
    }

    private static byte[] FromServer(long fence, LastSeen last, int server = 1) =>
        Codec.EncodeEnvelope(new Envelope(7, true, Codec.EncodeInternal(last), server, fence));

    // One it had not taken up: it knows only that it is gone.
    private static byte[] FromServer(long fence) => Codec.EncodeEnvelope(new Envelope(7, true, [], 1, fence));

    private static readonly byte[] FromGateway = Codec.EncodeEnvelope(new Envelope(7, true, []));

    [Fact]
    public async Task ThePlaceTheCellServerLastJudgedIsWhereItComesBack()
    {
        await using var nats = new NatsClient();
        var (host, world) = Started(nats);

        Assert.Equal($"player left 7{Environment.NewLine}player 7 was last on cell server 1", host.Left(FromServer(1, Last)));

        // Its place is free, though the gateway says nothing.
        Assert.Equal(1, world.Join(8).PlaceNumber);
        var again = world.Join(7);
        Assert.Equal((90_000, (byte)35, (byte)BodyState.Downed), (again.Place.XCm, again.Suit, again.Body));
        Assert.True(again.Returns);
    }

    // The server that fell had told nothing, and the next one never found the body.
    [Fact]
    public async Task OneThatNoServerFoundBeginsAtItsPlace()
    {
        await using var nats = new NatsClient();
        var (host, world) = Started(nats);
        host.Left(FromServer(1, Last));
        world.Join(7);

        Assert.Equal("player left 7", host.Left(FromServer(1)));

        Assert.Equal((0, false), (world.Join(7).Place.XCm, world.Join(7).Returns));
    }

    // The server fell as one came in, before it had saved it: where it stood last evening, or when it left this one, is still the
    // newest that is known, and that is no way home. Of one who lay down the next server reads the row, however old.
    [Theory]
    [InlineData(true, true, BodyState.Healthy, true)]
    [InlineData(true, false, BodyState.Damaged, true)]
    [InlineData(true, false, BodyState.Downed, false)]
    [InlineData(false, false, BodyState.Healthy, false)]
    public async Task OneWhoStoodAndWhomNoServerFoundIsStillWhereItStoodWithTheRule(bool logOut, bool isFromTheEveningBefore, BodyState body, bool keeps)
    {
        await using var nats = new NatsClient();
        var (host, world) = Started(nats, logOut);
        host.Left(FromServer(1, Last with { Body = (byte)body }));
        if (isFromTheEveningBefore)
        {
            (host, world) = Started(nats, logOut);
            world.LeaveUnseen(7);
            world.Resume([new SavedPlayer(new HandOver(7, Last.Place, 40, Suit: Last.Suit, Body: (byte)body), 0, 0, 0, 90)]);
        }

        world.Join(7);

        Assert.Equal("player left 7", host.Left(FromServer(1)));

        Assert.Equal(keeps ? new JoinReply(1, Last.Place, 1, 0, Last.Suit, (byte)body, 0, true) : new JoinReply(1, new State(0, 0, 0), 1), world.Join(7));
    }

    // The gateway tells of a window that was gone before its player came in: what the cell server said last still holds.
    [Fact]
    public async Task OneThatNeverCameInIsStillWhereItWas()
    {
        await using var nats = new NatsClient();
        var (host, world) = Started(nats);
        host.Left(FromServer(1, Last));
        world.Join(7);

        Assert.Equal("player 7 left before it came in", host.NeverIn(FromGateway));
        Assert.Null(host.NeverIn([1, 2, 3]));

        Assert.Equal((90_000, (byte)BodyState.Downed), (world.Join(7).Place.XCm, world.Join(7).Body));
    }

    // A server that has been replaced, or that started before the one that runs now, does not say where anyone is.
    [Fact]
    public async Task AServerThatIsNotTheRunningOneIsNotBelieved()
    {
        await using var nats = new NatsClient();
        var (host, world) = Started(nats);
        host.Register(1, 2);

        Assert.Null(host.Left(FromServer(1, Last)));
        Assert.Null(host.Left(FromServer(1)));

        // Nor is its place given to another.
        Assert.Equal(2, world.Join(8).PlaceNumber);
        Assert.Equal((0, false), (world.Join(7).Place.XCm, world.Join(7).Returns));
    }

    [Fact]
    public async Task WhatIsNoLeaveChangesNothing()
    {
        await using var nats = new NatsClient();
        var (host, world) = Started(nats);

        Assert.Null(host.Left([1, 2, 3]));
        Assert.Null(host.Left(FromServer(1, Last with { Suit = 101 })));
        Assert.Null(host.Left(Codec.EncodeEnvelope(new Envelope(0, true, []))));

        Assert.Equal(1, world.Join(7).PlaceNumber);
        Assert.Equal(2, world.Join(8).PlaceNumber);
    }
}
