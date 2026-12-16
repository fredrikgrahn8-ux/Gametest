using System.Net;
using System.Net.Sockets;

namespace Gametest.Rules;

/// <summary>
/// Which of a gateway's discovery replies to use: IPv4 before IPv6, and an IPv6 address without a scope
/// (such as <c>%12</c>) before a scoped one, so a link-local address is used only when it is all there is.
/// </summary>
public static class AddressPreference
{
    /// <summary>True if <paramref name="candidate"/> is to be used instead of <paramref name="current"/>.</summary>
    public static bool IsBetter(IPAddress candidate, IPAddress current) => Rank(candidate) < Rank(current);

    /// <summary>True if nothing can beat <paramref name="address"/>, so there is no reason to wait for more replies.</summary>
    public static bool IsBest(IPAddress address) => Rank(address) == 0;

    private static int Rank(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (address.AddressFamily == AddressFamily.InterNetwork || address.IsIPv4MappedToIPv6)
        {
            return 0;
        }

        return address.ScopeId == 0 && !address.IsIPv6LinkLocal ? 1 : 2;
    }
}
