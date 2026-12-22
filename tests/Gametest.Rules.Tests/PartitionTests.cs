using Gametest.Rules.Protocol;
using MessagePack;

namespace Gametest.Rules.Tests;

public class PartitionTests
{
    private static Partition Split() => Partition.SplitAtX(0, 1, 2);

    private static List<KeyValuePair<CellKey, int>> Sorted(Partition partition) =>
        [.. partition.Leaves.OrderBy(p => p.Key.Level).ThenBy(p => p.Key.X).ThenBy(p => p.Key.Z)];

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
        Assert.Equal(new CellKey(0, -1, 0), CellKey.Of(0, -1, 0));
        Assert.Equal(new CellKey(0, -1, -1), CellKey.Of(0, -Partition.CellSizeCm, -1));
        Assert.Equal(new CellKey(0, 0, 0), CellKey.Of(0, Partition.CellSizeCm - 1, 0));
        Assert.Equal(new CellKey(0, 1, 0), CellKey.Of(0, Partition.CellSizeCm, 0));
        Assert.Equal(new CellKey(3, -1, -2), CellKey.Of(3, -1, -25_001));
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
        // Inside the listed block (cells -5..4) the only border is x = 0, joined into one line; the
        // block's east rim against the default area (server 1) is a border too, but far off the ground.
        var borders = Split().Borders();
        Assert.Contains(new BorderSegment(0, -1_000_000, 0, 1_000_000), borders);
        Assert.All(
            borders.Where(s => s.X1Cm != 0 || s.X2Cm != 0),
            s => Assert.True(
                s.X1Cm == 1_000_000 && s.X2Cm == 1_000_000
                || (s.Z1Cm == s.Z2Cm && Math.Abs(s.Z1Cm) == 1_000_000 && s.X1Cm >= 0 && s.X2Cm <= 1_000_000),
                $"{s} is not on x = 0 or on the east block's rim"));
    }

    [Fact]
    public void ServersAreTheOwnersListed() =>
        Assert.Equal(new HashSet<int> { 1, 2 }, Split().Servers);

    [Fact]
    public void AnUnlistedCellBelongsToTheDefault() =>
        Assert.Equal(1, Split().OwnerOf(-50 * Partition.CellSizeCm, 0));

    [Fact]
    public void ReassignGivesEveryCellAndTheDefault()
    {
        var moved = Split().Reassign(2, 1);
        Assert.Equal(1, moved.OwnerOf(150_000, 0));
        Assert.Equal(1, moved.OwnerOf(-150_000, 0));
        Assert.Equal(new HashSet<int> { 1 }, moved.Servers);
    }

    [Fact]
    public void ReassignOfTheDefaultOwner()
    {
        var moved = Split().Reassign(1, 2);
        Assert.Equal(2, moved.DefaultOwner);
        Assert.Equal(2, moved.OwnerOf(-5_000_000, 0));
    }

    [Theory]
    [InlineData(-1_000_000)]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1_000_000)]
    public void TheMapRoundTrips(int xCm)
    {
        var original = Split();
        var map = original.ToMap(7, []);
        var back = Partition.FromMap(map);
        Assert.Equal(7, map.Version);
        Assert.Equal(original.OwnerOf(xCm, 0), back.OwnerOf(xCm, 0));
        Assert.Equal(original.DefaultOwner, back.DefaultOwner);
    }

    [Fact]
    public void CellsOfCountsTheDefault()
    {
        var split = Split();
        Assert.Equal(51, split.CellsOf(1));
        Assert.Equal(50, split.CellsOf(2));
        Assert.Equal(0, split.CellsOf(3));
        Assert.Equal(1, Partition.SingleServer().CellsOf(1));
    }

    [Fact]
    public void KeysNestFromTwoKilometresDownTo250Metres()
    {
        var leaf = new CellKey(3, -1, 0);
        Assert.Equal(25_000, leaf.SizeCm);
        Assert.Equal(200_000, new CellKey(0, 0, 0).SizeCm);
        Assert.Equal(new CellKey(2, -1, 0), leaf.Parent);
        Assert.Equal(new CellKey(0, -1, 0), leaf.Parent.Parent.Parent);
        Assert.Equal(
            [new CellKey(1, -2, 0), new CellKey(1, -1, 0), new CellKey(1, -2, 1), new CellKey(1, -1, 1)],
            new CellKey(0, -1, 0).Children);
        Assert.Throws<InvalidOperationException>(() => new CellKey(0, 0, 0).Parent);
        Assert.Throws<InvalidOperationException>(() => new CellKey(CellKey.DeepestLevel, 0, 0).Children);
    }

    [Fact]
    public void SplitKeepsTheOwnerEverywhere()
    {
        var before = Partition.SplitAtX(0, 1, 2).Move(new CellKey(0, -1, 0), 2);
        var after = before.Split(new CellKey(0, -1, 0));
        Assert.Equal(4, after.Leaves.Keys.Count(k => k.Level == 1));
        Assert.DoesNotContain(new CellKey(0, -1, 0), after.Leaves.Keys);
        for (var i = 0; i < 10; i++)
        {
            for (var j = 0; j < 10; j++)
            {
                var x = -200_000 + 10_000 + (i * 20_000);
                var z = 10_000 + (j * 20_000);
                Assert.Equal(2, after.OwnerOf(x, z));
                Assert.Equal(before.OwnerOf(x, z), after.OwnerOf(x, z));
            }
        }
    }

    [Fact]
    public void SplitAndMergeRoundTrip()
    {
        var original = Split();
        var cell = new CellKey(0, 2, -3);
        var split = original.Split(cell).Split(new CellKey(1, 5, -6));
        Assert.Equal(original.Leaves.Count + 6, split.Leaves.Count);
        Assert.Throws<InvalidOperationException>(() => split.Merge(cell));
        var back = split.Merge(new CellKey(1, 5, -6)).Merge(cell);
        Assert.Equal(Sorted(original), Sorted(back));
        Assert.Throws<InvalidOperationException>(() => split.Split(cell));
        Assert.Throws<InvalidOperationException>(
            () => split.Split(new CellKey(1, 5, -6)).Split(new CellKey(2, 10, -12)).Split(new CellKey(3, 20, -24)));
    }

    [Fact]
    public void MergeRefusesMixedOwners()
    {
        var split = Split().Split(new CellKey(0, -1, 0)).Move(new CellKey(1, -2, 0), 2);
        Assert.Throws<InvalidOperationException>(() => split.Merge(new CellKey(0, -1, 0)));
        Assert.Equal(2, split.OwnerOf(-150_000, 50_000));
        Assert.Equal(1, split.OwnerOf(-50_000, 50_000));
    }

    [Fact]
    public void MoveOfA250mLeaf()
    {
        var partition = Split()
            .Split(new CellKey(0, -1, 0))
            .Split(new CellKey(1, -1, 0))
            .Split(new CellKey(2, -1, 0))
            .Move(new CellKey(3, -1, 0), 2);

        Assert.Equal(2, partition.OwnerOf(-100, 100));
        Assert.Equal(1, partition.OwnerOf(-30_000, 100));
        var borders = partition.Borders();
        Assert.Contains(new BorderSegment(-25_000, 0, -25_000, 25_000), borders);
        Assert.Contains(new BorderSegment(-25_000, 25_000, 0, 25_000), borders);
        Assert.DoesNotContain(borders, s => s.X1Cm == 0 && s.X2Cm == 0 && s.Z1Cm < 25_000 && s.Z2Cm > 0);
        Assert.Contains(new BorderSegment(0, 25_000, 0, 1_000_000), borders);
        Assert.Contains(new BorderSegment(0, -1_000_000, 0, 0), borders);
    }

    [Fact]
    public void MixedLevelsMeetCorrectly()
    {
        // A 250 m leaf of server 1 east of the origin, beside server 1's 2 km cell to the west and server 2's
        // 2 km cell to the south; a 250 m leaf of server 2 west of the origin and south of it, beside server 1's 2 km cells.
        var partition = Split()
            .Split(new CellKey(0, 0, 0)).Split(new CellKey(1, 0, 0)).Split(new CellKey(2, 0, 0))
            .Move(new CellKey(3, 0, 0), 1)
            .Split(new CellKey(0, -1, -1)).Split(new CellKey(1, -1, -1)).Split(new CellKey(2, -1, -1))
            .Move(new CellKey(3, -1, -1), 2);

        Assert.Equal(1, partition.OwnerOf(-1, 100));
        Assert.Equal(1, partition.OwnerOf(100, 100));
        Assert.Equal(1, partition.OwnerOf(24_999, 24_999));
        Assert.Equal(2, partition.OwnerOf(25_000, 100));
        Assert.Equal(2, partition.OwnerOf(100, 25_000));
        Assert.Equal(2, partition.OwnerOf(100, -1));
        Assert.Equal(2, partition.OwnerOf(-100, -100));
        Assert.Equal(1, partition.OwnerOf(-25_001, -100));
        Assert.Equal(1, partition.OwnerOf(-100, -25_001));
        Assert.Equal(1, partition.OwnerOf(-100, 0));

        Assert.Equal(new HashSet<int> { 2 }, partition.NeighboursWithin(1, 20_000, 10_000, 10_000));
        Assert.Empty(partition.NeighboursWithin(1, 12_000, 12_000, 4_000));
        Assert.Equal(new HashSet<int> { 1 }, partition.NeighboursWithin(2, -10_000, -10_000, 20_000));
        Assert.Empty(partition.NeighboursWithin(2, -12_000, -12_000, 4_000));

        var borders = partition.Borders();
        Assert.Contains(new BorderSegment(25_000, 0, 25_000, 25_000), borders);
        Assert.Contains(new BorderSegment(0, 25_000, 25_000, 25_000), borders);
        Assert.Contains(new BorderSegment(-25_000, -25_000, -25_000, 0), borders);
        Assert.Contains(new BorderSegment(-25_000, -25_000, 0, -25_000), borders);
        Assert.Contains(new BorderSegment(-25_000, 0, 25_000, 0), borders);

        Assert.True(partition.IsContiguous(1));
        Assert.True(partition.IsContiguous(2));
    }

    [Fact]
    public void EdgeLeavesAreOnlyThoseTouchingTheNeighbour()
    {
        var plain = Split();
        Assert.Equal([.. Enumerable.Range(-5, 10).Select(z => new CellKey(0, -1, z))], plain.EdgeLeaves(1, 2));

        var split = plain.Split(new CellKey(0, -1, 0));
        var edge = split.EdgeLeaves(1, 2);
        Assert.Contains(new CellKey(1, -1, 0), edge);
        Assert.Contains(new CellKey(1, -1, 1), edge);
        Assert.DoesNotContain(new CellKey(1, -2, 0), edge);
        Assert.DoesNotContain(new CellKey(1, -2, 1), edge);
        Assert.Equal(10 + 1, edge.Count);

        // The default area counts: the east block's rim touches server 1 there.
        var east = split.EdgeLeaves(2, 1);
        Assert.Contains(new CellKey(0, 4, 0), east);
        Assert.Contains(new CellKey(0, 0, 0), east);
        Assert.DoesNotContain(new CellKey(0, 2, 0), east);
        Assert.Empty(split.EdgeLeaves(1, 3));
    }

    [Fact]
    public void IsContiguousFindsAnIsland()
    {
        var plain = Split();
        Assert.True(plain.IsContiguous(1));
        Assert.True(plain.IsContiguous(2));

        var islandOfTheDefault = plain.Move(new CellKey(0, 2, 0), 1);
        Assert.False(islandOfTheDefault.IsContiguous(1));
        Assert.True(islandOfTheDefault.IsContiguous(2));

        var islandOfTwo = plain.Split(new CellKey(0, -3, 0)).Move(new CellKey(1, -5, 1), 2);
        Assert.False(islandOfTwo.IsContiguous(2));
        Assert.True(islandOfTwo.IsContiguous(1));

        // Two far-apart leaves of the default owner are joined through its unbounded area.
        var throughTheDefault = new Partition(new Dictionary<CellKey, int> { [new(0, 0, 0)] = 1, [new(0, 3, 0)] = 1 }, 1);
        Assert.True(throughTheDefault.IsContiguous(1));
    }

    [Fact]
    public void OverlappingLeavesAreRefused()
    {
        Assert.Throws<ArgumentException>(
            () => new Partition(new Dictionary<CellKey, int> { [new(0, 0, 0)] = 1, [new(2, 1, 1)] = 2 }, 1));
        Assert.Throws<ArgumentException>(
            () => new Partition(new Dictionary<CellKey, int> { [new(4, 0, 0)] = 1 }, 1));
        Assert.Throws<ArgumentException>(
            () => new Partition(new Dictionary<CellKey, int> { [new(-1, 0, 0)] = 1 }, 1));
    }

    [Fact]
    public void TheMapCarriesTheLevel()
    {
        var original = Split().Split(new CellKey(0, -1, 0)).Split(new CellKey(1, -1, 0)).Move(new CellKey(2, -1, 0), 2);
        var map = original.ToMap(3, []);
        Assert.Contains(new CellOwner(-1, 0, 2, 2), map.Cells);
        var back = Partition.FromMap(Codec.DecodeInternal<PartitionMap>(Codec.EncodeInternal(map)));
        Assert.Equal(Sorted(original), Sorted(back));
        Assert.Equal(2, back.OwnerOf(-100, 100));

        var old = Codec.DecodeInternal<CellOwner>(MessagePackSerializer.Serialize(new object[] { -1, 0, 1 }));
        Assert.Equal(new CellOwner(-1, 0, 1), old);
        Assert.Equal(0, old.Level);
        Assert.False(new CellOwner(0, 0, 1, 4).IsValid());
    }

    [Fact]
    public void LoadsCountEveryOwnLeafAndTheLeavesWhereOwnPlayersStand()
    {
        var partition = Split().Split(new CellKey(0, -1, 0));
        (int XCm, int ZCm)[] players =
        [
            (-100, 100), (-200, 300), // the 1 km leaf (1, -1, 0)
            (-300_000, 0), // the 2 km leaf (0, -2, 0)
            (100, 0), // still here in the inertia band, in server 2's leaf (0, 0, 0)
            (5_000_000, 0), // the default area: in no leaf
        ];

        var loads = partition.LoadsOf(1, players);

        Assert.Equal(54, loads.Count); // 49 whole leaves and 4 quarters of server 1, and server 2's leaf
        Assert.Equal(loads.Count, loads.Select(l => (l.Level, l.X, l.Z)).Distinct().Count());
        Assert.Contains(new CellLoad(1, -1, 0, 2), loads);
        Assert.Contains(new CellLoad(1, -2, 1, 0), loads);
        Assert.Contains(new CellLoad(0, -2, 0, 1), loads);
        Assert.Contains(new CellLoad(0, 0, 0, 1), loads);
        Assert.Equal(4, loads.Sum(l => l.Players));
        Assert.DoesNotContain(loads, l => l is { Level: 0, X: 1 });
    }

    [Fact]
    public void LeafOfAPointInALeafIsThatLeafAndNullOnASingleServer()
    {
        Assert.Equal(new CellKey(0, -1, 0), Split().LeafOf(-15_000, 0));
        Assert.Equal(new CellKey(0, 0, 0), Split().LeafOf(0, 0));
        Assert.Null(Partition.SingleServer().LeafOf(-15_000, 0));
    }
}
