using MessagePack;

namespace Gametest.Rules.Protocol;

/// <summary>The NATS subjects the gateway and the cell server talk over.</summary>
public static class Subjects
{
    public const string Joined = "cell.1.joined";
    public const string Left = "cell.1.left";
    public const string State = "cell.1.state";
    public const string ToPlayer = "gateway.to-player";
}

/// <summary>What travels on a NATS subject: a player, whether the message is reliable, and the encoded message.</summary>
[MessagePackObject]
public sealed record Envelope(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] bool Reliable,
    [property: Key(2)] byte[] Payload);
