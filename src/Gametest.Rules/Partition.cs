using Gametest.Rules.Protocol;
using MessagePack;

namespace Gametest.Rules;

/// <summary>A cell of the flat plane, counted in whole cells from the origin.</summary>
public readonly record struct CellKey(int X, int Z)
{
    /// <summary>The cell holding the point; floor division, so -1 cm is in cell -1.</summary>
    public static CellKey Of(int xCm, int zCm) => new(FloorDiv(xCm), FloorDiv(zCm));

    private static int FloorDiv(int cm) => (int)Math.Floor(cm / (double)Partition.CellSizeCm);
}

/// <summary>An edge between two cells with different owners, in centimetres.</summary>
[MessagePackObject]
public readonly record struct BorderSegment(
    [property: Key(0)] int X1Cm,
    [property: Key(1)] int Z1Cm,
    [property: Key(2)] int X2Cm,
    [property: Key(3)] int Z2Cm);

/// <summary>Cells of 2 km on the flat plane, and the one question: who owns this point?</summary>
public sealed class Partition
{
    public const int CellSizeCm = 200_000;
    public const int InertiaCm = 200;
    public const int ShadowRangeCm = 10_000;

    private readonly Dictionary<CellKey, int> _owners;
    private readonly int _defaultOwner;

    public Partition(IReadOnlyDictionary<CellKey, int> owners, int defaultOwner)
    {
        ArgumentNullException.ThrowIfNull(owners);
        _owners = new Dictionary<CellKey, int>(owners);
        _defaultOwner = defaultOwner;
        Servers = new HashSet<int>(_owners.Values) { defaultOwner };
    }

    public IReadOnlySet<int> Servers { get; }

    public IReadOnlyDictionary<CellKey, int> Owners => _owners;

    public int DefaultOwner => _defaultOwner;

    /// <summary>Every cell of <paramref name="from"/> goes to <paramref name="to"/>, and the default owner too when it was <paramref name="from"/>.</summary>
    public Partition Reassign(int from, int to)
    {
        var owners = _owners.ToDictionary(p => p.Key, p => p.Value == from ? to : p.Value);
        return new Partition(owners, _defaultOwner == from ? to : _defaultOwner);
    }

    /// <summary>The explicit cells of the server, plus one when it is the default owner.</summary>
    public int CellsOf(int server) => _owners.Values.Count(o => o == server) + (_defaultOwner == server ? 1 : 0);

    public static Partition FromMap(PartitionMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return new Partition(map.Cells.ToDictionary(c => new CellKey(c.X, c.Z), c => c.Server), map.DefaultOwner);
    }

    public PartitionMap ToMap(long version, ServerFence[] servers) => new(
        version,
        [.. _owners.OrderBy(p => p.Key.X).ThenBy(p => p.Key.Z).Select(p => new CellOwner(p.Key.X, p.Key.Z, p.Value))],
        _defaultOwner,
        servers);

    public int OwnerOf(int xCm, int zCm) =>
        _owners.TryGetValue(CellKey.Of(xCm, zCm), out var owner) ? owner : _defaultOwner;

    /// <summary>
    /// Another owner only when the point and the points <see cref="InertiaCm"/> either side of it
    /// along x and along z all agree on it; otherwise the current owner keeps the player.
    /// </summary>
    public int OwnerWithInertia(int current, int xCm, int zCm)
    {
        var candidate = OwnerOf(xCm, zCm);
        if (candidate == current)
        {
            return current;
        }

        return OwnerOf(xCm - InertiaCm, zCm) == candidate
            && OwnerOf(xCm + InertiaCm, zCm) == candidate
            && OwnerOf(xCm, zCm - InertiaCm) == candidate
            && OwnerOf(xCm, zCm + InertiaCm) == candidate
            ? candidate
            : current;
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

    /// <summary>Each edge between two listed cells with different owners.</summary>
    public IReadOnlyList<BorderSegment> Borders()
    {
        var segments = new List<BorderSegment>();
        foreach (var (cell, owner) in _owners.OrderBy(p => p.Key.X).ThenBy(p => p.Key.Z))
        {
            var east = new CellKey(cell.X + 1, cell.Z);
            if (_owners.TryGetValue(east, out var eastOwner) && eastOwner != owner)
            {
                var x = east.X * CellSizeCm;
                segments.Add(new BorderSegment(x, cell.Z * CellSizeCm, x, (cell.Z + 1) * CellSizeCm));
            }

            var south = new CellKey(cell.X, cell.Z + 1);
            if (_owners.TryGetValue(south, out var southOwner) && southOwner != owner)
            {
                var z = south.Z * CellSizeCm;
                segments.Add(new BorderSegment(cell.X * CellSizeCm, z, (cell.X + 1) * CellSizeCm, z));
            }
        }

        return segments;
    }

    /// <summary>Every cell is server 1.</summary>
    public static Partition SingleServer() => new(new Dictionary<CellKey, int>(), 1);

    /// <summary>West of <paramref name="xCm"/> is <paramref name="west"/>, the rest <paramref name="east"/>; cells -5..4 on both axes.</summary>
    public static Partition SplitAtX(int xCm, int west, int east)
    {
        if (xCm % CellSizeCm != 0)
        {
            throw new InvalidDataException($"The border at {xCm} cm is not on a cell edge (a multiple of {CellSizeCm} cm).");
        }

        var edge = xCm / CellSizeCm;
        var owners = new Dictionary<CellKey, int>();
        for (var x = -5; x <= 4; x++)
        {
            for (var z = -5; z <= 4; z++)
            {
                owners[new CellKey(x, z)] = x < edge ? west : east;
            }
        }

        return new Partition(owners, west);
    }
}
