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

    /// <summary>The length of a player's own key (<see cref="Persons"/>), in bytes.</summary>
    public const int PersonKeyLength = 32;

    private static int Head => KeyPrefix.Length + sizeof(int);

    /// <summary>
    /// The key's bytes: a fixed prefix, then the protocol version as a 4-byte little-endian integer, then the player's own
    /// key when it has one.
    /// </summary>
    /// <param name="protocolVersion">The client's protocol version.</param>
    /// <param name="personKey">The player's own key, <see cref="PersonKeyLength"/> bytes, or empty for one who has none.</param>
    /// <returns>The bytes.</returns>
    public static byte[] ConnectKey(int protocolVersion, ReadOnlySpan<byte> personKey = default)
    {
        if (personKey.Length is not (0 or PersonKeyLength))
        {
            throw new ArgumentException($"A player's key has {PersonKeyLength} bytes.", nameof(personKey));
        }

        var key = new byte[Head + personKey.Length];
        KeyPrefix.CopyTo(key, 0);
        BinaryPrimitives.WriteInt32LittleEndian(key.AsSpan(KeyPrefix.Length), protocolVersion);
        personKey.CopyTo(key.AsSpan(Head));
        return key;
    }

    /// <summary>The player's own key in a well-formed connect key; empty when it has none. It is a secret: never logged.</summary>
    /// <param name="connectKey">The connect key.</param>
    /// <returns>The player's key.</returns>
    public static ReadOnlySpan<byte> PersonKey(ReadOnlySpan<byte> connectKey) =>
        ClientVersion(connectKey) is null ? [] : connectKey[Head..];

    /// <summary>The version a well-formed key carries, or null if the bytes are not a connect key.</summary>
    public static int? ClientVersion(ReadOnlySpan<byte> connectKey)
    {
        if ((connectKey.Length != Head && connectKey.Length != Head + PersonKeyLength) || !connectKey[..KeyPrefix.Length].SequenceEqual(KeyPrefix))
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
