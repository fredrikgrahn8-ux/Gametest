namespace Gametest.Rules;

// The silo's ore in this cell's copy, held to the ledger's. A server that fell may have booked a loss that no save had: then the
// copy of the next one is too high, and what two lift by it would be more than there is, so one of them got nothing. And once
// the lift is done, what it left lies in the open silo: then the ledger alone says how much that is.
public sealed partial class Cell
{
    // The turn the ledger last answered a loss or a take here, and whether it answered that a loss was booked before.
    private uint siloOreAt;
    private bool lostBefore;

    // The copy by the ledger's figure of a turn. Not while a loss or a take is on its way, nor by an answer from before the last
    // one was settled. A shut silo: never more than the figure, and up to it when this cell took off a loss that was off already;
    // and not by none, which is a silo not filled yet, or emptied. A silo whose ore was lifted: the figure, up or down, none too.
    private void SettleSiloOre(uint askedTurn)
    {
        var onTheWay = oreLosses.Count > 0 || oreTakes.Count > 0 || unbookedLosses is not null || unbookedTakes is not null || takesToBookAgain.Count > 0;
        var follows = silo.Done ? TakesOre : oreInSilo > 0 && (lostBefore || oreInSilo < SiloOre);
        if (onTheWay || askedTurn <= siloOreAt || !follows)
        {
            return;
        }

        SiloOre = (int)oreInSilo;
        lostBefore = false;
    }
}
