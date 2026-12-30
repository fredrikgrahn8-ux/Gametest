using System.Net;
using System.Text;
using Gametest.Rules.Protocol;
using LiteNetLib;
using MessagePack;

namespace Gametest.Client.Net;

/// <summary>
/// The client's one connection to the gateway, over LiteNetLib, with the connect key of this protocol version.
/// Polled from the Godot main thread; events are raised inside <see cref="Poll"/>.
/// </summary>
public sealed class Connection : IDisposable
{
    private readonly NetManager manager;
    private readonly IPEndPoint gateway;
    private readonly byte[] personKey;
    private NetPeer? peer;

    /// <summary>Makes the connection, not yet up.</summary>
    /// <param name="address">The gateway's address.</param>
    /// <param name="personKey">This window's own key (<see cref="PersonKey"/>), or empty for none.</param>
    public Connection(IPAddress address, byte[] personKey)
    {
        this.personKey = personKey;
        gateway = new IPEndPoint(address, Protocol.Port);
        var listener = new EventBasedNetListener();
        listener.PeerConnectedEvent += _ => Connected?.Invoke();
        listener.PeerDisconnectedEvent += (_, info) => OnDisconnected(info);
        listener.NetworkReceiveEvent += (_, reader, _, _) => OnReceive(reader.GetRemainingBytes());
        manager = new NetManager(listener);
        manager.Start();
    }

    public event Action? Connected;

    /// <summary>The gateway refused the connection; the argument is its reason, in words.</summary>
    public event Action<string>? Refused;

    /// <summary>The connection failed or ended; the argument says why.</summary>
    public event Action<string>? Lost;

    public event Action<IMessage>? Received;

    /// <summary>Whether there is a gateway to send to: not before <see cref="Connect"/>, nor once refused or lost.</summary>
    public bool IsUp => peer is not null;

    /// <summary>The payload bytes received so far, every message's encoded length; transport headers are not counted.</summary>
    public long BytesReceived { get; private set; }

    /// <summary>The payload bytes sent so far, every message's encoded length; transport headers are not counted.</summary>
    public long BytesSent { get; private set; }

    public void Connect() => peer = manager.Connect(gateway, Admission.ConnectKey(Protocol.Version, personKey));

    public void Poll() => manager.PollEvents();

    /// <summary>Sends the own state: most often unreliably, for the next one says it anew, and then in no order with what is sent reliably.</summary>
    /// <param name="state">The state.</param>
    /// <param name="mustArrive">Whether it goes as <see cref="SendReliable"/> does, and so before what is sent that way after it.</param>
    public void Send(PlayerState state, bool mustArrive = false) => SendPayload(Codec.Encode(state), mustArrive ? DeliveryMethod.ReliableOrdered : DeliveryMethod.Unreliable);

    /// <summary>Sends any other message, reliably and in order.</summary>
    public void SendReliable(IMessage message) => SendPayload(Codec.Encode(message), DeliveryMethod.ReliableOrdered);

    /// <summary>Closes the socket without a goodbye, as when the line breaks: the gateway finds out by itself.</summary>
    public void Break() => manager.Stop(false);

    /// <summary>Says goodbye to the gateway and closes the socket.</summary>
    public void Dispose() => manager.Stop(true);

    // Counted only when there is a peer to send to.
    private void SendPayload(byte[] payload, DeliveryMethod method)
    {
        if (peer is { } connected)
        {
            BytesSent += payload.Length;
            connected.Send(payload, method);
        }
    }

    private void OnDisconnected(DisconnectInfo info)
    {
        peer = null;
        if (info.Reason == DisconnectReason.ConnectionRejected)
        {
            var reason = info.AdditionalData.AvailableBytes > 0
                ? Encoding.UTF8.GetString(info.AdditionalData.GetRemainingBytes())
                : "the gateway refused the connection";
            Refused?.Invoke(reason);
        }
        else
        {
            // The gateway's own words, when it let the connection go with any.
            Lost?.Invoke(info.AdditionalData is { AvailableBytes: > 0 } words ? Encoding.UTF8.GetString(words.GetRemainingBytes()) : info.Reason.ToString());
        }
    }

    private void OnReceive(byte[] bytes)
    {
        BytesReceived += bytes.Length;
        IMessage message;
        try
        {
            message = Codec.Decode(bytes);
        }
        catch (MessagePackSerializationException)
        {
            return;
        }

        Received?.Invoke(message);
    }
}
