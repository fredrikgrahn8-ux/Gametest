using MessagePack;

namespace Gametest.Rules.Protocol;

/// <summary>Turns messages into bytes and back, in MessagePack.</summary>
public static class Codec
{
    public static byte[] Encode(IMessage m) => MessagePackSerializer.Serialize(m);

    public static IMessage Decode(ReadOnlyMemory<byte> bytes) => MessagePackSerializer.Deserialize<IMessage>(bytes.Span) ?? throw Nil();

    public static byte[] EncodeReply(DiscoveryReply r) => MessagePackSerializer.Serialize(r);

    public static DiscoveryReply DecodeReply(ReadOnlyMemory<byte> bytes) => MessagePackSerializer.Deserialize<DiscoveryReply>(bytes.Span) ?? throw Nil();

    public static byte[] EncodeEnvelope(Envelope e) => MessagePackSerializer.Serialize(e);

    public static Envelope DecodeEnvelope(ReadOnlyMemory<byte> bytes) => MessagePackSerializer.Deserialize<Envelope>(bytes.Span) ?? throw Nil();

    /// <summary>Encodes a message between the servers, one that never reaches a client.</summary>
    public static byte[] EncodeInternal<T>(T message)
        where T : class => MessagePackSerializer.Serialize(message);

    public static T DecodeInternal<T>(byte[] data)
        where T : class => MessagePackSerializer.Deserialize<T>(data) ?? throw Nil();

    private static MessagePackSerializationException Nil() => new("The bytes hold nil, not a message.");
}
