using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

public class ZoneTests
{
    private static readonly State InTown = new(-185_000, 33_000, 0);
    private static readonly State Outside = new(-178_000, 33_000, 0);

    private static byte? ZoneOf(Cell cell, int player, uint turn) =>
        cell.Tick(turn).Single(t => t.PlayerId == player).Message.You!.Zone;

    private static Cell Marked(State shooter, State target)
    {
        var cell = new Cell { Outpost = true };
        cell.Join(1, shooter, "abc");
        cell.Join(2, target, "abc");
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        for (var turn = 1u; turn <= 60; turn++)
        {
            cell.Tick(turn);
        }

        return cell;
    }

    [Fact]
    public void EveryTurnTellsTheZoneOnEitherSideOfTheLine()
    {
        var cell = new Cell { Outpost = true };
        cell.Join(1, new State(-179_000, 33_000, 0), "abc");

        Assert.Equal((byte)Zone.Town, ZoneOf(cell, 1, 1));
        cell.Update(1, new PlayerState(1, new State(-178_999, 33_000, 0)));
        Assert.Equal((byte)Zone.FreeLand, ZoneOf(cell, 1, 2));
        Assert.Equal((byte)Zone.FreeLand, ZoneOf(cell, 1, 3));
        cell.Update(1, new PlayerState(2, new State(-179_000, 33_000, 0)));
        Assert.Equal((byte)Zone.Town, ZoneOf(cell, 1, 4));
    }

    [Fact]
    public void AWorldWithoutTheOutpostHasNoZone()
    {
        var cell = new Cell();
        var welcome = cell.Join(1, InTown, "abc");

        Assert.False(welcome.Outpost);
        Assert.Null(ZoneOf(cell, 1, 1));
        Assert.False(cell.BarredFromShooting(1));
    }

    [Fact]
    public void TheWelcomeSaysThatTheOutpostIsThere() =>
        Assert.True(new Cell { Outpost = true }.Join(1, InTown, "abc").Outpost);

    [Fact]
    public void NoOneInTownShoots()
    {
        var cell = Marked(InTown, Outside);

        Assert.True(cell.BarredFromShooting(1));
        Assert.Null(cell.Fire(1));
        Assert.Equal(100, cell.Tick(61).Single(t => t.PlayerId == 2).Message.You!.Suit);
    }

    [Fact]
    public void NoOneShootsIntoTown()
    {
        var cell = Marked(Outside, InTown);

        Assert.True(cell.BarredFromShooting(1));
        Assert.Null(cell.Fire(1));
    }

    [Fact]
    public void InFreeLandTheShotIsFired()
    {
        var cell = Marked(Outside, new State(-177_000, 33_000, 0));

        Assert.False(cell.BarredFromShooting(1));
        Assert.NotNull(cell.Fire(1));
    }

    [Fact]
    public void AShotFromAnotherCellDoesNotHitAnyoneInTown()
    {
        var cell = new Cell { Outpost = true };
        cell.Join(1, InTown, "abc");
        cell.Tick(10);

        Assert.Empty(cell.SetShadows(2, [new Other(7, Outside, ShotTurn: 10, ShotTarget: 1, ShotDamage: 40)], 10));
    }

    [Fact]
    public void TheBorderMayRunOnAnyCellEdge()
    {
        var partition = Partition.SplitAtX(-150_000, 1, 2);

        Assert.Equal(1, partition.OwnerOf(-150_001, 33_000));
        Assert.Equal(2, partition.OwnerOf(-150_000, 33_000));
        Assert.Equal(1, partition.OwnerOf(Outpost.XCm, Outpost.ZCm));
        Assert.Equal(2, partition.OwnerOf(Silo.XCm, Silo.ZCm));
        Assert.Equal(2, partition.OwnerOf(150_000, -90_000));
        Assert.Contains(partition.Borders(), b => b.X1Cm == -150_000 && b.X2Cm == -150_000);
        Assert.True(partition.ToMap(1, []).IsValid());
    }

    [Theory]
    [InlineData(0, "FREE LAND: no one comes", "free land")]
    [InlineData(1, "TOWN: no shots here", "town")]
    [InlineData(9, "", "")]
    [InlineData(-1, "", "")]
    public void TheZoneHasItsWords(int zone, string line, string name)
    {
        byte? told = zone < 0 ? null : (byte)zone;

        Assert.Equal(line, OutpostText.ZoneLine(told));
        Assert.Equal(name, OutpostText.ZoneName(told));
    }

    [Fact]
    public void ToldRoundTripsWithUnionTagTwentySix()
    {
        var bytes = Codec.Encode(new Told((byte)ToldWhat.NoShotsInTown));

        Assert.Equal(new Told(1), Codec.Decode(bytes));
        Assert.Equal(26, bytes[1]);
        Assert.Equal("no shots in town", OutpostText.Line(new Told(1)));
        Assert.Equal("", OutpostText.Line(new Told(200)));
    }

    [Fact]
    public void OneWhoAsksAgainAndAgainInTownIsToldOnceASecond()
    {
        var cell = Marked(InTown, Outside);

        Assert.True(cell.TellsBarred(1, cell.Turn));
        Assert.False(cell.TellsBarred(1, cell.Turn));
        cell.Tick(69);
        Assert.False(cell.TellsBarred(1, cell.Turn));
        cell.Tick(70);
        Assert.True(cell.TellsBarred(1, cell.Turn));
        Assert.True(cell.TellsBarred(2, cell.Turn));
        Assert.False(cell.TellsBarred(9, cell.Turn));
    }

    // He asks before the turn is run, so the cell's own turn is the one before: a second ago or more when the server has stood still, and
    // none at all when it is new. Counted from that one he would be told again in the very next turn.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheSecondBeginsInTheTurnHeAsksIn(bool isNew)
    {
        var cell = isNew ? new Cell { Outpost = true } : Marked(InTown, Outside);
        if (isNew)
        {
            cell.Join(1, InTown, "abc");
        }

        var asks = cell.Turn + 1_000;
        Assert.True(cell.TellsBarred(1, asks));
        cell.Tick(asks);
        Assert.False(cell.TellsBarred(1, asks + 1));
        cell.Tick(asks + 1);
        Assert.False(cell.TellsBarred(1, asks + 9));
        Assert.True(cell.TellsBarred(1, asks + 10));
    }

    [Theory]
    [InlineData(-1, true, false)]
    [InlineData(0, false, false)]
    [InlineData(0, true, true)]
    [InlineData(1, false, true)]
    public void TheWindowKnowsItselfWhenNoShotIsFired(int zone, bool markedInTown, bool barred)
    {
        byte? own = zone < 0 ? null : (byte)zone;

        Assert.Equal(barred, TownShots.Barred(own, markedInTown ? InTown : Outside));
        Assert.Equal(own == (byte)Zone.Town, TownShots.Barred(own, null));
    }

    [Fact]
    public void ACellKnowsWhetherSomeoneIsOutOfTown()
    {
        var cell = new Cell { Outpost = true };
        cell.Join(1, InTown, "abc");
        Assert.False(cell.SomeoneIsOut);

        cell.Join(2, Outside, "abc");
        Assert.True(cell.SomeoneIsOut);

        var without = new Cell();
        without.Join(1, Outside, "abc");
        Assert.False(without.SomeoneIsOut);
    }
}
