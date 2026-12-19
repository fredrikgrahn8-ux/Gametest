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
    public const string WorldOwned = "world.owned";

    /// <summary>The economy service books a transfer here.</summary>
    public const string EconomyBook = "service.economy.book";

    /// <summary>The economy service answers the ledger's totals here.</summary>
    public const string EconomySum = "service.economy.sum";

    /// <summary>The economy service answers who holds each thing here.</summary>
    public const string EconomyThings = "service.economy.things";

    /// <summary>Outside <c>world.&gt;</c>, so the world module does not hear its own news.</summary>
    public const string PartitionChanged = "partition.changed";

    private static readonly string[] CellKinds = ["joined", "left", "state", "handover", "shadows", "taken"];

    /// <summary><c>cell.&lt;server&gt;.&lt;kind&gt;</c>, where kind is joined, left, state, handover, shadows or taken.</summary>
    public static string Cell(int server, string kind)
    {
        if (!CellKinds.Contains(kind, StringComparer.Ordinal))
        {
            throw new ArgumentException($"'{kind}' is not a kind of cell subject.", nameof(kind));
        }

        return $"cell.{server}.{kind}";
    }

    /// <summary><c>service.&lt;name&gt;.hello</c>, where the name is lower-case letters and hyphens.</summary>
    public static string ServiceHello(string name)
    {
        if (string.IsNullOrEmpty(name) || !name.All(c => c is (>= 'a' and <= 'z') or '-'))
        {
            throw new ArgumentException($"'{name}' is not a service name: use lower-case letters and hyphens.", nameof(name));
        }

        return $"service.{name}.hello";
    }
}

/// <summary>What travels on a NATS subject: a player, whether the message is reliable, and the encoded message; Server and Fence are the sending cell server and its fencing number, both 0 when the gateway sends.</summary>
[MessagePackObject]
public sealed record Envelope(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] bool Reliable,
    [property: Key(2)] byte[] Payload,
    [property: Key(3)] int Server = 0,
    [property: Key(4)] long Fence = 0);
