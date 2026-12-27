using System.Net;
using System.Text;
using System.Threading.Channels;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using LiteNetLib;
using MessagePack;
using NATS.Client.Core;
using NATS.Net;

namespace Gametest.Gateway;

/// <summary>
/// The gateway: LiteNetLib connections from clients and LAN discovery on one side, NATS to the world module and
/// the cell servers on the other. It keeps a route per player, asks the world module where a new player starts,
/// and switches the route when a cell server says it has taken the player over; the client is told nothing of it.
/// A client that comes again with a key of its own is the player it was (<see cref="Persons"/>).
/// It keeps the newest partition map, refuses what a replaced cell server sends, and moves a fallen server's players
/// to the server that got its cells. One loop touches the <see cref="NetManager"/>, the routes, the map and
/// everything derived from them; the NATS subscriptions and the join requests only queue what they receive for that
/// loop.
/// In a world that is kept (<paramref name="keepsWorld"/>) it asks the saving service, before it listens, who has been here
/// before, and lets no new player with a key in until the saving service has kept who it is: what such a one earned would else
/// belong to no one the next evening.
/// </summary>
/// <param name="stamp">The build, told to a client that looks for a server.</param>
/// <param name="nats">The way to the other servers.</param>
/// <param name="log">Where it says what happens. No key and no hash of one is ever written there.</param>
/// <param name="port">The UDP port it listens on.</param>
/// <param name="keepsWorld">Whether the world has a name and is kept from one evening to the next.</param>
public sealed class GatewayHost(BuildStamp stamp, INatsClient nats, TextWriter log, int port = Protocol.Port, bool keepsWorld = false)
{
    private const string NoWorldServer = "no world server";

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(1);
    private static readonly TimeSpan JoinTimeout = TimeSpan.FromSeconds(2);

    // A question sent in the first moments after the service host starts can be lost, so each is asked this many times, about
    // 6 s in all: the join, and in a world that is kept the one before it that a new player is remembered, so 12 s for the two.
    private const int JoinAttempts = 3;

    private readonly Channel<byte[]> toPlayer = Channel.CreateUnbounded<byte[]>(new UnboundedChannelOptions { SingleReader = true });
    private readonly Channel<byte[]> routeChanges = Channel.CreateUnbounded<byte[]>(new UnboundedChannelOptions { SingleReader = true });
    private readonly Channel<byte[]> partitionChanges = Channel.CreateUnbounded<byte[]>(new UnboundedChannelOptions { SingleReader = true });
    private readonly Channel<(int PlayerId, NetPeer Peer, JoinReply? Reply)> joinReplies = Channel.CreateUnbounded<(int PlayerId, NetPeer Peer, JoinReply? Reply)>(new UnboundedChannelOptions { SingleReader = true });
    private readonly Channel<int> remembered = Channel.CreateUnbounded<int>(new UnboundedChannelOptions { SingleReader = true });
    private readonly Routes routes = new();
    private readonly Dictionary<int, NetPeer> peers = [];
    private readonly Dictionary<NetPeer, int> players = [];
    private readonly List<(string Subject, byte[] Data)> publishQueue = [];
    private readonly HashSet<(int Server, long Fence)> refusalsLogged = [];
    private PartitionMap? map;
    private readonly Persons persons = new();

    // The own key of each client let in, until it is connected: a secret, so it is in no log line.
    private readonly Dictionary<NetPeer, byte[]> keys = [];
    private CancellationToken stopping;

    /// <summary>
    /// The players' numbers begin above the ledger's highest, asked before anyone is let in: a gateway that starts again knows
    /// no key, and would else give the first who comes another's goods. In a world that is kept it then hears from the saving
    /// service who has been here before, and which numbers have a saved player.
    /// </summary>
    private async Task NumberPlayersAsync(CancellationToken cancellation)
    {
        persons.StartAbove(await AskUntilAnsweredAsync<ThingsReply>(
            Subjects.EconomyThings, Codec.EncodeInternal(new ThingsRequest(true)), "waiting for the ledger to say which players' numbers are taken", cancellation).ConfigureAwait(false));
        if (keepsWorld)
        {
            persons.Know(await AskUntilAnsweredAsync<PersonsReply>(
                Subjects.SavingPersons, Codec.EncodeInternal(new PersonsRequest()), "waiting for the saving to say who has been here before", cancellation).ConfigureAwait(false));
        }
    }

    /// <summary>Asks once a second until it is answered, and says once that it waits.</summary>
    private async Task<T> AskUntilAnsweredAsync<T>(string subject, byte[] request, string waiting, CancellationToken cancellation)
        where T : class, IInternalMessage
    {
        var said = false;
        while (true)
        {
            try
            {
                var answer = await nats.RequestAsync<byte[], byte[]>(
                    subject, request, replyOpts: new NatsSubOpts { Timeout = JoinTimeout }, cancellationToken: cancellation).ConfigureAwait(false);
                if (answer.Data is { } data && Codec.TryDecodeInternal<T>(data) is { } reply)
                {
                    return reply;
                }
            }
            catch (Exception e) when (e is NatsNoReplyException or NatsNoRespondersException)
            {
                // Asked again below.
            }

            if (!said)
            {
                said = true;
                await log.WriteLineAsync(waiting).ConfigureAwait(false);
            }

            await Task.Delay(TimeSpan.FromSeconds(1), cancellation).ConfigureAwait(false);
        }
    }

    /// <summary>Runs until cancelled or until the loop or the NATS listener fails. Returns false on failure.</summary>
    public async Task<bool> RunAsync(CancellationToken cancellation)
    {
        try
        {
            await NumberPlayersAsync(cancellation).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return true;
        }

        var listener = new EventBasedNetListener();
        var manager = new NetManager(listener)
        {
            UnconnectedMessagesEnabled = true,
            BroadcastReceiveEnabled = true,
        };
        listener.ConnectionRequestEvent += OnConnectionRequest;
        listener.PeerConnectedEvent += OnPeerConnected;
        listener.PeerDisconnectedEvent += (peer, _) => OnPeerDisconnected(peer);
        listener.NetworkReceiveEvent += (peer, reader, _, _) => OnReceive(peer, reader.GetRemainingBytes());
        listener.NetworkReceiveUnconnectedEvent += (from, reader, _) => OnUnconnected(manager, from, reader.GetRemainingBytes());

        if (!manager.Start(port))
        {
            await log.WriteLineAsync($"the gateway could not listen on udp {port.ToString(System.Globalization.CultureInfo.InvariantCulture)}").ConfigureAwait(false);
            return false;
        }

        await log.WriteLineAsync($"gateway {stamp.Display}, listening on udp {port.ToString(System.Globalization.CultureInfo.InvariantCulture)}").ConfigureAwait(false);
        try
        {
            return await Supervisor.RunAsync(
                "the gateway",
                log,
                cancellation,
                token =>
                {
                    stopping = token;
                    return ListenAsync(token);
                },
                token =>
                {
                    stopping = token;
                    return ListenForRoutesAsync(token);
                },
                token =>
                {
                    stopping = token;
                    return ListenForPartitionAsync(token);
                },
                token =>
                {
                    stopping = token;
                    return LoopAsync(manager, token);
                }).ConfigureAwait(false);
        }
        finally
        {
            manager.Stop();
        }
    }

    private async Task ListenAsync(CancellationToken cancellation)
    {
        await foreach (var message in nats.SubscribeAsync<byte[]>(Subjects.ToPlayer, cancellationToken: cancellation).ConfigureAwait(false))
        {
            if (message.Data is { } data)
            {
                toPlayer.Writer.TryWrite(data);
            }
        }
    }

    private async Task ListenForRoutesAsync(CancellationToken cancellation)
    {
        await foreach (var message in nats.SubscribeAsync<byte[]>(Subjects.GatewayRoute, cancellationToken: cancellation).ConfigureAwait(false))
        {
            if (message.Data is { } data)
            {
                routeChanges.Writer.TryWrite(data);
            }
        }
    }

    private async Task ListenForPartitionAsync(CancellationToken cancellation)
    {
        await foreach (var message in nats.SubscribeAsync<byte[]>(Subjects.PartitionChanged, cancellationToken: cancellation).ConfigureAwait(false))
        {
            if (message.Data is { } data)
            {
                partitionChanges.Writer.TryWrite(data);
            }
        }
    }

    /// <summary>
    /// Asks the world module where a new player starts, up to <see cref="JoinAttempts"/> times of
    /// <see cref="JoinTimeout"/> each, and queues the answer for the loop. Any failure queues null, so the loop lets
    /// the client go; no client is left connected without a route. A player that has only just left waits first, and one whose
    /// window is closed again meanwhile is not asked for. A new player in a world that is kept is first remembered, and not
    /// asked for if it cannot be.
    /// </summary>
    private async Task AskWhereToJoinAsync(int playerId, NetPeer peer, long waitMs, KnownPerson? toRemember)
    {
        JoinReply? reply = null;
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(waitMs), stopping).ConfigureAwait(false);
            if (peer.ConnectionState != ConnectionState.Connected)
            {
                return;
            }

            if (toRemember is null || await RememberAsync(toRemember).ConfigureAwait(false))
            {
                // It may have taken as long as the questions last.
                if (peer.ConnectionState != ConnectionState.Connected)
                {
                    return;
                }

                // The world module answers a repeated join with the same place, so asking again after a lost answer is safe.
                reply = await RequestAsync<JoinReply>(Subjects.WorldJoin, Codec.EncodeInternal(new JoinRequest(playerId)), _ => true).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            return;
        }
        catch (Exception e)
        {
            await log.WriteLineAsync($"the join of client {playerId} failed: {e.Message}").ConfigureAwait(false);
        }

        joinReplies.Writer.TryWrite((playerId, peer, reply));
    }

    /// <summary>
    /// Has the saving service keep who a new player is, and tells the loop when it has. A refusal, that the number or the key is
    /// another's there, is final until the gateway is started again: it reads who there is only at its start, and gives the key
    /// the same number each time it comes. That is the safe side. The window stays outside and nothing is lost, while one let in
    /// would have what it earns booked to a number that is another's the next evening.
    /// </summary>
    private async Task<bool> RememberAsync(KnownPerson person)
    {
        if (await RequestAsync<RememberReply>(Subjects.SavingRemember, Codec.EncodeInternal(person), r => r.Kept && r.PlayerId == person.PlayerId).ConfigureAwait(false) is null)
        {
            await log.WriteLineAsync($"the saving did not keep who client {person.PlayerId} is").ConfigureAwait(false);
            return false;
        }

        remembered.Writer.TryWrite(person.PlayerId);
        return true;
    }

    /// <summary>Asks up to <see cref="JoinAttempts"/> times of <see cref="JoinTimeout"/> each, until there is an answer that will do; null for none.</summary>
    private async Task<T?> RequestAsync<T>(string subject, byte[] request, Func<T, bool> willDo)
        where T : class, IInternalMessage
    {
        var replyOpts = new NatsSubOpts { Timeout = JoinTimeout };
        for (var attempt = 0; attempt < JoinAttempts; attempt++)
        {
            var asked = DateTimeOffset.UtcNow;
            try
            {
                var answer = await nats.RequestAsync<byte[], byte[]>(subject, request, replyOpts: replyOpts, cancellationToken: stopping).ConfigureAwait(false);
                if (answer.Data is { } data && Codec.TryDecodeInternal<T>(data) is { } reply && willDo(reply))
                {
                    return reply;
                }
            }
            catch (Exception e) when (e is NatsNoReplyException or NatsNoRespondersException)
            {
                // Asked again below.
            }

            // Each attempt takes the whole timeout, so no answer at once does not use the attempts up.
            var rest = JoinTimeout - (DateTimeOffset.UtcNow - asked);
            if (rest > TimeSpan.Zero)
            {
                await Task.Delay(rest, stopping).ConfigureAwait(false);
            }
        }

        return null;
    }

    private async Task LoopAsync(NetManager manager, CancellationToken cancellation)
    {
        using var timer = new PeriodicTimer(PollInterval);
        while (await timer.WaitForNextTickAsync(cancellation).ConfigureAwait(false))
        {
            manager.PollEvents();

            while (remembered.Reader.TryRead(out var playerId))
            {
                persons.Remembered(playerId);
            }

            while (joinReplies.Reader.TryRead(out var joined))
            {
                OnJoinReply(joined.PlayerId, joined.Peer, joined.Reply);
            }

            // Before the route changes and the states: a move's taken message is queued before any later state of
            // the moved player, and a route from a replaced server is refused under the newest map.
            while (partitionChanges.Reader.TryRead(out var partition))
            {
                OnPartitionChanged(partition);
            }

            while (routeChanges.Reader.TryRead(out var change))
            {
                OnRoute(change);
            }

            while (toPlayer.Reader.TryRead(out var data))
            {
                Deliver(data);
            }

            if (publishQueue.Count > 0)
            {
                var pending = publishQueue.ToArray();
                publishQueue.Clear();
                foreach (var (subject, bytes) in pending)
                {
                    await nats.PublishAsync(subject, bytes, cancellationToken: cancellation).ConfigureAwait(false);
                }
            }
        }
    }

    private void Deliver(byte[] data)
    {
        Envelope envelope;
        try
        {
            envelope = Codec.DecodeEnvelope(data);
        }
        catch (MessagePackSerializationException)
        {
            return;
        }

        if (envelope.Payload is not { Length: > 0 } || !IsCurrent(envelope.Server, envelope.Fence))
        {
            return;
        }

        // One without a route is not in the world yet: what comes is meant for its older window, which has just been let go.
        if (routes.ServerOf(envelope.PlayerId) is not null && peers.TryGetValue(envelope.PlayerId, out var peer))
        {
            try
            {
                peer.Send(envelope.Payload, envelope.Reliable ? DeliveryMethod.ReliableOrdered : DeliveryMethod.Unreliable);
            }
            catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or TooBigPacketException)
            {
                Console.WriteLine($"could not send to player {envelope.PlayerId}: {exception.Message}");
            }
        }
    }

    private void OnConnectionRequest(ConnectionRequest request)
    {
        var key = request.Data.GetRemainingBytes();
        switch (Admission.Check(key))
        {
            case AdmissionResult.Accept:
                keys[request.Accept()] = Admission.PersonKey(key).ToArray();
                break;
            case AdmissionResult.WrongVersion:
                Refuse(request, $"wrong protocol version: server {Protocol.Version}, client {Admission.ClientVersion(key)}");
                break;
            default:
                Refuse(request, "malformed connection request");
                break;
        }
    }

    private void Refuse(ConnectionRequest request, string reason)
    {
        log.WriteLine($"refused {request.RemoteEndPoint}: {reason}");
        request.Reject(Encoding.UTF8.GetBytes(reason));
    }

    private void OnPeerConnected(NetPeer peer)
    {
        keys.Remove(peer, out var key);
        var (playerId, again, waitMs, drop) = persons.Come(key, Environment.TickCount64);
        if (drop && peers.Remove(playerId, out var older))
        {
            // The same player again while its older window is still here, or was killed and is still held: that one goes, and
            // the new one waits until every server has heard so.
            players.Remove(older);
            log.WriteLine($"client {playerId} comes again; its older connection is let go");
            older.Disconnect(Encoding.UTF8.GetBytes(AgainText.OlderWindow));
            TellLeft(playerId);
        }

        if (waitMs > 0)
        {
            peer.Send(Codec.Encode(new LetInSoon((int)waitMs)), DeliveryMethod.ReliableOrdered);
        }

        peers[playerId] = peer;
        players[peer] = playerId;
        log.WriteLine($"client connected {playerId} from {peer}{(again ? ", who has been here before" : "")}");
        var toRemember = keepsWorld ? persons.ToRemember(playerId) : null;
        _ = Task.Run(() => AskWhereToJoinAsync(playerId, peer, waitMs, toRemember), CancellationToken.None);
    }

    /// <summary>Routes the player to the cell server the world module named, or lets it go when there was no answer.</summary>
    private void OnJoinReply(int playerId, NetPeer asker, JoinReply? reply)
    {
        if (peers.TryGetValue(playerId, out var peer) && peer != asker)
        {
            // Gone while asking, and here again: the later connection has asked for itself.
            return;
        }

        if (peer is null)
        {
            // Gone while asking. Its departure may have reached the world module before the join did, so it is
            // sent again now that the join has been answered; the world module ignores a second one.
            if (reply is not null)
            {
                TellNeverIn(playerId);
            }

            return;
        }

        if (reply is null)
        {
            log.WriteLine($"client {playerId} is let go: {NoWorldServer}");
            peers.Remove(playerId);
            players.Remove(peer);
            persons.Leave(playerId, Environment.TickCount64);
            peer.Disconnect(Encoding.UTF8.GetBytes(NoWorldServer));
            TellNeverIn(playerId);
            return;
        }

        routes.Set(playerId, reply.Server);
        publishQueue.Add((Subjects.Cell(reply.Server, "joined"), Codec.EncodeEnvelope(new Envelope(playerId, true, Codec.EncodeInternal(reply)))));
    }

    /// <summary>
    /// A cell server has taken a player over. A player that has gone meanwhile is told to leave there too, so the
    /// cell server that took it keeps no ghost.
    /// </summary>
    private void OnRoute(byte[] data)
    {
        if (Codec.TryDecodeInternal<Route>(data) is not { } route)
        {
            return;
        }

        if (!IsCurrent(route.Server, route.Fence))
        {
            return;
        }

        if (routes.ServerOf(route.PlayerId) is null)
        {
            log.WriteLine($"player {route.PlayerId} has gone; cell server {route.Server} is told it left");
            publishQueue.Add((Subjects.Cell(route.Server, "left"), Codec.EncodeEnvelope(new Envelope(route.PlayerId, true, []))));
            return;
        }

        routes.Set(route.PlayerId, route.Server);
        log.WriteLine($"switched {route.PlayerId} to cell server {route.Server}");
    }

    /// <summary>
    /// The world module changed the partition. The newest map by version is kept; for each move, the players routed
    /// to the server that lost its cells go to the one that got them, which is told to take each one up from its
    /// next state. The taken message is queued before any later state of the player, on the same connection.
    /// </summary>
    private void OnPartitionChanged(byte[] data)
    {
        if (Codec.TryDecodeInternal<PartitionChanged>(data) is not { } changed)
        {
            return;
        }

        if (map is not null && changed.Map.Version <= map.Version)
        {
            return;
        }

        map = changed.Map;
        foreach (var move in changed.Moves)
        {
            foreach (var playerId in routes.Move(move.From, move.To))
            {
                publishQueue.Add((Subjects.Cell(move.To, "taken"), Codec.EncodeEnvelope(new Envelope(playerId, true, []))));
                log.WriteLine($"moved {playerId} from cell server {move.From} to cell server {move.To}");
            }
        }
    }

    /// <summary>
    /// Whether a message from the cell server is from its running instance under the newest map. The first refusal
    /// of each server and number is logged.
    /// </summary>
    private bool IsCurrent(int server, long fence)
    {
        if (Fencing.IsCurrentInstance(map, server, fence))
        {
            return true;
        }

        if (refusalsLogged.Add((server, fence)))
        {
            log.WriteLine($"refused a message from cell server {server}: fencing number {fence} is old");
        }

        return false;
    }

    private void OnPeerDisconnected(NetPeer peer)
    {
        keys.Remove(peer);
        if (!players.Remove(peer, out var playerId))
        {
            return;
        }

        peers.Remove(playerId);
        persons.Leave(playerId, Environment.TickCount64);
        log.WriteLine($"client disconnected {playerId}");
        TellLeft(playerId);
    }

    // The cell server that has the player, and the world module, hear that it has left; or the world module alone, that a player
    // without a route left before it came in.
    private void TellLeft(int playerId)
    {
        if (routes.ServerOf(playerId) is not { } server)
        {
            TellNeverIn(playerId);
            return;
        }

        var left = Codec.EncodeEnvelope(new Envelope(playerId, true, []));
        routes.Remove(playerId);
        publishQueue.Add((Subjects.Cell(server, "left"), left));
        publishQueue.Add((Subjects.WorldLeft, left));
    }

    // No cell server had the player, so none tells the world module where it was: what the module knows of it still holds.
    private void TellNeverIn(int playerId) =>
        publishQueue.Add((Subjects.WorldNeverIn, Codec.EncodeEnvelope(new Envelope(playerId, true, []))));

    // Everything a client sends, whatever its type (its states, Mark and ClearMark), goes to its cell server as it is.
    private void OnReceive(NetPeer peer, byte[] bytes)
    {
        if (players.TryGetValue(peer, out var playerId) && routes.ServerOf(playerId) is { } server)
        {
            publishQueue.Add((Subjects.Cell(server, "state"), Codec.EncodeEnvelope(new Envelope(playerId, false, bytes))));
        }
    }

    private void OnUnconnected(NetManager manager, IPEndPoint from, byte[] bytes)
    {
        if (Admission.IsDiscovery(bytes))
        {
            var reply = new DiscoveryReply(Protocol.Version, stamp.Commit, stamp.PullRequest);
            manager.SendUnconnectedMessage(Codec.EncodeReply(reply), from);
        }
    }
}
