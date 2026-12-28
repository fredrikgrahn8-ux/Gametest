using Gametest.Logic;
using Gametest.Rules;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;

namespace Gametest.Services.Tests;

/// <summary>That the cell server hands on whom a mark names (<see cref="OneCellServer"/>).</summary>
public class CellHostMarkTests
{
    // Player 2 stands nearer than player 3.
    [Fact]
    public async Task AMarkIsForTheOneItNamesAndWithoutANameForTheNearest()
    {
        var cell = new Cell();
        cell.Join(1, new State(0, 0, 0), "abc", 1);
        cell.Join(2, new State(500, 0, 0), "abc", 2);
        cell.Join(3, new State(0, 2_000, 0), "abc", 3);
        await using var server = new OneCellServer(new MemorySaveStore(), new MemoryLedgerStore(), keepsWorld: false, cell: cell);

        server.Send(new Mark());
        server.Send(new Mark(3));

        await server.UntilAsync(() => server.Log.Contains("1 marked 3"));
        Assert.Equal(["1 marked 2", "1 marked 3"], server.Log.Where(l => l.Contains(" marked ", StringComparison.Ordinal)));
    }
}
