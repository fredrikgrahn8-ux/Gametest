using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>The players a cell server reports as in transit (<see cref="OwnedReport.Transit"/>).</summary>
public static class TransitList
{
    /// <summary>
    /// The held hand-overs and the kept ones, each player once (a held player's own target wins over a kept one) and
    /// none that is a member, in player order, so a report never has a player both owned and in transit.
    /// </summary>
    public static IReadOnlyList<InTransit> Of(IReadOnlyList<InTransit> held, IReadOnlyList<InTransit> kept, IReadOnlyCollection<int> members)
    {
        ArgumentNullException.ThrowIfNull(held);
        ArgumentNullException.ThrowIfNull(kept);
        ArgumentNullException.ThrowIfNull(members);
        var byPlayer = new SortedDictionary<int, InTransit>();
        foreach (var t in kept)
        {
            byPlayer[t.PlayerId] = t;
        }

        foreach (var t in held)
        {
            byPlayer[t.PlayerId] = t;
        }

        var memberSet = members as ISet<int> ?? members.ToHashSet();
        return [.. byPlayer.Values.Where(t => !memberSet.Contains(t.PlayerId))];
    }

    /// <summary>
    /// The held hand-overs, those released but not yet sent, and the kept ones, as <see cref="Of(IReadOnlyList{InTransit}, IReadOnlyList{InTransit}, IReadOnlyCollection{int})"/>
    /// with the released counted as held (after them, so a released player's target wins over its held one).
    /// </summary>
    public static IReadOnlyList<InTransit> Of(
        IReadOnlyList<InTransit> held,
        IReadOnlyList<InTransit> released,
        IReadOnlyList<InTransit> kept,
        IReadOnlyCollection<int> members)
    {
        ArgumentNullException.ThrowIfNull(held);
        ArgumentNullException.ThrowIfNull(released);
        return Of([.. held, .. released], kept, members);
    }
}
