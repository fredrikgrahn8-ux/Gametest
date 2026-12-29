using Gametest.Logic;
using Gametest.Rules;
using Gametest.Rules.Fights;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Rules.Tests.Fights;

namespace Gametest.Services.Tests;

/// <summary>That the cell server hands on whom a mark names (<see cref="OneCellServer"/>).</summary>
public class CellHostMarkTests
{
    // Player 2 stands nearer than player 3.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AMarkIsForTheOneItNamesAndWithoutANameForTheNearest(bool fight)
    {
        var cell = new Cell { Fight = fight ? new(FightFile.Parse(OurFight.Json), 20_261_229, OurFight.Json) : null };
        cell.Join(1, new State(0, 0, 0), "abc", 1);
        cell.Join(2, new State(500, 0, 0), "abc", 2);
        cell.Join(3, new State(0, 2_000, 0), "abc", 3);
        await using var server = new OneCellServer(new MemorySaveStore(), new MemoryLedgerStore(), keepsWorld: false, cell: cell);

        server.Send(new Mark());
        server.Send(new Mark(3));

        await server.UntilAsync(() => server.Log.Contains("1 marked 3"));
        Assert.Equal(["1 marked 2", "1 marked 3"], server.Log.Where(l => l.Contains(" marked ", StringComparison.Ordinal)));

        // As Esc sends it, and Tab after it.
        server.Send(new ClearMark());
        server.Send(new Mark());
        await server.UntilAsync(() => server.Log.Count(l => l == "1 marked 2") == 2);
        Assert.Contains("1 cleared its mark", server.Log);
    }
}
