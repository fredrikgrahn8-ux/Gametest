using MessagePack;

namespace Gametest.Rules.Protocol;

/// <summary>The NATS subjects the gateway, the cell servers and the service host talk over.</summary>
public static class Subjects
{
    public const string WorldJoin = "world.join";
    public const string WorldLeft = "world.left";

    /// <summary>The gateway tells the world module that a player's window was gone before the player came in: no cell server had it.</summary>
    public const string WorldNeverIn = "world.never-in";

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

    /// <summary>A cell server saves its players here.</summary>
    public const string SavingSave = "service.saving.save";

    /// <summary>A cell server asks here for the players it last saved.</summary>
    public const string SavingLoad = "service.saving.load";

    /// <summary>A cell server asks here for a thing's saved row by its id, whichever server wrote it.</summary>
    public const string SavingLoadThing = "service.saving.loadthing";

    /// <summary>The gateway of a kept world asks here who has been in it before.</summary>
    public const string SavingPersons = "service.saving.persons";

    /// <summary>The gateway of a kept world has a new player's number and the hash of its key kept here, before the player is let in.</summary>
    public const string SavingRemember = "service.saving.remember";

    /// <summary>Asks here for the saved rows of players by their numbers, whichever server wrote them.</summary>
    public const string SavingLoadPlayers = "service.saving.loadplayers";

    /// <summary>Outside <c>world.&gt;</c>, so the world module does not hear its own news.</summary>
    public const string PartitionChanged = "partition.changed";

    /// <summary>The registry publishes the partition map here, so a service learns each server's fencing number.</summary>
    public const string WorldMap = "world.map";

    /// <summary>
    /// The root the economy's answers to the things requests come back under. It must not be under <c>_INBOX</c>:
    /// the NATS client library routes every subject below its inbox prefix through its own request-reply mux, which
    /// takes exact subject names only, so a wildcard subscription there never receives anything.
    /// </summary>
    public const string ThingsAnswersRoot = "answers.things";

    /// <summary><c>answers.things.&lt;unique&gt;.&gt;</c>: one listener's wildcard for the things answers; the turn is the last token of a reply subject.</summary>
    public static string ThingsAnswers(string unique)
    {
        ArgumentException.ThrowIfNullOrEmpty(unique);
        return $"{ThingsAnswersRoot}.{unique}.>";
    }

    /// <summary>The root the saving service's answers to the silo's thing loads come back under; outside <c>_INBOX</c>, as <see cref="ThingsAnswersRoot"/>.</summary>
    public const string SiloAnswersRoot = "answers.silo";

    /// <summary><c>answers.silo.&lt;unique&gt;.&gt;</c>: one listener's wildcard for the silo's thing load answers; the turn of the ask is the last token of a reply subject.</summary>
    public static string SiloAnswers(string unique)
    {
        ArgumentException.ThrowIfNullOrEmpty(unique);
        return $"{SiloAnswersRoot}.{unique}.>";
    }

    /// <summary>The root the saving service's answers about the players' saved rows come back under; outside <c>_INBOX</c>, as <see cref="ThingsAnswersRoot"/>.</summary>
    public const string PlayersAnswersRoot = "answers.players";

    /// <summary><c>answers.players.&lt;unique&gt;.&gt;</c>: one listener's wildcard for the answers about the players' saved rows; the turn of the ask is the last token of a reply subject.</summary>
    /// <param name="unique">The listener's own token.</param>
    /// <returns>The wildcard.</returns>
    public static string PlayersAnswers(string unique)
    {
        ArgumentException.ThrowIfNullOrEmpty(unique);
        return $"{PlayersAnswersRoot}.{unique}.>";
    }

    private static readonly string[] CellKinds = ["joined", "left", "state", "handover", "shadows", "taken", "back"];

    /// <summary><c>cell.&lt;server&gt;.&lt;kind&gt;</c>, where kind is joined, left, state, handover, shadows, taken or back.</summary>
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

/// <summary>
/// What travels on a NATS subject: a player, whether the message is reliable, and the encoded message; Server and Fence are the
/// sending cell server and its fencing number, both 0 when the gateway sends.
/// </summary>
/// <param name="PlayerId">The player.</param>
/// <param name="Reliable">Whether it must arrive.</param>
/// <param name="Payload">The encoded message.</param>
/// <param name="Server">The sending cell server.</param>
/// <param name="Fence">Its fencing number.</param>
/// <param name="Window">
/// The number of the player's window at the gateway: from the gateway with a player that joins or is back, and from the cell server
/// with that window's welcome, or with the word that there is no body for it. 0 on everything else.
/// </param>
/// <param name="Gone">
/// From a cell server to the gateway: the player's body is gone from there, and there is no payload. From the gateway to a cell
/// server that was to take the player up: the body is on another one.
/// </param>
[MessagePackObject]
public sealed record Envelope(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] bool Reliable,
    [property: Key(2)] byte[] Payload,
    [property: Key(3)] int Server = 0,
    [property: Key(4)] long Fence = 0,
    [property: Key(5)] int Window = 0,
    [property: Key(6)] bool Gone = false);
