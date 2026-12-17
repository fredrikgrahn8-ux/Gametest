using System.Net;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using LiteNetLib;
using MessagePack;

namespace Gametest.Client.Net;

/// <summary>
/// LiteNetLib's LAN discovery: the discovery request, broadcast to the gateway's port (or sent to one address),
/// and the gateway's reply. Polled from the Godot main thread; no thread of its own. A gateway may answer from
/// both IPv4 and IPv6; an IPv4 reply is used at once, an IPv6 one only if no IPv4 reply comes within a second.
/// </summary>
public sealed class Discovery : IDisposable
{
    private const long WaitForIPv4Ms = 1_000;

    private readonly NetManager manager;
    private (DiscoveryReply Reply, IPAddress Address)? best;
    private long firstReplyAtMs;

    public Discovery()
    {
        var listener = new EventBasedNetListener();
        listener.NetworkReceiveUnconnectedEvent += (from, reader, _) => OnReply(from, reader.GetRemainingBytes());
        manager = new NetManager(listener) { UnconnectedMessagesEnabled = true };
        manager.Start();
    }

    /// <summary>The gateway that answered, at its preferred address (see <see cref="AddressPreference"/>), or null.</summary>
    public (DiscoveryReply Reply, IPAddress Address)? Found =>
        best is { } b && (AddressPreference.IsBest(b.Address) || Environment.TickCount64 - firstReplyAtMs >= WaitForIPv4Ms)
            ? b
            : null;

    /// <summary>Asks every gateway on the local network.</summary>
    public void Broadcast() => manager.SendBroadcast(Admission.DiscoveryRequest(), Protocol.Port);

    /// <summary>Asks the gateway at one address. Returns false if the address is not one.</summary>
    public bool Ask(string address)
    {
        if (!IPAddress.TryParse(address.Trim(), out var ip))
        {
            return false;
        }

        manager.SendUnconnectedMessage(Admission.DiscoveryRequest(), new IPEndPoint(ip, Protocol.Port));
        return true;
    }

    public void Poll() => manager.PollEvents();

    public void Dispose() => manager.Stop();

    private void OnReply(IPEndPoint from, byte[] bytes)
    {
        var address = from.Address.IsIPv4MappedToIPv6 ? from.Address.MapToIPv4() : from.Address;
        if (best is { } current && !AddressPreference.IsBetter(address, current.Address))
        {
            return;
        }

        try
        {
            var reply = Codec.DecodeReply(bytes);
            if (best is null)
            {
                firstReplyAtMs = Environment.TickCount64;
            }

            best = (reply, address);
        }
        catch (MessagePackSerializationException)
        {
            // Not a gateway's reply; keep listening.
        }
    }
}
