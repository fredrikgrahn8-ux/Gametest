namespace Gametest.Rules;

// One who joins has nothing here until the ledger has said what it holds, up to two seconds later: no ore, and no things. A bag
// filled in that time could end above its limits, so what would fill it waits: a fetch from the silo, an emptying, a pick-up, a
// thing out of the locker, a thing out of the silo and one that is given.
// Whoever came from another cell server, or was taken up after one fell, brought along what it has. Nobody waits for good: each of
// them needs a thing on the ground or in the silo, the outpost or ore to take, and where one of those is the ledger is asked
// (AsksThings).
public sealed partial class Cell
{
    // The ledger has answered what was asked in a turn. An answer from before a member came does not count, nor one that its
    // holdings did not follow, since something of the member's was on its way: the next does.
    private void HearOfThoseWhoJoined(uint askedTurn)
    {
        foreach (var (playerId, member) in members)
        {
            member.IsUnheard &= askedTurn < member.LedgerFrom || HoldingsAreOwn(playerId, member, askedTurn);
        }
    }

    // Whether a member's holdings are kept as this cell has them, and not as an answer asked in a turn says: a change of them is
    // on its way, or was made here in or after that turn.
    private bool HoldingsAreOwn(int playerId, Member member, uint askedTurn) =>
        HoldingsOnTheirWay(playerId) || deals.Values.Any(d => d.Paid == playerId) || member.HoldingsAt >= askedTurn;

    private sealed partial class Member
    {
        /// <summary>Whether it joined here and the ledger has not yet said what it holds.</summary>
        public bool IsUnheard { get; set; }
    }
}
