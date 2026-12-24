using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// How many things go with a player from the outpost (Locker.MostAlong), however they come to it: out of the locker, off the
// ground or from another's hand. In town everything it carries counts, but for the bank's cells: they are money, which a
// withdrawal always gives (concept 8.2), and what they weigh is the limit. Outside, what is found there may
// be picked up, whatever is carried, but for a third thing of the player's own locker: that would be the choice undone by a
// second walk.
public sealed partial class Cell
{
    // Why a thing may not go with a player too; null when it may, and always in a world without the outpost.
    private ThingRefusal? TooManyAlong(int playerId, int thingId)
    {
        if (!Outpost || IsMoney(thingId) || !members.TryGetValue(playerId, out var member))
        {
            return null;
        }

        // What it has just given away counts no more, though the ledger has not answered yet.
        var stays = member.Carried.Where(id => !(pending.TryGetValue(id, out var on) && on.Gives && on.Actor == playerId));
        var with = stays.Concat(pending.Where(p => p.Value.Gains && p.Value.Receiver == playerId).Select(p => p.Key)).Concat(OutOfABackpack(playerId).Things).Distinct();
        if (InTown(member.State))
        {
            return with.Count(id => !IsMoney(id)) >= Locker.MostAlong ? ThingRefusal.EnoughAlong : null;
        }

        return Locker.PlayerOf(thingId) == playerId && with.Count(id => Locker.PlayerOf(id) == playerId) >= Locker.MostAlong
            ? ThingRefusal.EnoughAlong
            : null;
    }

    private static bool IsMoney(int thingId) => Bank.RecipeOf(thingId) is not null;
}
