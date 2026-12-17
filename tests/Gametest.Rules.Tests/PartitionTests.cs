namespace Gametest.Rules.Tests;

public class PartitionTests
{
    private static Partition Split() => Partition.SplitAtX(0, 1, 2);

    [Fact]
    public void TheWestSideIsServerOne()
    {
        var partition = Split();
        Assert.Equal(1, partition.OwnerOf(-1, 0));
        Assert.Equal(2, partition.OwnerOf(0, 0));
    }

    [Fact]
    public void NegativeCoordinatesFloorToTheCellBelow()
    {
        Assert.Equal(new CellKey(-1, 0), CellKey.Of(-1, 0));
        Assert.Equal(new CellKey(-1, -1), CellKey.Of(-Partition.CellSizeCm, -1));
        Assert.Equal(new CellKey(0, 0), CellKey.Of(Partition.CellSizeCm - 1, 0));
        Assert.Equal(new CellKey(1, 0), CellKey.Of(Partition.CellSizeCm, 0));
    }

    [Fact]
    public void StandingOnTheBorderDoesNotFlip()
    {
        var partition = Split();
        Assert.Equal(1, partition.OwnerWithInertia(1, 150, 0));
        Assert.Equal(2, partition.OwnerWithInertia(1, 201, 0));
    }

    [Fact]
    public void CrossingBackNeedsTheBandToo()
    {
        var partition = Split();
        Assert.Equal(2, partition.OwnerWithInertia(2, -150, 0));
        Assert.Equal(1, partition.OwnerWithInertia(2, -201, 0));
    }

    [Fact]
    public void NeighboursAreSeenWithinRange()
    {
        var partition = Split();
        Assert.Contains(2, partition.NeighboursWithin(1, -9_000, 0, Partition.ShadowRangeCm));
        Assert.Empty(partition.NeighboursWithin(1, -11_000, 0, Partition.ShadowRangeCm));
    }

    [Fact]
    public void TheBorderIsOneLineAtXZero()
    {
        var borders = Split().Borders();
        Assert.NotEmpty(borders);
        Assert.All(borders, s =>
        {
            Assert.Equal(0, s.X1Cm);
            Assert.Equal(0, s.X2Cm);
        });
    }

    [Fact]
    public void ServersAreTheOwnersListed() =>
        Assert.Equal(new HashSet<int> { 1, 2 }, Split().Servers);

    [Fact]
    public void AnUnlistedCellBelongsToTheDefault() =>
        Assert.Equal(1, Split().OwnerOf(-50 * Partition.CellSizeCm, 0));
}
