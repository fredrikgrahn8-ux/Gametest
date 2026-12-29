namespace Gametest.Rules;

// The silo's ore in this cell's copy, held to the ledger's. A server that fell may have booked a loss that no save had: then the
// copy of the next one is too high, and what two lift by it would be more than there is, so one of them got nothing. And once
// the lift is done, what it left lies in the open silo: then the ledger alone says how much that is.
public sealed partial class Cell
{
    // The turn the ledger last answered a loss, a take, a fetch or ore put back here, and whether it answered that a loss was booked before.
    private uint siloOreAt;
    private bool lostBefore;

    // Whether a loss, a take or a fetch of the silo's ore, or ore put back, is on its way to the ledger, or is still to be sent there.
    private bool SiloOreIsOnItsWay =>
        oreLosses.Count > 0 || oreTakes.Count > 0 || fetches.Values.Any(f => f.Goes != OreGoes.Away) || unbookedLosses is not null || unbookedTakes is not null || takesToBookAgain.Count > 0;

    // The copy by the ledger's figure of a turn. Not while any of it is on its way, nor by an answer from before the last
    // one was settled. A shut silo: never more than the figure, and up to it when this cell took off a loss that was off already;
    // and not by none, which is a silo not filled yet, or emptied. A silo whose ore was lifted: the figure, up or down, none too.
    private void SettleSiloOre(uint askedTurn)
    {
        var follows = silo.Done ? TakesOre : oreInSilo > 0 && (lostBefore || oreInSilo < SiloOre);
        if (SiloOreIsOnItsWay || askedTurn <= siloOreAt || !follows)
        {
            return;
        }

        SiloOre = (int)oreInSilo;
        lostBefore = false;
    }
}
