namespace Gametest.Rules;

// The silo's ore in this cell's copy, held to the ledger's. A server that fell may have booked a loss that no save had: then the
// copy of the next one is too high, and what two lift by it would be more than there is, so one of them got nothing.
public sealed partial class Cell
{
    // The turn the ledger last answered a loss or a take here, and whether it answered that a loss was booked before.
    private uint siloOreAt;
    private bool lostBefore;

    // The copy by the ledger's figure of a turn: never more than it, and up to it when this cell took off a loss that was off
    // already. Not while a loss or a take is on its way, nor by an answer from before the last one was settled; and not by
    // none, which is a silo not filled yet, or emptied.
    private void SettleSiloOre(uint askedTurn)
    {
        var onTheWay = oreLosses.Count > 0 || oreTakes.Count > 0 || unbookedLosses is not null || unbookedTakes is not null || takesToBookAgain.Count > 0;
        if (onTheWay || oreInSilo == 0 || askedTurn <= siloOreAt || silo.Done || !(lostBefore || oreInSilo < SiloOre))
        {
            return;
        }

        SiloOre = (int)oreInSilo;
        lostBefore = false;
    }
}
