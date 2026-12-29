using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// Emptying a backpack that lies where its owner fell (design of 24 December 2026): anybody who stands at it, its owner or not,
// takes as much as fits, and the rest stays. Nothing is carried before the ledger has booked it, and it books one of two who
// press at the same moment, on whichever cell servers they are.
public sealed partial class Cell
{
    // The emptyings on their way to the ledger, by key.
    private readonly Dictionary<string, Emptying> emptyings = [];

    // What is to be told of emptyings and fetches that the ledger has answered, and of which backpack or silo.
    private readonly List<(int PlayerId, Emptied Message, int From)> emptied = [];

    /// <summary>
    /// A member asks to take what it can carry out of a backpack: the things first, in the order of their ids, each that
    /// fits (<see cref="Backpack"/>) and that may go along (<see cref="Locker.MostAlong"/>), and then as much of the ore as there is
    /// room for. Returns the booking to send, on its way until <see cref="SettleDistress"/>, or what to tell instead, in this
    /// order: no such backpack within <see cref="PickUpReachCm"/>; something of the member's or of the backpack's on its way,
    /// or one who joined and of whose holdings the ledger has yet to speak;
    /// no room for any of it, or enough along already (<see cref="EmptiedStays"/>). Nothing for a player that is not a member, one that is down, and a world without the signal.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="backpack">The backpack, by its thing's id.</param>
    /// <param name="by">This cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking or the answer; neither when the press is ignored.</returns>
    public (BookRequest? Booking, Emptied? Told) TryEmpty(int playerId, int backpack, BookedBy by, uint turn)
    {
        if (!HasDistress || !ActsAtOutpost(playerId, out var member))
        {
            return default;
        }

        if (backpacks.Of(backpack) is not { } lying || !ReachesBackpack(member, lying))
        {
            return (null, new((byte)EmptiedWhat.NotHere));
        }

        if (member.IsUnheard || IsBooking(playerId) || emptyings.Values.Any(e => e.Backpack == backpack))
        {
            return (null, new((byte)EmptiedWhat.OneAtATime));
        }

        var (things, ore, stays) = WhatFits(playerId, member, lying);
        if (things.Count == 0 && ore == 0)
        {
            var what = stays == EmptiedStays.Along ? EmptiedWhat.EnoughAlong : EmptiedWhat.NoRoom;
            return (null, new((byte)what, OreLeft: lying.Ore, ThingsLeft: lying.Things.Count, Stays: (byte)stays));
        }

        var booking = BackpackBookings.Take(backpack, lying.Ore, lying.Things, playerId, ore, things, by, turn);
        emptyings[booking.Key] = new(playerId, backpack, ore, things, stays);
        return (booking, null);
    }

    /// <summary>
    /// Forgets an emptying, a fetch (<see cref="TryFetchOre"/>) or ore put back (<see cref="TryBesideOre"/>) or thrown away (<see cref="TryThrowOreAway"/>) that never went to the ledger, as if it had not been asked for:
    /// no answer to it will come.
    /// </summary>
    /// <param name="key">The booking's key.</param>
    public void TakeBack(string key)
    {
        emptyings.Remove(key);
        fetches.Remove(key);
    }

    /// <summary>
    /// What came of the emptyings, and of the fetches from the silo (<see cref="TryFetchOre"/>), that the ledger has answered
    /// since the last call, each to who pressed.
    /// </summary>
    /// <returns>Each presser, its answer, and the backpack or the silo it is about, by its thing's id; 0 for ore that was to be thrown away and was not.</returns>
    public IReadOnlyList<(int PlayerId, Emptied Message, int From)> EmptiedToTell()
    {
        var told = emptied.ToArray();
        emptied.Clear();
        return told;
    }

    private static bool ReachesBackpack(Member member, LyingBackpack lying) => DistanceCm(member.State, lying.XCm, lying.ZCm) <= PickUpReachCm;

    // What a member with nothing on its way takes out of a backpack, and why the rest stays.
    private (IReadOnlyList<int> Things, int Ore, EmptiedStays Stays) WhatFits(int playerId, Member member, LyingBackpack lying)
    {
        List<Packed> packed = [.. InBackpack(member).Where(recipes.ContainsKey).Select(id => Packed.Of(recipes[id]))];
        var along = member.Carried.Count(id => CountsAlong(playerId, member, id));
        List<int> things = [];
        var stays = EmptiedStays.None;
        foreach (var id in lying.Things.Where(Knows))
        {
            var thing = Packed.Of(recipes[id]);
            var counts = CountsAlong(playerId, member, id);
            if (counts && along >= Locker.MostAlong)
            {
                stays |= EmptiedStays.Along;
                continue;
            }

            if (Backpack.Fits(packed, thing, member.Ore) != BackpackFit.Fits)
            {
                stays |= EmptiedStays.Room;
                continue;
            }

            packed.Add(thing);
            things.Add(id);
            along += counts ? 1 : 0;
        }

        var ore = Math.Min(lying.Ore, Backpack.RoomForOre(packed, member.Ore));
        return (things, ore, ore < lying.Ore ? stays | EmptiedStays.Room : stays);
    }

    // What a player's emptying takes out of a backpack, or its fetch out of the silo, while it is on its way to the ledger: it
    // has its room, and its place among the few that go along, already. There is one at a time. Ore that goes the other way is in
    // its bag until it is booked.
    private (IEnumerable<int> Things, int Ore) OutOfABackpack(int playerId) =>
        emptyings.Values.FirstOrDefault(e => e.PlayerId == playerId) is { } on ? (on.Things, on.Ore)
        : ([], fetches.Values.FirstOrDefault(f => f.PlayerId == playerId && f.Goes == OreGoes.FromSilo)?.Ore ?? 0);

    // Whether a thing is one of the few that go along with a player (Cell.Along.cs).
    private bool CountsAlong(int playerId, Member member, int thingId) =>
        InTown(member.State) ? !IsMoney(thingId) : Locker.PlayerOf(thingId) == playerId;

    // The ledger's answer to an emptying.
    private void SettleEmptying(Emptying emptying, bool isBooked, uint turn)
    {
        if (!isBooked)
        {
            emptied.Add((emptying.PlayerId, new((byte)EmptiedWhat.SomebodyWasFirst), emptying.Backpack));
            return;
        }

        var left = backpacks.TakeOut(emptying.Backpack, emptying.Ore, emptying.Things, turn);
        groundChanged = true;
        foreach (var thing in emptying.Things)
        {
            changedAt[thing] = turn;
        }

        emptied.Add((emptying.PlayerId, new((byte)EmptiedWhat.Took, emptying.Ore, emptying.Things.Count, left?.Ore ?? 0, left?.Things.Count ?? 0, left is null ? (byte)0 : (byte)emptying.Stays), emptying.Backpack));
        if (members.TryGetValue(emptying.PlayerId, out var member))
        {
            member.Carried.AddRange(emptying.Things.Except(member.Carried));
            member.Ore += emptying.Ore;
            member.HoldingsAt = turn;
        }
    }

    // An emptying on its way: who takes what out of which backpack, and why the rest stays.
    private sealed record Emptying(int PlayerId, int Backpack, int Ore, IReadOnlyList<int> Things, EmptiedStays Stays);
}
