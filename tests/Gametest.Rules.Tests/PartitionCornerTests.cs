namespace Gametest.Rules.Tests;

public class PartitionCornerTests
{
    private static Partition Corner() => Partition.CornerAt(0, 0, 1, 2, 3);

    [Theory]
    [InlineData(-100_000, -100_000, 1)]
    [InlineData(-100_000, 100_000, 1)]
    [InlineData(100_000, -100_000, 2)]
    [InlineData(100_000, 100_000, 3)]
    public void CornerAtOwnsEachQuadrant(int x, int z, int owner)
    {
        Assert.Equal(owner, Corner().OwnerOf(x, z));
    }

    [Fact]
    public void CornerPointHasOneOwner()
    {
        var partition = Corner();

        // A cell edge belongs to the cell on its higher side (floor division), so the corner point is northEast's.
        Assert.Equal(3, partition.OwnerOf(0, 0));
        Assert.Equal(3, partition.OwnerOf(0, 0));
        Assert.Equal(2, partition.OwnerOf(0, -1));
        Assert.Equal(1, partition.OwnerOf(-1, 0));
        Assert.Equal(1, partition.OwnerOf(-1, -1));
    }

    [Fact]
    public void CornerServersAreAllThree()
    {
        Assert.Equal(new HashSet<int> { 1, 2, 3 }, Corner().Servers);
    }

    [Fact]
    public void CornerBordersMeetAtThePoint()
    {
        var borders = Corner().Borders();

        Assert.Contains(borders, b => b.X1Cm == 0 && b.X2Cm == 0);
        Assert.Contains(borders, b => b.Z1Cm == 0 && b.Z2Cm == 0 && b.X1Cm == 0 && b.X2Cm > 0);
        Assert.DoesNotContain(borders, b => b.Z1Cm == 0 && b.Z2Cm == 0 && b.X1Cm < 0);
        Assert.DoesNotContain(borders, b => b.Z1Cm == 0 && b.Z2Cm == 0 && b.X2Cm <= 0);
    }

    [Theory]
    [InlineData(1, -100, -100, 2, 3)]
    [InlineData(2, 100, -100, 1, 3)]
    [InlineData(3, 100, 100, 1, 2)]
    public void NearTheCornerBothOthersAreNeighbours(int owner, int x, int z, int first, int second)
    {
        var partition = Corner();

        Assert.Equal(owner, partition.OwnerOf(x, z));
        Assert.Equal(new HashSet<int> { first, second }, partition.NeighboursWithin(owner, x, z, Partition.ShadowRangeCm));
    }

    [Theory]
    [InlineData(1, -100, -100)]
    [InlineData(2, 100, -100)]
    [InlineData(3, 100, 100)]
    public void FarFromTheCornerNoOneIsANeighbour(int owner, int x, int z)
    {
        var far = Partition.ShadowRangeCm * 5;

        Assert.Empty(Corner().NeighboursWithin(owner, x * far / 100, z * far / 100, Partition.ShadowRangeCm));
    }

    [Theory]
    [InlineData(1, 50, 50)]
    [InlineData(1, 50, -50)]
    [InlineData(1, 0, 0)]
    [InlineData(2, -50, -50)]
    [InlineData(2, 50, 50)]
    [InlineData(2, 0, 0)]
    [InlineData(3, -50, 50)]
    [InlineData(3, 50, -50)]
    public void InertiaHoldsAtTheCorner(int current, int x, int z)
    {
        var partition = Corner();

        // Within InertiaCm of either line, a point another server owns does not take the player from the current one.
        Assert.NotEqual(current, partition.OwnerOf(x, z));
        Assert.Equal(current, partition.OwnerWithInertia(current, x, z));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void InertiaLetsGoOnceClearOfBothLines(int owner)
    {
        var partition = Corner();
        var (x, z) = owner switch
        {
            1 => (-100_000, 100_000),
            2 => (100_000, -100_000),
            _ => (100_000, 100_000),
        };

        foreach (var current in new[] { 1, 2, 3 })
        {
            Assert.Equal(owner, partition.OwnerWithInertia(current, x, z));
        }
    }

    [Fact]
    public void InertiaDoesNotFlapBetweenThreeOwnersAlongAWalkRoundTheCorner()
    {
        var partition = Corner();
        var current = 1;
        var changes = 0;
        // One full lap round the corner at 3 m, in steps of about half a centimetre: west, then south-east, then north-east, then west again.
        for (var step = 0; step < 3600; step++)
        {
            var angle = Math.PI + (step * Math.PI * 2 / 3600);
            var x = (int)Math.Round(300 * Math.Cos(angle));
            var z = (int)Math.Round(300 * Math.Sin(angle));
            var next = partition.OwnerWithInertia(current, x, z);
            if (next != current)
            {
                changes++;
                current = next;
            }
        }

        Assert.True(changes <= 3, $"The owner changed {changes} times on one lap.");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void EachCornerServerIsContiguous(int server)
    {
        Assert.True(Corner().IsContiguous(server));
    }

    [Theory]
    [InlineData(100_000, 0)]
    [InlineData(0, 100_000)]
    [InlineData(-1, 0)]
    public void CornerOffACellEdgeIsRefused(int x, int z)
    {
        Assert.Throws<InvalidDataException>(() => Partition.CornerAt(x, z, 1, 2, 3));
    }

    [Theory]
    [InlineData(1, 1, 3)]
    [InlineData(1, 2, 2)]
    [InlineData(1, 2, 1)]
    [InlineData(0, 2, 3)]
    [InlineData(1, -2, 3)]
    public void CornerWithARepeatedOrNonPositiveServerIsRefused(int west, int southEast, int northEast)
    {
        Assert.Throws<InvalidDataException>(() => Partition.CornerAt(0, 0, west, southEast, northEast));
    }

    [Fact]
    public void CornerAwayFromTheOriginMovesBothLines()
    {
        var partition = Partition.CornerAt(Partition.CellSizeCm, -Partition.CellSizeCm, 4, 5, 6);

        Assert.Equal(4, partition.OwnerOf(Partition.CellSizeCm - 1, 0));
        Assert.Equal(5, partition.OwnerOf(Partition.CellSizeCm, -Partition.CellSizeCm - 1));
        Assert.Equal(6, partition.OwnerOf(Partition.CellSizeCm, -Partition.CellSizeCm));
        Assert.Equal(4, partition.DefaultOwner);
    }

    [Theory]
    [InlineData(1, 100_000, 50, 3)]
    [InlineData(1, 100_000, -50, 2)]
    [InlineData(2, 100_000, 500, 3)]
    [InlineData(3, 100_000, -500, 2)]
    [InlineData(2, -100_000, -50, 1)]
    public void InertiaDoesNotHoldFarFromTheCurrentOwnersGroundAlongTheOtherLine(int current, int x, int z, int owner)
    {
        Assert.Equal(owner, Corner().OwnerWithInertia(current, x, z));
    }

    [Fact]
    public void TwoServerInertiaIsUnchanged()
    {
        var partition = Partition.SplitAtX(0, 1, 2);

        Assert.Equal(1, partition.OwnerWithInertia(1, 150, 0));
        Assert.Equal(2, partition.OwnerWithInertia(1, 201, 0));
        Assert.Equal(2, partition.OwnerWithInertia(2, -150, 0));
        Assert.Equal(1, partition.OwnerWithInertia(2, -201, 0));
        Assert.Equal(1, partition.OwnerWithInertia(1, 150, 100_000));
    }
}
