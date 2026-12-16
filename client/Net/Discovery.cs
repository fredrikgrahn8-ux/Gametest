using System.Net;
using Gametest.Rules.Protocol;
using LiteNetLib;
using MessagePack;

namespace Gametest.Client.Net;

/// <summary>
/// LiteNetLib's LAN discovery: the discovery request, broadcast to the gateway's port (or sent to one address),
/// and the gateway's reply. Polled from the Godot main thread; no thread of its own.
/// </summary>
public sealed class Discovery : IDisposable
{
    private readonly NetManager manager;

    public Discovery()
    {
        var listener = new EventBasedNetListener();
        listener.NetworkReceiveUnconnectedEvent += (from, reader, _) => OnReply(from, reader.GetRemainingBytes());
        manager = new NetManager(listener) { UnconnectedMessagesEnabled = true };
        manager.Start();
    }

    /// <summary>The first gateway that answered, or null.</summary>
    public (DiscoveryReply Reply, IPAddress Address)? Found { get; private set; }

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
        if (Found is not null)
        {
            return;
        }

        try
        {
            var address = from.Address.IsIPv4MappedToIPv6 ? from.Address.MapToIPv4() : from.Address;
            Found = (Codec.DecodeReply(bytes), address);
        }
        catch (MessagePackSerializationException)
        {
            // Not a gateway's reply; keep listening.
        }
    }
}
