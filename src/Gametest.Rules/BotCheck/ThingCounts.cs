using System.Globalization;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;

namespace Gametest.Rules.BotCheck;

/// <summary>
/// Compares what the bots believed they carried when they left with who the ledger says holds each crate. A crate is
/// astray when a bot listed it as carried but the ledger gives it to another holder, or when the ledger gives it to a
/// bot that recorded what it carried and did not list it. A bot with no player (never welcomed) or whose record has no
/// carried list (an older line) says nothing either way.
/// </summary>
public static class ThingCounts
{
    /// <summary>How many crates are astray, each counted once however many bots it is astray for.</summary>
    /// <param name="bots">The bots' records.</param>
    /// <param name="owners">For each thing asset, its holder accounts in the ledger (<see cref="LedgerCounts.ThingOwners"/>).</param>
    /// <returns>The number of crates astray.</returns>
    public static int Astray(IEnumerable<BotRecord> bots, IReadOnlyDictionary<string, IReadOnlyList<string>> owners)
    {
        ArgumentNullException.ThrowIfNull(bots);
        ArgumentNullException.ThrowIfNull(owners);
        var listed = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var bot in bots.Where(b => b.Player != 0 && b.CarriedRecorded))
        {
            var account = LedgerAccount.Player(bot.Player);
            if (!listed.TryGetValue(account, out var carried))
            {
                carried = new HashSet<string>(StringComparer.Ordinal);
                listed[account] = carried;
            }

            carried.UnionWith(bot.Carried.Where(id => id >= 1).Select(LedgerAssets.Crate));
        }

        var astray = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (account, carried) in listed)
        {
            // A crate the bot believes it carries that the ledger gives to someone else.
            astray.UnionWith(carried.Where(asset =>
                owners.TryGetValue(asset, out var holders) && holders.Count > 0 && !holders.Contains(account, StringComparer.Ordinal)));
        }

        foreach (var (asset, holders) in owners)
        {
            // A crate the ledger gives to a bot that recorded what it carried and did not list it. The backpack it would leave if
            // it fell is on its own account all the while, and in no list.
            if (!IsBackpack(asset) && holders.Any(holder => listed.TryGetValue(holder, out var carried) && !carried.Contains(asset)))
            {
                astray.Add(asset);
            }
        }

        return astray.Count;
    }

    private static bool IsBackpack(string asset) =>
        asset.StartsWith("crate-", StringComparison.Ordinal) && int.TryParse(asset.AsSpan("crate-".Length), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && Backpacks.Is(id);
}
