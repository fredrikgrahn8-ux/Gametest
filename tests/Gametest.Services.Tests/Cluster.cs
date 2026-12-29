using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Channels;
using Gametest.Gateway;
using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Rules;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.ServiceHost;
using Gametest.Services.Economy;
using Gametest.Services.Saving;
using LiteNetLib;
using NATS.Client.Core;

namespace Gametest.Services.Tests;

/// <summary>
/// The gateway with real connections, the real world module, the real saving module and the real ledger behind it, and cell server 1 in the test's
/// hand. The messages between them go through <see cref="FakeNats"/>.
/// </summary>
internal sealed class Cluster : IAsyncDisposable
{
    private const string Json = """{ "name": "one", "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] }""";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly FakeNats nats = new();
    private readonly CancellationTokenSource stopping = new();
    private readonly Channel<(int PlayerId, JoinReply Reply)> joined = Channel.CreateUnbounded<(int PlayerId, JoinReply Reply)>();
    private readonly Channel<int> left = Channel.CreateUnbounded<int>();
    private readonly ConcurrentQueue<string> questions = new();
    private readonly ConcurrentQueue<(string Subject, Envelope Envelope)> sent = new();
    private readonly Lock world = new();
    private readonly WorldHost host;
    private readonly World places;
    private readonly SavingModule saving;
    private readonly EconomyModule economy;
    private readonly Task<bool> gateway;
    private readonly int port;
    private int asked;

    /// <summary>Starts the gateway; what saving says when it is asked is to be set here, for it is asked at once.</summary>
    /// <param name="saves">The saved world, for a gateway that keeps it; null for one without a name.</param>
    /// <param name="log">What the gateway and the saving module say.</param>
    /// <param name="beforeSaving">What is waited for before the saving module answers, by subject; false for an answer that it is not kept.</param>
    /// <param name="ledger">The ledger; null for an empty one.</param>
    public Cluster(ISaveStore? saves = null, TextWriter? log = null, Func<string, Task<bool>>? beforeSaving = null, ILedgerStore? ledger = null)
    {
        var preset = Preset.Parse(Json);
        var registry = new Registry(preset.Partition, preset.CellManager);
        places = new World(preset, registry);
        host = new WorldHost(places, registry, new MemoryRegistryStore(), Json, nats, TextWriter.Null, TimeProvider.System);
        host.Register(1, 1);
        log = TextWriter.Synchronized(log ?? TextWriter.Null);
        saving = new SavingModule(saves ?? new MemorySaveStore(), log);
        economy = new EconomyModule(ledger ?? new MemoryLedgerStore());
        BeforeSaving = beforeSaving ?? (_ => Task.FromResult(true));
        nats.Answer = AnswerAsync;
        nats.Published = Heard;
        using (var free = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
        {
            port = ((IPEndPoint)free.Client.LocalEndPoint!).Port;
        }

        gateway = new GatewayHost(new BuildStamp("abc", null), nats, log, port, keepsWorld: saves is not null).RunAsync(stopping.Token);
    }

    /// <summary>Gets the key of the window that the tests open, as a client would keep it.</summary>
    public static byte[] Key { get; } = [.. Enumerable.Range(1, Admission.PersonKeyLength).Select(i => (byte)i)];

    public int Asked => Volatile.Read(ref asked);

    /// <summary>Gets the subject of every question that has been asked, in order.</summary>
    public IReadOnlyList<string> Questions => [.. questions];

    // While it is set, the world answers a join only when it is done: the player is placed, and the gateway does not know.
    public TaskCompletionSource? Hold { get; set; }

    public Func<string, Task<bool>> BeforeSaving { get; set; }

    /// <summary>Gets or sets how many answers that someone is remembered are lost on their way, after it has been written.</summary>
    public int AnswersLost { get; set; }

    public static async Task UntilAsync(Func<bool> so)
    {
        var until = DateTimeOffset.UtcNow + Patience;
        while (!so())
        {
            Assert.True(DateTimeOffset.UtcNow < until, "it never came to that");
            await Task.Delay(5);
        }
    }

    public async Task<Window> OpenAsync(byte[]? key = null)
    {
        var window = Knock(key);
        await UntilAsync(() => window.IsOpen);
        return window;
    }

    /// <summary>A window that tries to come in, whether the gateway listens or not.</summary>
    /// <param name="key">Its key; null for <see cref="Key"/>.</param>
    public Window Knock(byte[]? key = null) => new(port, Admission.ConnectKey(Protocol.Version, key ?? Key));

    /// <summary>What the economy answers to a booking, as a cell server sends it.</summary>
    /// <param name="booking">The booking.</param>
    /// <returns>What came of it.</returns>
    public async Task<BookOutcome> BookAsync(BookRequest booking) =>
        (BookOutcome)Codec.DecodeInternal<BookReply>((await economy.AnswerLedgerAsync(Subjects.EconomyBook, Codec.EncodeInternal(booking), stopping.Token))!).Outcome;

    /// <summary>The cells the economy says that a player has.</summary>
    /// <param name="player">The player.</param>
    /// <returns>The Wh.</returns>
    public async Task<long> CellsOfAsync(int player)
    {
        var reply = Codec.DecodeInternal<ThingsReply>((await economy.AnswerLedgerAsync(Subjects.EconomyThings, Codec.EncodeInternal(new ThingsRequest(true)), stopping.Token))!);
        return reply.Holdings!.Where(h => h.Account == LedgerAccount.Player(player) && h.Asset == LedgerAssets.Cells).Sum(h => h.Amount);
    }

    public async Task<JoinReply> LetInAsync() => (await LetInWhoAsync()).Reply;

    public async Task<(int PlayerId, JoinReply Reply)> LetInWhoAsync() => await joined.Reader.ReadAsync().AsTask().WaitAsync(Patience);

    /// <summary>What the gateway has sent on a subject, in order.</summary>
    /// <param name="subject">The subject.</param>
    /// <returns>The envelopes.</returns>
    public IReadOnlyList<Envelope> Sent(string subject) => [.. sent.Where(s => s.Subject == subject).Select(s => s.Envelope)];

    /// <summary>Waits until the gateway has sent so many on a subject.</summary>
    /// <param name="subject">The subject.</param>
    /// <param name="count">How many.</param>
    /// <returns>The last of them.</returns>
    public async Task<Envelope> UntilSentAsync(string subject, int count = 1)
    {
        await UntilAsync(() => Sent(subject).Count >= count);
        return Sent(subject)[count - 1];
    }

    // The cell server hears that the player has left; the body goes, and it says where it was.
    public async Task LeftAsync(LastSeen last) => GoesFrom(await left.Reader.ReadAsync().AsTask().WaitAsync(Patience), last);

    /// <summary>A cell server lets a body go: the world hears where it was, and then the gateway that it is gone.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="last">Where it was.</param>
    public void GoesFrom(int playerId, LastSeen last)
    {
        lock (world)
        {
            Assert.NotNull(host.Left(Codec.EncodeEnvelope(new Envelope(playerId, true, Codec.EncodeInternal(last), 1, 1))));
        }

        SaysGone(playerId);
    }

    /// <summary>A cell server says to the gateway that a player's body is gone.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="server">The cell server.</param>
    /// <param name="fence">Its fencing number.</param>
    /// <param name="window">The window it answers; 0 for none.</param>
    public void SaysGone(int playerId, int server = 1, long fence = 1, int window = 0) =>
        Says(Subjects.ToPlayer, Codec.EncodeEnvelope(new Envelope(playerId, true, [], server, fence, window, true)));

    /// <summary>A cell server says something to a player.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="message">What.</param>
    /// <param name="window">The number of the window it is the welcome of; 0 for anything else.</param>
    /// <param name="server">The cell server.</param>
    public void Tells(int playerId, IMessage message, int window = 0, int server = 1) =>
        Says(Subjects.ToPlayer, Codec.EncodeEnvelope(new Envelope(playerId, true, Codec.Encode(message), server, 1, window)));

    /// <summary>A cell server says that it has taken a player over.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="server">The cell server.</param>
    public void TakesOver(int playerId, int server) => Says(Subjects.GatewayRoute, Codec.EncodeInternal(new Route(playerId, server, 1)));

    /// <summary>The world module says that the map has changed.</summary>
    /// <param name="changed">The change.</param>
    public void Changes(PartitionChanged changed) => Says(Subjects.PartitionChanged, Codec.EncodeInternal(changed));

    public async ValueTask DisposeAsync()
    {
        await stopping.CancelAsync();
        Assert.True(await gateway);
        stopping.Dispose();
    }

    private void Says(string subject, byte[] data) => nats.Say(subject, subject, data, null);

    private async Task<byte[]> AnswerAsync(string subject, byte[] request)
    {
        questions.Enqueue(subject);
        if (subject.StartsWith("service.saving.", StringComparison.Ordinal))
        {
            if (!await BeforeSaving(subject))
            {
                return Codec.EncodeInternal(new RememberReply(Codec.DecodeInternal<KnownPerson>(request).PlayerId, false));
            }

            var answer = await saving.AnswerSavingAsync(subject, request, stopping.Token) ?? throw new NatsNoReplyException();
            return subject == Subjects.SavingRemember && AnswersLost-- > 0 ? throw new NatsNoReplyException() : answer;
        }

        if (subject != Subjects.WorldJoin)
        {
            return await economy.AnswerLedgerAsync(subject, request, stopping.Token) ?? throw new NatsNoReplyException();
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
        sent.Enqueue((subject, envelope));
        lock (world)
        {
            _ = subject == Subjects.WorldLeft ? host.Left(bytes) : subject == Subjects.WorldNeverIn ? host.NeverIn(bytes) : null;
        }

        if (subject == Subjects.Cell(1, "joined"))
        {
            joined.Writer.TryWrite((envelope.PlayerId, Codec.TryDecodeInternal<JoinReply>(envelope.Payload)!));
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
internal sealed class Window : IAsyncDisposable
{
    private readonly NetManager manager;
    private readonly NetPeer peer;
    private readonly ConcurrentQueue<IMessage> received = new();
    private volatile string? farewell;

    public Window(int port, byte[] key)
    {
        var listener = new EventBasedNetListener();
        listener.NetworkReceiveEvent += (_, reader, _, _) => received.Enqueue(Codec.Decode(reader.GetRemainingBytes()));
        listener.PeerDisconnectedEvent += (_, info) => farewell = Encoding.UTF8.GetString(info.AdditionalData.GetRemainingBytes());
        manager = new(listener) { UnsyncedEvents = true };
        Assert.True(manager.Start());
        peer = manager.Connect(new IPEndPoint(IPAddress.Loopback, port), LiteNetLib.Utils.NetDataWriter.FromBytes(key, false));
    }

    public bool IsOpen => peer.ConnectionState == ConnectionState.Connected;

    public bool HasToWait => received.Any(m => m is LetInSoon);

    /// <summary>Gets what has been said to it, in order.</summary>
    public IReadOnlyList<IMessage> Received => [.. received];

    /// <summary>Gets the welcomes among it, each by its place.</summary>
    public IReadOnlyList<int> WelcomedAt => [.. received.OfType<Welcome>().Select(w => w.Place.XCm)];

    /// <summary>Gets what the gateway said when it let the window go; null until then.</summary>
    public string? Farewell => farewell;

    public void Send(IMessage message) => peer.Send(Codec.Encode(message), DeliveryMethod.ReliableOrdered);

    // As a window that is closed: the gateway hears of it at once.
    public ValueTask DisposeAsync()
    {
        manager.DisconnectAll();
        manager.Stop();
        return ValueTask.CompletedTask;
    }
}
