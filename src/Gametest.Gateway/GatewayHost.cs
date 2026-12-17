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
/// The gateway: LiteNetLib connections from clients and LAN discovery on one side, NATS to the cell server on the
/// other. One loop touches the <see cref="NetManager"/> and everything derived from it; the NATS subscription only
/// queues what it receives for that loop.
/// </summary>
public sealed class GatewayHost(BuildStamp stamp, INatsClient nats, TextWriter log, int port = Protocol.Port)
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(1);

    // Every player goes to cell server 1 until the gateway keeps a route per player.
    private static readonly string JoinedSubject = Subjects.Cell(1, "joined");
    private static readonly string LeftSubject = Subjects.Cell(1, "left");
    private static readonly string StateSubject = Subjects.Cell(1, "state");

    private readonly Channel<byte[]> toPlayer = Channel.CreateUnbounded<byte[]>(new UnboundedChannelOptions { SingleReader = true });
    private readonly Dictionary<int, NetPeer> peers = [];
    private readonly Dictionary<NetPeer, int> players = [];
    private readonly List<(string Subject, byte[] Data)> publishQueue = [];
    private int lastPlayerId;

    /// <summary>Runs until cancelled or until the loop or the NATS listener fails. Returns false on failure.</summary>
    public async Task<bool> RunAsync(CancellationToken cancellation)
    {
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
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            var tasks = new List<Task>
            {
                Task.Run(() => ListenAsync(linked.Token), CancellationToken.None),
                Task.Run(() => LoopAsync(manager, linked.Token), CancellationToken.None),
            };

            await Task.WhenAny(tasks).ConfigureAwait(false);
            await linked.CancelAsync().ConfigureAwait(false);

            var healthy = true;
            foreach (var task in tasks)
            {
                try
                {
                    await task.ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellation.IsCancellationRequested || linked.IsCancellationRequested)
                {
                    // Ended with the token.
                }
                catch (Exception e)
                {
                    healthy = false;
                    await log.WriteLineAsync($"the gateway stops because a part of it failed: {e.Message}").ConfigureAwait(false);
                }
            }

            if (healthy && !cancellation.IsCancellationRequested)
            {
                await log.WriteLineAsync("the gateway stops because a part of it ended unexpectedly").ConfigureAwait(false);
                healthy = false;
            }

            return healthy;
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

    private async Task LoopAsync(NetManager manager, CancellationToken cancellation)
    {
        using var timer = new PeriodicTimer(PollInterval);
        while (await timer.WaitForNextTickAsync(cancellation).ConfigureAwait(false))
        {
            manager.PollEvents();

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

        if (envelope.Payload is not { Length: > 0 })
        {
            return;
        }

        if (peers.TryGetValue(envelope.PlayerId, out var peer))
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
                request.Accept();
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
        var playerId = ++lastPlayerId;
        peers[playerId] = peer;
        players[peer] = playerId;
        log.WriteLine($"client connected {playerId} from {peer}");
        publishQueue.Add((JoinedSubject, Codec.EncodeEnvelope(new Envelope(playerId, true, []))));
    }

    private void OnPeerDisconnected(NetPeer peer)
    {
        if (!players.Remove(peer, out var playerId))
        {
            return;
        }

        peers.Remove(playerId);
        log.WriteLine($"client disconnected {playerId}");
        publishQueue.Add((LeftSubject, Codec.EncodeEnvelope(new Envelope(playerId, true, []))));
    }

    private void OnReceive(NetPeer peer, byte[] bytes)
    {
        if (players.TryGetValue(peer, out var playerId))
        {
            publishQueue.Add((StateSubject, Codec.EncodeEnvelope(new Envelope(playerId, false, bytes))));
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
