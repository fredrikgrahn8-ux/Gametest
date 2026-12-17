namespace Gametest.Rules;

/// <summary>How a cell server sends its shadows to its neighbours: through NATS, or direct over UDP.</summary>
public enum ShadowRoute
{
    Nats,
    Direct,
}

/// <summary>
/// The switch <c>SHADOWS</c> and the ports of the direct route. The direct route is there only for measurement 7; the
/// default stays NATS.
/// </summary>
public static class ShadowRoutes
{
    /// <summary>Cell server n listens for direct shadows on 127.0.0.1, port <c>FirstPort + n</c>.</summary>
    public const int FirstPort = 7800;

    /// <summary>
    /// Null, empty and <c>nats</c> give <see cref="ShadowRoute.Nats"/>; <c>direct</c> gives
    /// <see cref="ShadowRoute.Direct"/>. Anything else, matched case-sensitively, is false.
    /// </summary>
    public static bool TryParse(string? value, out ShadowRoute route)
    {
        switch (value)
        {
            case null or "" or "nats":
                route = ShadowRoute.Nats;
                return true;
            case "direct":
                route = ShadowRoute.Direct;
                return true;
            default:
                route = ShadowRoute.Nats;
                return false;
        }
    }

    /// <summary>The highest server number that still has a port: 65535 − <see cref="FirstPort"/>.</summary>
    public const int LastServer = System.Net.IPEndPoint.MaxPort - FirstPort;

    /// <summary>
    /// The UDP port cell server <paramref name="server"/> receives direct shadows on. Throws for a server ≤ 0, and for
    /// one whose port would pass 65535.
    /// </summary>
    public static int PortOf(int server)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(server);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(server, LastServer);
        return FirstPort + server;
    }
}
