using System.Globalization;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>A backpack that lies where its owner fell, and what is in it.</summary>
/// <param name="Id">Its thing's id (<see cref="Backpacks"/>).</param>
/// <param name="XCm">Where it lies, in centimetres.</param>
/// <param name="ZCm">See <paramref name="XCm"/>.</param>
/// <param name="Ore">The ore in it.</param>
/// <param name="Things">The things in it, by id.</param>
/// <param name="Placed">Of two the higher was left last.</param>
public sealed record LyingBackpack(int Id, int XCm, int ZCm, int Ore, IReadOnlyList<int> Things, long Placed);

/// <summary>
/// The backpacks as a cell server knows the ledger: those that lie on the ground, wherever that is, and those that are their
/// owners'. The ledger's answers set it, but for one that this server has booked a change of since it asked.
/// </summary>
public sealed class KnownBackpacks
{
    private readonly SortedDictionary<int, LyingBackpack> lying = [];
    private readonly SortedSet<int> home = [];
    private readonly Dictionary<int, uint> changedAt = [];

    /// <summary>All that lie on the ground, by id.</summary>
    public IReadOnlyCollection<LyingBackpack> Lying => lying.Values;

    /// <summary>One that lies on the ground; null when it does not.</summary>
    /// <param name="id">Its id.</param>
    public LyingBackpack? Of(int id) => lying.GetValueOrDefault(id);

    /// <summary>The one a player left last of those that still lie; null when none does.</summary>
    /// <param name="player">The player.</param>
    public LyingBackpack? LeftLastBy(int player) => lying.Values.Where(b => Backpacks.OwnerOf(b.Id) == player).MaxBy(b => b.Placed);

    /// <summary>The backpack a player leaves if it falls now: one of its own, else the next that is made.</summary>
    /// <param name="player">The player.</param>
    /// <returns>Its id and whether it is made already; null for a player who has no more.</returns>
    public (int Id, bool Made)? NextOf(int player)
    {
        if (home.FirstOrDefault(id => Backpacks.OwnerOf(id) == player) is var own and not 0)
        {
            return (own, true);
        }

        var last = lying.Keys.LastOrDefault(id => Backpacks.OwnerOf(id) == player);
        var number = last == 0 ? 1 : last - Backpacks.IdOf(player, 1) + 2;
        return number > Backpacks.PerPlayer ? null : (Backpacks.IdOf(player, number), false);
    }

    /// <summary>Takes the ledger's answer to where the things are and what each holds.</summary>
    /// <param name="reply">The answer; without what each holds it says nothing here.</param>
    /// <param name="askedTurn">The turn it was asked in.</param>
    /// <param name="onItsWay">Whether a booking of a backpack is on its way.</param>
    /// <returns>Whether anything lies otherwise than before.</returns>
    public bool Take(ThingsReply reply, uint askedTurn, Func<int, bool> onItsWay)
    {
        ArgumentNullException.ThrowIfNull(reply);
        ArgumentNullException.ThrowIfNull(onItsWay);
        if (reply.Holdings is not { } holdings)
        {
            return false;
        }

        var ore = holdings.Where(h => h.Asset == LedgerAssets.Ore).ToDictionary(h => h.Account, h => h.Amount);
        var inside = reply.Things.Where(t => LedgerAccount.TryParse(t.Owner, out var account) && account.IsBackpack).ToLookup(t => t.Owner, t => IdOf(t.Asset));
        var changed = false;
        foreach (var (id, owner) in reply.Things.Select(t => (Id: IdOf(t.Asset), Owner: t)).Where(t => Backpacks.Is(t.Id)))
        {
            if (onItsWay(id) || (changedAt.TryGetValue(id, out var at) && at >= askedTurn))
            {
                continue;
            }

            var account = LedgerAccount.Thing(id);
            var now = owner.Owner == LedgerAccount.Ground
                ? new LyingBackpack(id, owner.XCm, owner.ZCm, (int)Math.Min(ore.GetValueOrDefault(account), Ore.MostCarried), [.. inside[account].Order()], owner.Placed)
                : null;
            changed |= Set(id, now);
        }

        return changed;
    }

    /// <summary>A fall is booked: a player's backpack lies there now, the last it has left.</summary>
    /// <param name="left">The backpack; <see cref="LyingBackpack.Placed"/> is worked out here until the ledger says.</param>
    /// <param name="turn">The turn.</param>
    public void Leave(LyingBackpack left, uint turn)
    {
        ArgumentNullException.ThrowIfNull(left);
        changedAt[left.Id] = turn;
        Set(left.Id, left with { Placed = lying.Values.Select(b => b.Placed).DefaultIfEmpty().Max() + 1 });
    }

    /// <summary>Something is taken out, and booked; an empty one is its owner's again.</summary>
    /// <param name="id">The backpack.</param>
    /// <param name="ore">The ore taken.</param>
    /// <param name="things">The things taken.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>What still lies in it; null when it is empty.</returns>
    public LyingBackpack? TakeOut(int id, int ore, IReadOnlyList<int> things, uint turn)
    {
        changedAt[id] = turn;
        if (Of(id) is not { } was)
        {
            return null;
        }

        var now = was with { Ore = Math.Max(0, was.Ore - ore), Things = [.. was.Things.Except(things)] };
        now = now.Ore + now.Things.Count == 0 ? null : now;
        Set(id, now);
        return now;
    }

    private bool Set(int id, LyingBackpack? now)
    {
        if (now is null)
        {
            home.Add(id);
            return lying.Remove(id);
        }

        home.Remove(id);
        var same = lying.TryGetValue(id, out var was) && was with { Things = now.Things } == now && was.Things.SequenceEqual(now.Things);
        lying[id] = same ? was! : now;
        return !same;
    }

    // A thing's id from its name in the ledger; 0 for an order's paper.
    private static int IdOf(string asset) =>
        LedgerAssets.IsThing(asset) && int.TryParse(asset.AsSpan(asset.IndexOf('-', StringComparison.Ordinal) + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : 0;
}
