using MessagePack;

namespace Gametest.Rules.Protocol;

/// <summary>The NATS subjects the gateway, the cell servers and the service host talk over.</summary>
public static class Subjects
{
    public const string WorldJoin = "world.join";
    public const string WorldLeft = "world.left";
    public const string WorldAssignment = "world.assignment";
    public const string GatewayRoute = "gateway.route";
    public const string ToPlayer = "gateway.to-player";

    private static readonly string[] CellKinds = ["joined", "left", "state", "handover", "shadows"];

    /// <summary><c>cell.&lt;server&gt;.&lt;kind&gt;</c>, where kind is joined, left, state, handover or shadows.</summary>
    public static string Cell(int server, string kind)
    {
        if (!CellKinds.Contains(kind, StringComparer.Ordinal))
        {
            throw new ArgumentException($"'{kind}' is not a kind of cell subject.", nameof(kind));
        }

        return $"cell.{server}.{kind}";
    }
}

/// <summary>What travels on a NATS subject: a player, whether the message is reliable, and the encoded message.</summary>
[MessagePackObject]
public sealed record Envelope(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] bool Reliable,
    [property: Key(2)] byte[] Payload);
