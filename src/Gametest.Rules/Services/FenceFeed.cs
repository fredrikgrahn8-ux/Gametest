using System.Globalization;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Services;

/// <summary>Feeds the world module's maps to the modules that refuse an old fencing number (concept 16.10).</summary>
public static class FenceFeed
{
    /// <summary>
    /// Decodes a <see cref="PartitionChanged"/> or a bare <see cref="PartitionMap"/> and gives its numbers to every
    /// keeper. Returns <c>&lt;name&gt;: fencing numbers from the map of version &lt;v&gt;, &lt;k&gt; cell servers</c> for
    /// each keeper not yet in <paramref name="said"/>, and adds it there. Bytes that are neither take nothing.
    /// </summary>
    public static IReadOnlyList<string> Take(IReadOnlyList<IFenceKeeper> keepers, byte[] data, ISet<string> said)
    {
        ArgumentNullException.ThrowIfNull(keepers);
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(said);

        var map = Codec.TryDecodeInternal<PartitionChanged>(data)?.Map ?? Codec.TryDecodeInternal<PartitionMap>(data);
        if (map is null)
        {
            return [];
        }

        var lines = new List<string>();
        foreach (var keeper in keepers)
        {
            keeper.Fences.Take(map);
            if (said.Add(keeper.FenceName))
            {
                lines.Add(string.Create(CultureInfo.InvariantCulture, $"{keeper.FenceName}: fencing numbers from the map of version {map.Version}, {map.Servers.Length} cell servers"));
            }
        }

        return lines;
    }
}
