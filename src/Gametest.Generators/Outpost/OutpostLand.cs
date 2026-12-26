namespace Gametest.Generators;

/// <summary>
/// The rules' own ground as it lies round the outpost, for the bench: fine near by and along the way to the silo, coarser elsewhere, and beyond the rules' ground what the match has there too
/// (<see cref="LandBeyond"/>). The origin is the town's middle, and its height there is 0.
/// </summary>
public sealed class OutpostLand : IHighlandLie
{
    // From the outpost's middle to the silo's, east and north, in metres.
    private const double SiloEast = 750;
    private const double SiloNorth = -333;

    // A piece has at most so many cells along each side.
    private const int Cells = 48;

    private readonly LandGround land;
    private readonly (double X, double Z) middle;
    private readonly float under;

    /// <summary>The land round a point.</summary>
    /// <param name="land">The rules' ground.</param>
    /// <param name="beyond">What is seen where it ends.</param>
    /// <param name="middle">The town's middle, where the ground is drawn.</param>
    /// <param name="given">Gives it up.</param>
    public OutpostLand(LandGround land, LandBeyond beyond, (double X, double Z) middle, CancellationToken given = default)
    {
        ArgumentNullException.ThrowIfNull(land);
        ArgumentNullException.ThrowIfNull(beyond);
        (this.land, this.middle) = (land, middle);
        under = land.Drawn(middle.X, middle.Z).Height;
        var wanted = new List<(int Column, int Row, int Size, int Step)>();
        var side = 1;
        while (side < land.Points - 1)
        {
            side *= 2;
        }

        Divide(0, 0, side, wanted);
        var near = new HighlandPatch[wanted.Count];
        Parallel.For(0, near.Length, new ParallelOptions { CancellationToken = given }, i => near[i] = Piece(wanted[i]));
        Patches = [.. near, .. beyond.Patches.Select(p => p with { Mesh = p.Mesh with { Positions = Moved(p.Mesh.Positions) } })];
    }

    /// <summary>The pieces of it.</summary>
    public IReadOnlyList<HighlandPatch> Patches { get; }

    /// <summary>The silo's middle on it.</summary>
    public static (double X, double Z) Silo => (SiloEast, SiloNorth);

    /// <summary>The height at a point, in metres.</summary>
    public double Height(double x, double z) => land.Drawn(middle.X + x, middle.Z + z).Height - under;

    /// <summary>Its hills round the outpost, for the shadows of a low sun.</summary>
    public HighlandShade Hills()
    {
        const double metres = 2 * HighlandShade.HalfMetres / HighlandShade.Size;
        var heights = new float[HighlandShade.Size * HighlandShade.Size];
        for (var i = 0; i < heights.Length; i++)
        {
            heights[i] = (float)Height(((i % HighlandShade.Size) + 0.5) * metres - HighlandShade.HalfMetres, ((i / HighlandShade.Size) + 0.5) * metres - HighlandShade.HalfMetres);
        }

        return new HighlandShade(heights, metres);
    }

    /// <inheritdoc/>
    public (float Height, float RiseX, float RiseZ) Drawn(double x, double z)
    {
        var (height, riseX, riseZ) = land.Drawn(middle.X + x, middle.Z + z);
        return (height - under, riseX, riseZ);
    }

    /// <inheritdoc/>
    public (float Hollow, float Steep, float Red, float Scree) Lie(double x, double z)
    {
        var (hollow, _, red, scree) = land.Lie(middle.X + x, middle.Z + z);
        // On the bench the ground's shader goes by how steep it is, and no more.
        var (east, north) = Rises(middle.X + x, middle.Z + z);
        return (hollow, (float)(1 - (1 / Math.Sqrt(1 + (east * east) + (north * north)))), red, scree);
    }

    /// <summary>Divides a square of the ground until its cells are as small as is wanted there.</summary>
    private void Divide(int column, int row, int size, List<(int, int, int, int)> wanted)
    {
        if (column >= land.Points - 1 || row >= land.Points - 1)
        {
            return;
        }

        var step = StepAt(column, row, size);
        if (size > Cells * step)
        {
            foreach (var (c, r) in new[] { (column, row), (column + (size / 2), row), (column, row + (size / 2)), (column + (size / 2), row + (size / 2)) })
            {
                Divide(c, r, size / 2, wanted);
            }

            return;
        }

        wanted.Add((column, row, size, Math.Max(step, 1)));
    }

    /// <summary>How many of the ground's own cells one of a square's is to be: by how far the square is from the outpost, and from the line between it and the silo.</summary>
    private int StepAt(int column, int row, int size)
    {
        var half = size * land.Step / 2;
        var (x, z) = (land.West + (column * land.Step) + half - middle.X, land.West + (row * land.Step) + half - middle.Z);
        var share = Math.Clamp(((x * SiloEast) + (z * SiloNorth)) / ((SiloEast * SiloEast) + (SiloNorth * SiloNorth)), 0, 1);
        var (dx, dz) = (x - (share * SiloEast), z - (share * SiloNorth));
        var away = Math.Max(Math.Sqrt((dx * dx) + (dz * dz)) - (1.42 * half), 0);
        return away switch { < 90 => 1, < 260 => 2, < 700 => 4, _ => 8 };
    }

    private HighlandPatch Piece((int Column, int Row, int Size, int Step) of)
    {
        var builder = new MeshBuilder();
        var traits = new List<byte>();
        var count = of.Size / of.Step;
        // All round it goes a strip down, so that nothing is seen between it and a coarser one.
        for (var k = -1; k <= count + 1; k++)
        {
            for (var i = -1; i <= count + 1; i++)
            {
                var (column, row) = (Math.Min(of.Column + (Math.Clamp(i, 0, count) * of.Step), land.Points - 1), Math.Min(of.Row + (Math.Clamp(k, 0, count) * of.Step), land.Points - 1));
                var at = (row * land.Points) + column;
                var (x, z) = (land.West + (column * land.Step), land.West + (row * land.Step));
                var (east, north) = Rises(x, z);
                var length = Math.Sqrt(1 + (east * east) + (north * north));
                var isRim = i < 0 || k < 0 || i > count || k > count;
                builder.Vertex((float)(x - middle.X), land.Heights[at] - under - (isRim ? of.Step : 0), (float)(z - middle.Z), (float)(-east / length), (float)(1 / length), (float)(-north / length));
                traits.AddRange([land.Traits[4 * at], land.Traits[(4 * at) + 1], land.Traits[(4 * at) + 2], land.Traits[(4 * at) + 3]]);
            }
        }

        var wide = count + 3;
        for (var k = 0; k < wide - 1; k++)
        {
            for (var i = 0; i < wide - 1; i++)
            {
                var at = (k * wide) + i;
                builder.Triangle(at, at + wide, at + wide + 1);
                builder.Triangle(at, at + wide + 1, at + 1);
            }
        }

        return new HighlandPatch(builder.Build(), [.. traits]);
    }

    /// <summary>How much the ground rises at a drawn point, taken smoothly.</summary>
    private (double East, double North) Rises(double x, double z)
    {
        var step = land.Step;
        return ((land.Drawn(x + step, z).Height - land.Drawn(x - step, z).Height) / (2 * step), (land.Drawn(x, z + step).Height - land.Drawn(x, z - step).Height) / (2 * step));
    }

    private float[] Moved(float[] positions)
    {
        var moved = new float[positions.Length];
        for (var i = 0; i < moved.Length; i += 3)
        {
            (moved[i], moved[i + 1], moved[i + 2]) = ((float)(positions[i] - middle.X), positions[i + 1] - under, (float)(positions[i + 2] - middle.Z));
        }

        return moved;
    }
}
