using Gametest.Rules.Protocol;
using MessagePack;

namespace Gametest.Rules;

/// <summary>
/// A cell of the quadtree: level 0 is 2 km, 1 is 1 km, 2 is 500 m and 3 is 250 m. X and Z count cells of that
/// level from the origin, with floor division.
/// </summary>
public readonly record struct CellKey(int Level, int X, int Z)
{
    public const int DeepestLevel = 3;

    /// <summary>The edge of a cell of this level.</summary>
    public int SizeCm => Partition.CellSizeCm >> Level;

    /// <summary>The cell of four that holds this one.</summary>
    public CellKey Parent => Level > 0
        ? new(Level - 1, X >> 1, Z >> 1)
        : throw new InvalidOperationException($"{this} is a cell of 2 km and has no parent.");

    /// <summary>The four cells this one splits into, in a fixed order: (2x, 2z), (2x + 1, 2z), (2x, 2z + 1), (2x + 1, 2z + 1).</summary>
    public IReadOnlyList<CellKey> Children => Level < DeepestLevel
        ?
        [
            new(Level + 1, 2 * X, 2 * Z),
            new(Level + 1, (2 * X) + 1, 2 * Z),
            new(Level + 1, 2 * X, (2 * Z) + 1),
            new(Level + 1, (2 * X) + 1, (2 * Z) + 1),
        ]
        : throw new InvalidOperationException($"{this} is a cell of 250 m and splits no further.");

    /// <summary>The edges at the lowest x and the lowest z, in centimetres.</summary>
    public int X0Cm => X * SizeCm;

    public int Z0Cm => Z * SizeCm;

    /// <summary>The cell of the level holding the point; floor division, so -1 cm is in cell -1.</summary>
    public static CellKey Of(int level, int xCm, int zCm)
    {
        var size = (double)(Partition.CellSizeCm >> level);
        return new(level, (int)Math.Floor(xCm / size), (int)Math.Floor(zCm / size));
    }

    // Only the key itself: the record's own printing would walk Parent and Children without end.
    public override string ToString() => $"cell (level {Level}, x {X}, z {Z})";
}

/// <summary>An edge between two cells with different owners, in centimetres.</summary>
[MessagePackObject]
public readonly record struct BorderSegment(
    [property: Key(0)] int X1Cm,
    [property: Key(1)] int Z1Cm,
    [property: Key(2)] int X2Cm,
    [property: Key(3)] int Z2Cm);

/// <summary>
/// The flat plane as a quadtree of leaves from 2 km down to 250 m, each with one owner, and a default owner for
/// every point no leaf holds; and the one question: who owns this point?
/// </summary>
public sealed class Partition
{
    public const int CellSizeCm = 200_000;
    public const int InertiaCm = 200;
    public const int ShadowRangeCm = 10_000;

    private static readonly int StepCm = CellSizeCm >> CellKey.DeepestLevel;

    private readonly Dictionary<CellKey, int> _leaves;
    private readonly int _defaultOwner;

    /// <summary>The leaves must not overlap, and each must be of a level from 0 to <see cref="CellKey.DeepestLevel"/>.</summary>
    public Partition(IReadOnlyDictionary<CellKey, int> leaves, int defaultOwner)
    {
        ArgumentNullException.ThrowIfNull(leaves);
        _leaves = new Dictionary<CellKey, int>(leaves);
        foreach (var leaf in _leaves.Keys)
        {
            if (leaf.Level is < 0 or > CellKey.DeepestLevel)
            {
                throw new ArgumentException($"{leaf} is not of a level from 0 to {CellKey.DeepestLevel}.", nameof(leaves));
            }

            for (var above = leaf; above.Level > 0;)
            {
                above = above.Parent;
                if (_leaves.ContainsKey(above))
                {
                    throw new ArgumentException($"{leaf} lies inside {above}; leaves must not overlap.", nameof(leaves));
                }
            }
        }

        _defaultOwner = defaultOwner;
        Servers = new HashSet<int>(_leaves.Values) { defaultOwner };
    }

    public IReadOnlySet<int> Servers { get; }

    public IReadOnlyDictionary<CellKey, int> Leaves => _leaves;

    public int DefaultOwner => _defaultOwner;

    /// <summary>Every leaf of <paramref name="from"/> goes to <paramref name="to"/>, and the default owner too when it was <paramref name="from"/>.</summary>
    public Partition Reassign(int from, int to)
    {
        var leaves = _leaves.ToDictionary(p => p.Key, p => p.Value == from ? to : p.Value);
        return new Partition(leaves, _defaultOwner == from ? to : _defaultOwner);
    }

    /// <summary>The leaves of the server, plus one when it is the default owner.</summary>
    public int CellsOf(int server) => _leaves.Values.Count(o => o == server) + (_defaultOwner == server ? 1 : 0);

    /// <summary>The leaf becomes its four children, each with the leaf's owner.</summary>
    public Partition Split(CellKey leaf)
    {
        var owner = OwnerOfLeaf(leaf);
        if (leaf.Level == CellKey.DeepestLevel)
        {
            throw new InvalidOperationException($"{leaf} is a cell of 250 m and splits no further.");
        }

        var leaves = new Dictionary<CellKey, int>(_leaves);
        leaves.Remove(leaf);
        foreach (var child in leaf.Children)
        {
            leaves[child] = owner;
        }

        return new Partition(leaves, _defaultOwner);
    }

    /// <summary>The four children of <paramref name="parent"/> become one leaf; only when all four are leaves with one owner.</summary>
    public Partition Merge(CellKey parent)
    {
        var children = parent.Children;
        var owners = children.Select(c => _leaves.TryGetValue(c, out var o) ? o : (int?)null).Distinct().ToList();
        if (owners.Count != 1 || owners[0] is not { } owner)
        {
            throw new InvalidOperationException($"The children of {parent} are not four leaves with one owner.");
        }

        var leaves = new Dictionary<CellKey, int>(_leaves);
        foreach (var child in children)
        {
            leaves.Remove(child);
        }

        leaves[parent] = owner;
        return new Partition(leaves, _defaultOwner);
    }

    /// <summary>The leaf gets the owner <paramref name="to"/>.</summary>
    public Partition Move(CellKey leaf, int to)
    {
        OwnerOfLeaf(leaf);
        var leaves = new Dictionary<CellKey, int>(_leaves) { [leaf] = to };
        return new Partition(leaves, _defaultOwner);
    }

    /// <summary>
    /// The leaves of <paramref name="owner"/> that share an edge, or part of one, with the area of
    /// <paramref name="neighbour"/>, the default area included; sorted by level, x and z.
    /// </summary>
    public IReadOnlyList<CellKey> EdgeLeaves(int owner, int neighbour) =>
        [.. LeavesOf(owner).Where(leaf => Outside(leaf).Any(p => OwnerOf(p.XCm, p.ZCm) == neighbour))];

    /// <summary>
    /// The leaves of <paramref name="owner"/> are joined edge to edge. The default owner's unbounded area counts as one
    /// piece, joined to every leaf that touches it.
    /// </summary>
    public bool IsContiguous(int owner)
    {
        var own = LeavesOf(owner).ToList();
        if (own.Count == 0)
        {
            return true;
        }

        // A null key stands for the default area.
        var seen = new HashSet<CellKey?>();
        var queue = new Queue<CellKey?>();
        CellKey? first = owner == _defaultOwner ? null : own[0];
        seen.Add(first);
        queue.Enqueue(first);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            var next = current is { } leaf
                ? Outside(leaf).Select(p => LeafOf(p.XCm, p.ZCm))
                    .Where(k => k is { } l ? _leaves[l] == owner : owner == _defaultOwner)
                : own.Where(l => Outside(l).Any(p => LeafOf(p.XCm, p.ZCm) is null)).Select(l => (CellKey?)l);
            foreach (var key in next)
            {
                if (seen.Add(key))
                {
                    queue.Enqueue(key);
                }
            }
        }

        return own.All(l => seen.Contains(l));
    }

    public static Partition FromMap(PartitionMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return new Partition(map.Cells.ToDictionary(c => new CellKey(c.Level, c.X, c.Z), c => c.Server), map.DefaultOwner);
    }

    public PartitionMap ToMap(long version, ServerFence[] servers) => new(
        version,
        [.. Sorted(_leaves.Keys).Select(k => new CellOwner(k.X, k.Z, _leaves[k], k.Level))],
        _defaultOwner,
        servers);

    /// <summary>
    /// The server's load per leaf: every leaf it owns, with 0 when none of its players stands there, and every other
    /// leaf where one of its players still stands. A player in the default area is in no leaf.
    /// </summary>
    public IReadOnlyList<CellLoad> LoadsOf(int server, IEnumerable<(int XCm, int ZCm)> players)
    {
        ArgumentNullException.ThrowIfNull(players);
        var counts = LeavesOf(server).ToDictionary(l => l, _ => 0);
        foreach (var (x, z) in players)
        {
            if (LeafOf(x, z) is { } leaf)
            {
                counts[leaf] = counts.GetValueOrDefault(leaf) + 1;
            }
        }

        return [.. Sorted(counts.Keys).Select(k => new CellLoad(k.Level, k.X, k.Z, counts[k]))];
    }

    /// <summary>The owner of the leaf holding the point, looked for from the deepest level up, else the default owner.</summary>
    public int OwnerOf(int xCm, int zCm) => LeafOf(xCm, zCm) is { } leaf ? _leaves[leaf] : _defaultOwner;

    /// <summary>
    /// The current owner keeps the player while it owns the point or a point <see cref="InertiaCm"/> either side of it
    /// along x or z; otherwise the point's owner takes the player.
    /// </summary>
    public int OwnerWithInertia(int current, int xCm, int zCm)
    {
        var candidate = OwnerOf(xCm, zCm);
        if (candidate == current)
        {
            return current;
        }

        return OwnerOf(xCm - InertiaCm, zCm) == current
            || OwnerOf(xCm + InertiaCm, zCm) == current
            || OwnerOf(xCm, zCm - InertiaCm) == current
            || OwnerOf(xCm, zCm + InertiaCm) == current
            ? current
            : candidate;
    }

    /// <summary>The other owners at the point moved by plus or minus the range along x, z and both diagonals.</summary>
    public IReadOnlySet<int> NeighboursWithin(int owner, int xCm, int zCm, int rangeCm)
    {
        var found = new HashSet<int>();
        for (var dx = -1; dx <= 1; dx++)
        {
            for (var dz = -1; dz <= 1; dz++)
            {
                if (dx == 0 && dz == 0)
                {
                    continue;
                }

                var other = OwnerOf(xCm + (dx * rangeCm), zCm + (dz * rangeCm));
                if (other != owner)
                {
                    found.Add(other);
                }
            }
        }

        return found;
    }

    /// <summary>
    /// Each stretch of edge between areas of different owners, the default area included, joined into the longest
    /// straight segments; sorted by x1, z1, x2, z2.
    /// </summary>
    public IReadOnlyList<BorderSegment> Borders()
    {
        // Every step of 250 m along a leaf's edge whose owner differs on the other side, as its west or north end.
        var vertical = new HashSet<(int X, int Z)>();
        var horizontal = new HashSet<(int Z, int X)>();
        foreach (var (leaf, owner) in _leaves)
        {
            var size = leaf.SizeCm;
            for (var along = 0; along < size; along += StepCm)
            {
                var z = leaf.Z0Cm + along;
                var x = leaf.X0Cm + along;
                if (OwnerOf(leaf.X0Cm - 1, z) != owner)
                {
                    vertical.Add((leaf.X0Cm, z));
                }

                if (OwnerOf(leaf.X0Cm + size, z) != owner)
                {
                    vertical.Add((leaf.X0Cm + size, z));
                }

                if (OwnerOf(x, leaf.Z0Cm - 1) != owner)
                {
                    horizontal.Add((leaf.Z0Cm, x));
                }

                if (OwnerOf(x, leaf.Z0Cm + size) != owner)
                {
                    horizontal.Add((leaf.Z0Cm + size, x));
                }
            }
        }

        var segments = new List<BorderSegment>();
        foreach (var (line, start, end) in Join(vertical))
        {
            segments.Add(new BorderSegment(line, start, line, end));
        }

        foreach (var (line, start, end) in Join(horizontal))
        {
            segments.Add(new BorderSegment(start, line, end, line));
        }

        return [.. segments.OrderBy(s => s.X1Cm).ThenBy(s => s.Z1Cm).ThenBy(s => s.X2Cm).ThenBy(s => s.Z2Cm)];
    }

    /// <summary>Steps on one line that follow each other become one stretch.</summary>
    private static IEnumerable<(int Line, int Start, int End)> Join(HashSet<(int Line, int At)> steps)
    {
        foreach (var line in steps.GroupBy(s => s.Line).OrderBy(g => g.Key))
        {
            int? start = null;
            var end = 0;
            foreach (var at in line.Select(s => s.At).Order())
            {
                if (start is not null && at == end)
                {
                    end += StepCm;
                    continue;
                }

                if (start is { } done)
                {
                    yield return (line.Key, done, end);
                }

                start = at;
                end = at + StepCm;
            }

            if (start is { } last)
            {
                yield return (line.Key, last, end);
            }
        }
    }

    /// <summary>The leaf holding the point, from the deepest level up; null in the default area.</summary>
    public CellKey? LeafOf(int xCm, int zCm)
    {
        for (var level = CellKey.DeepestLevel; level >= 0; level--)
        {
            var key = CellKey.Of(level, xCm, zCm);
            if (_leaves.ContainsKey(key))
            {
                return key;
            }
        }

        return null;
    }

    private int OwnerOfLeaf(CellKey leaf) =>
        _leaves.TryGetValue(leaf, out var owner) ? owner : throw new InvalidOperationException($"{leaf} is not a leaf of the partition.");

    private IEnumerable<CellKey> LeavesOf(int owner) => Sorted(_leaves.Where(p => p.Value == owner).Select(p => p.Key));

    private static IEnumerable<CellKey> Sorted(IEnumerable<CellKey> keys) => keys.OrderBy(k => k.Level).ThenBy(k => k.X).ThenBy(k => k.Z);

    /// <summary>A point in each 250 m step just outside the leaf's four edges.</summary>
    private static IEnumerable<(int XCm, int ZCm)> Outside(CellKey leaf)
    {
        var size = leaf.SizeCm;
        for (var along = 0; along < size; along += StepCm)
        {
            yield return (leaf.X0Cm - 1, leaf.Z0Cm + along);
            yield return (leaf.X0Cm + size, leaf.Z0Cm + along);
            yield return (leaf.X0Cm + along, leaf.Z0Cm - 1);
            yield return (leaf.X0Cm + along, leaf.Z0Cm + size);
        }
    }

    /// <summary>Every cell is server 1.</summary>
    public static Partition SingleServer() => new(new Dictionary<CellKey, int>(), 1);

    /// <summary>
    /// West of <paramref name="xCm"/> is <paramref name="west"/>, the rest <paramref name="east"/>; cells of 2 km -5..4 on
    /// both axes, those the border runs through split down to the level it is an edge of. The border must be a multiple of
    /// 250 m, the edge of the smallest cell.
    /// </summary>
    public static Partition SplitAtX(int xCm, int west, int east)
    {
        if (xCm % StepCm != 0)
        {
            throw new InvalidDataException($"The border at {xCm} cm is not on a cell edge (a multiple of {StepCm} cm).");
        }

        var owners = new Dictionary<CellKey, int>();
        var cells = new Stack<CellKey>(Enumerable.Range(-5, 10).SelectMany(x => Enumerable.Range(-5, 10).Select(z => new CellKey(0, x, z))));
        while (cells.TryPop(out var cell))
        {
            if (cell.X0Cm < xCm && cell.X0Cm + cell.SizeCm > xCm)
            {
                foreach (var child in cell.Children)
                {
                    cells.Push(child);
                }
            }
            else
            {
                owners[cell] = cell.X0Cm < xCm ? west : east;
            }
        }

        return new Partition(owners, west);
    }

    /// <summary>
    /// Three servers meeting at one corner; cells of 2 km -5..4 on both axes. A cell west of <paramref name="xCm"/> is
    /// <paramref name="west"/>; of the rest, a cell south of <paramref name="zCm"/> (lower z) is <paramref name="southEast"/>
    /// and the others are <paramref name="northEast"/>. The corner point itself is in the north-east cell.
    /// </summary>
    public static Partition CornerAt(int xCm, int zCm, int west, int southEast, int northEast)
    {
        if (xCm % CellSizeCm != 0 || zCm % CellSizeCm != 0)
        {
            throw new InvalidDataException($"The corner at ({xCm}, {zCm}) cm is not on a cell edge (multiples of {CellSizeCm} cm).");
        }

        if (west <= 0 || southEast <= 0 || northEast <= 0 || west == southEast || west == northEast || southEast == northEast)
        {
            throw new InvalidDataException($"The corner's servers ({west}, {southEast}, {northEast}) are not three different positive numbers.");
        }

        var edgeX = xCm / CellSizeCm;
        var edgeZ = zCm / CellSizeCm;
        var owners = new Dictionary<CellKey, int>();
        for (var x = -5; x <= 4; x++)
        {
            for (var z = -5; z <= 4; z++)
            {
                owners[new CellKey(0, x, z)] = x < edgeX ? west : (z < edgeZ ? southEast : northEast);
            }
        }

        return new Partition(owners, west);
    }
}
