using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class CellLeaversTests
{
    // Three servers at the corner (0, 0): west 1, south-east 2, north-east 3. This cell is server 3's.
    private static readonly Partition Corner = Partition.CornerAt(0, 0, 1, 2, 3);

    // In server 1's cells, well past the inertia band.
    private static readonly State InServerOne = new(-5000, 2000, 0);

    private static Cell OnePlayerInServerOnesCells()
    {
        var cell = new Cell();
        cell.Join(29, InServerOne, "abc");
        return cell;
    }

    [Fact]
    public void APlayerInALiveNeighboursCellsLeavesForIt()
    {
        var cell = OnePlayerInServerOnesCells();
        cell.SetShadows(1, [], 100);

        Assert.Equal([(29, 1)], cell.Leavers(Corner, 3, 100));
        Assert.Equal([(29, 1)], cell.Leavers(Corner, 3, 100 + Cell.SilentAfterTurns));
    }

    [Fact]
    public void APlayerIsNotHandedToANeighbourThatHasGoneSilent()
    {
        // Server 1 was frozen at turn 100: its shadows stopped. A hand-over sent now would wait in its inbox until it
        // is replaced, and the player would be owned by no one; nobody would take it up after the replacement either,
        // since the gateway still routes it here. It stays here until server 1 is heard again or its cells move.
        var cell = OnePlayerInServerOnesCells();
        cell.SetShadows(1, [], 100);

        Assert.Empty(cell.Leavers(Corner, 3, 101 + Cell.SilentAfterTurns));
        Assert.Equal([(29, InServerOne)], cell.Members);
    }

    [Fact]
    public void APlayerIsNotHandedToANeighbourNeverHeard()
    {
        var cell = OnePlayerInServerOnesCells();
        cell.SetShadows(2, [], 100);

        Assert.Empty(cell.Leavers(Corner, 3, 100));
    }

    [Fact]
    public void APlayerLeavesOnceTheSilentNeighbourIsHeardAgain()
    {
        var cell = OnePlayerInServerOnesCells();
        cell.SetShadows(1, [], 100);
        cell.SetShadows(1, [], 140);

        Assert.Equal([(29, 1)], cell.Leavers(Corner, 3, 141));
    }

    [Fact]
    public void APlayerInItsOwnServersCellsDoesNotLeave()
    {
        var cell = new Cell();
        cell.Join(5, new State(2000, 2000, 0), "abc");
        cell.SetShadows(1, [], 100);

        Assert.Empty(cell.Leavers(Corner, 3, 100));
    }

    [Fact]
    public void APlayerKeptFromASilentNeighbourIsSaidAsKeptBack()
    {
        var cell = OnePlayerInServerOnesCells();
        cell.SetShadows(1, [], 100);

        Assert.Empty(cell.KeptBack(Corner, 3, 100));
        Assert.Equal([(29, 1)], cell.KeptBack(Corner, 3, 101 + Cell.SilentAfterTurns));
    }

    [Fact]
    public void AReplacedNeighbourIsNotHeard()
    {
        var cell = OnePlayerInServerOnesCells();
        cell.SetShadows(1, [], 100);

        cell.DropShadowsOf(1);

        Assert.False(cell.Hears(1, 100));
        Assert.Empty(cell.Leavers(Corner, 3, 100));
    }

    [Fact]
    public void AKeptPlayerStaysWhenTheSilentServersCellsComeHere()
    {
        // Server 1 is replaced and its cells go to this server, 3: the kept player now stands in its own cells.
        var cell = OnePlayerInServerOnesCells();
        cell.SetShadows(1, [], 100);
        cell.SetShadows(2, [], 140);
        Assert.Empty(cell.Leavers(Corner, 3, 140));

        cell.DropShadowsOf(1);
        var afterReplacement = Corner.Reassign(1, 3);

        Assert.Empty(cell.Leavers(afterReplacement, 3, 141));
        Assert.Empty(cell.KeptBack(afterReplacement, 3, 141));
        Assert.Equal([(29, InServerOne)], cell.Members);
    }

    [Fact]
    public void AKeptPlayerLeavesForTheServerTheSilentServersCellsGoTo()
    {
        // Server 1 is replaced and its cells go to server 2, which is heard: the kept player is handed to 2.
        var cell = OnePlayerInServerOnesCells();
        cell.SetShadows(1, [], 100);
        cell.SetShadows(2, [], 140);
        Assert.Empty(cell.Leavers(Corner, 3, 140));

        cell.DropShadowsOf(1);
        var afterReplacement = Corner.Reassign(1, 2);

        Assert.Equal([(29, 2)], cell.Leavers(afterReplacement, 3, 141));
    }
}
