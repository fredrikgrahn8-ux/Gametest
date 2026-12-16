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

    private static MessagePackSerializationException Nil() => new("The bytes hold nil, not a message.");
}
