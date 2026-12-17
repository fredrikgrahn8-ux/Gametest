using System.Buffers.Binary;
using System.Text;

namespace Gametest.Rules.Protocol;

public enum AdmissionResult
{
    Accept,
    WrongVersion,
    Malformed,
}

/// <summary>
/// What a client sends before it is a player: the LAN discovery request and the connect key (the data of the
/// connection request). Neither check ever throws, whatever the bytes are.
/// </summary>
public static class Admission
{
    private static readonly byte[] DiscoveryBytes = Encoding.UTF8.GetBytes(Protocol.DiscoveryMagic);
    private static readonly byte[] KeyPrefix = Encoding.UTF8.GetBytes("gametest-connect");

    public static bool IsDiscovery(ReadOnlySpan<byte> unconnectedMessage) => unconnectedMessage.SequenceEqual(DiscoveryBytes);

    public static byte[] DiscoveryRequest() => (byte[])DiscoveryBytes.Clone();

    /// <summary>The key's bytes: a fixed prefix, then the protocol version as a 4-byte little-endian integer.</summary>
    public static byte[] ConnectKey(int protocolVersion)
    {
        var key = new byte[KeyPrefix.Length + sizeof(int)];
        KeyPrefix.CopyTo(key, 0);
        BinaryPrimitives.WriteInt32LittleEndian(key.AsSpan(KeyPrefix.Length), protocolVersion);
        return key;
    }

    /// <summary>The version a well-formed key carries, or null if the bytes are not a connect key.</summary>
    public static int? ClientVersion(ReadOnlySpan<byte> connectKey)
    {
        if (connectKey.Length != KeyPrefix.Length + sizeof(int) || !connectKey[..KeyPrefix.Length].SequenceEqual(KeyPrefix))
        {
            return null;
        }

        return BinaryPrimitives.ReadInt32LittleEndian(connectKey[KeyPrefix.Length..]);
    }

    public static AdmissionResult Check(ReadOnlySpan<byte> connectKey) => ClientVersion(connectKey) switch
    {
        null => AdmissionResult.Malformed,
        var v when v == Protocol.Version => AdmissionResult.Accept,
        _ => AdmissionResult.WrongVersion,
    };
}
