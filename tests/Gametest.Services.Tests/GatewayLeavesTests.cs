using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;
using Gametest.Gateway;
using Gametest.Logic;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using Gametest.ServiceHost;
using LiteNetLib;

namespace Gametest.Services.Tests;

/// <summary>
/// Closing the window is no way home, whenever it is closed (review 4): a real gateway with real connections, and the real world
/// module behind it. The messages between them go through <see cref="FakeNats"/>, and one cell server is played by the test.
/// </summary>
public class GatewayLeavesTests
{
    private const string Json = """{ "name": "one", "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] }""";

    [Theory]
    [InlineData((byte)BodyState.Downed)]
    [InlineData((byte)BodyState.Healthy)]
    public async Task OneThatIsClosedWhileItWaitsToBeLetInIsStillWhereItWas(byte body)
    {
        var last = new LastSeen(new State(-110_000, -500, 0), 20, body);
        await using var world = new Cluster();
        await using (await world.OpenAsync())
        {
            Assert.Equal(0, (await world.LetInAsync()).Place.XCm);
        }

        await world.LeftAsync(last);

        // Opened and closed, twice, each time while the one before has just left and it is told that it has to wait; and then time
        // for the questions that would have been asked.
        for (var i = 0; i < 2; i++)
        {
            await using var window = await world.OpenAsync();
            await Cluster.UntilAsync(() => window.HasToWait);
        }

        await Task.Delay(TimeSpan.FromMilliseconds(Persons.QuietMs + 500));
        Assert.Equal(1, world.Asked);
        await using (await world.OpenAsync())
        {
            var home = await world.LetInAsync();
            Assert.Equal((last.Place, last.Suit, last.Body), (home.Place, home.Suit, home.Body));
        }
    }

    // It is closed in the moment between the question and the answer: the world has the player's place taken, and frees it.
    [Theory]
    [InlineData((byte)BodyState.Downed)]
    [InlineData((byte)BodyState.Healthy)]
    public async Task OneThatIsClosedBetweenTheQuestionAndTheAnswerIsStillWhereItWas(byte body)
    {
        var last = new LastSeen(new State(-110_000, -500, 0), 20, body);
        await using var world = new Cluster();
        await using (await world.OpenAsync())
        {
            await world.LetInAsync();
        }

        await world.LeftAsync(last);
        world.Hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using (await world.OpenAsync())
        {
            await Cluster.UntilAsync(() => world.Asked == 2);
        }

        await Task.Delay(300);
        world.Hold.SetResult();

        await using (await world.OpenAsync())
        {
            var home = await world.LetInAsync();
            Assert.Equal((last.Place, last.Suit, last.Body), (home.Place, home.Suit, home.Body));
        }
    }

    // The gateway, the world module, and cell server 1 in the test's hand.
    private sealed class Cluster : IAsyncDisposable
    {
        private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

        private readonly FakeNats nats = new();
        private readonly CancellationTokenSource stopping = new();
        private readonly Channel<JoinReply> joined = Channel.CreateUnbounded<JoinReply>();
        private readonly Channel<int> left = Channel.CreateUnbounded<int>();
        private readonly Lock world = new();
        private readonly WorldHost host;
        private readonly World places;
        private readonly Task<bool> gateway;
        private readonly int port;
        private readonly byte[] key = [.. Enumerable.Range(1, 32).Select(i => (byte)i)];
        private int asked;

        public Cluster()
        {
            var preset = Preset.Parse(Json);
            var registry = new Registry(preset.Partition, preset.CellManager);
            places = new World(preset, registry);
            host = new WorldHost(places, registry, new MemoryRegistryStore(), Json, nats, TextWriter.Null, TimeProvider.System);
            host.Register(1, 1);
            nats.Answer = AnswerAsync;
            nats.Published = Heard;
            using (var free = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
            {
                port = ((IPEndPoint)free.Client.LocalEndPoint!).Port;
            }

            gateway = new GatewayHost(new BuildStamp("abc", null), nats, TextWriter.Null, port).RunAsync(stopping.Token);
        }

        public int Asked => Volatile.Read(ref asked);

        // While it is set, the world answers a join only when it is done: the player is placed, and the gateway does not know.
        public TaskCompletionSource? Hold { get; set; }

        public static async Task UntilAsync(Func<bool> so)
        {
            var until = DateTimeOffset.UtcNow + Patience;
            while (!so())
            {
                Assert.True(DateTimeOffset.UtcNow < until, "it never came to that");
                await Task.Delay(5);
            }
        }

        public async Task<Window> OpenAsync()
        {
            var window = new Window(port, Admission.ConnectKey(Protocol.Version, key));
            await UntilAsync(() => window.IsOpen);
            return window;
        }

        public async Task<JoinReply> LetInAsync() => await joined.Reader.ReadAsync().AsTask().WaitAsync(Patience);

        // The cell server hears that the player has left, and says where it was.
        public async Task LeftAsync(LastSeen last)
        {
            var playerId = await left.Reader.ReadAsync().AsTask().WaitAsync(Patience);
            lock (world)
            {
                Assert.NotNull(host.Left(Codec.EncodeEnvelope(new Envelope(playerId, true, Codec.EncodeInternal(last), 1, 1))));
            }
        }

        public async ValueTask DisposeAsync()
        {
            await stopping.CancelAsync();
            Assert.True(await gateway);
            stopping.Dispose();
        }

        private async Task<byte[]> AnswerAsync(string subject, byte[] request)
        {
            if (subject != Subjects.WorldJoin)
            {
                return Codec.EncodeInternal(new ThingsReply([], []));
            }

            JoinReply reply;
            lock (world)
            {
                reply = places.Join(Codec.TryDecodeInternal<JoinRequest>(request)!.PlayerId);
            }

            Interlocked.Increment(ref asked);
            await (Hold?.Task ?? Task.CompletedTask);
            return Codec.EncodeInternal(reply);
        }

        private void Heard(string subject, byte[] bytes)
        {
            var envelope = Codec.DecodeEnvelope(bytes);
            lock (world)
            {
                _ = subject == Subjects.WorldLeft ? host.Left(bytes) : subject == Subjects.WorldNeverIn ? host.NeverIn(bytes) : null;
            }

            if (subject == Subjects.Cell(1, "joined"))
            {
                joined.Writer.TryWrite(Codec.TryDecodeInternal<JoinReply>(envelope.Payload)!);
            }
            else if (subject == Subjects.Cell(1, "left"))
            {
                left.Writer.TryWrite(envelope.PlayerId);
            }
        }
    }

    // A client's connection, with a thread of its own until it is closed. That it is open is not enough to close it on: the library
    // says so to the client before it has the connection in its own list, and a farewell that comes in between is answered and
    // forgotten. Something the gateway itself has said comes after that.
    private sealed class Window : IAsyncDisposable
    {
        private readonly NetManager manager;
        private readonly NetPeer peer;
        private volatile bool hasToWait;

        public Window(int port, byte[] key)
        {
            var listener = new EventBasedNetListener();
            listener.NetworkReceiveEvent += (_, reader, _, _) => hasToWait |= Codec.Decode(reader.GetRemainingBytes()) is LetInSoon;
            manager = new(listener) { UnsyncedEvents = true };
            Assert.True(manager.Start());
            peer = manager.Connect(new IPEndPoint(IPAddress.Loopback, port), LiteNetLib.Utils.NetDataWriter.FromBytes(key, false));
        }

        public bool IsOpen => peer.ConnectionState == ConnectionState.Connected;

        public bool HasToWait => hasToWait;

        // As a window that is closed: the gateway hears of it at once.
        public ValueTask DisposeAsync()
        {
            manager.DisconnectAll();
            manager.Stop();
            return ValueTask.CompletedTask;
        }
    }
}
