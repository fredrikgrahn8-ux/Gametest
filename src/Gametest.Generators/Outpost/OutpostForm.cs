using System.Numerics;

namespace Gametest.Generators;

/// <summary>One of the outpost's pieces, in one level of detail.</summary>
/// <param name="Key">Its plot's name, or what it is.</param>
/// <param name="Mesh">Its form.</param>
public sealed record OutpostPiece(string Key, OutpostMesh Mesh);

/// <summary>
/// The outpost's houses and things as they are seen, built on its plan (<see cref="OutpostPlan"/>) and on whatever ground it is put on: each house has its floor at its own door, and its ground wall goes down to where the ground is.
/// Built of what came down from orbit and of what a machine laid of the land's own ground, and mended since with both.
/// </summary>
public sealed partial class OutpostForm
{
    /// <summary>How many levels of detail there are.</summary>
    public const int Levels = 3;

    private readonly List<OutpostPiece> pieces = [];
    private readonly List<OutpostLamp> lamps = [];
    private readonly List<OutpostSmoke> smokes = [];

    private OutpostForm(Func<double, double, double> ground, int level) => (this.ground, this.level) = (ground, level);

    /// <summary>How far a slab's top is over the ground, near enough.</summary>
    private const float SlabOver = 0.02f;

    private readonly Func<double, double, double> ground;
    private readonly int level;

    /// <summary>How high the ground is that it stands on.</summary>
    internal double GroundAt(double x, double z) => ground(x, z);

    /// <summary>The pieces.</summary>
    public IReadOnlyList<OutpostPiece> Pieces => pieces;

    /// <summary>The lamps; the same in each level.</summary>
    public IReadOnlyList<OutpostLamp> Lamps => lamps;

    /// <summary>Where smoke comes up.</summary>
    public IReadOnlyList<OutpostSmoke> Smokes => smokes;

    /// <summary>Builds all of it.</summary>
    /// <param name="ground">The ground's height at a point, in metres from the outpost's middle.</param>
    /// <param name="level">0 has everything, 1 what is seen from across the yard, 2 what is seen from the silo.</param>
    public static OutpostForm Build(Func<double, double, double> ground, int level)
    {
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentOutOfRangeException.ThrowIfNegative(level);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(level, Levels);
        var form = new OutpostForm(ground, level);
        form.WeighHouse();
        form.Depot();
        form.BunkSouth();
        form.BunkNorth();
        form.Bank();
        form.Shed();
        form.Mast();
        form.Gate();
        form.WindWalls();
        form.Board();
        form.Things();
        form.Lines();
        form.Yard();
        return form;
    }

    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <summary>Builds one piece by itself.</summary>
    private void Piece(string key, Action<OutpostShell> build)
    {
        var own = new OutpostShell(level, ground);
        build(own);
        pieces.Add(new OutpostPiece(key, own.Build()));
    }

    // How high a pallet is.
    private const float PalletHigh = 0.1f;

    /// <summary>Puts a piece of somebody's cargo down in the frame that is set, turned so many degrees: a bale, or a flat case.</summary>
    private static void Stand(OutpostShell s, bool isFlat, Vector3 at, float turnDegrees, bool hasPallet = false) =>
        OutpostKit.In(s, Matrix4x4.CreateRotationY(turnDegrees * MathF.PI / 180) * Matrix4x4.CreateTranslation(at) * s.Frame, () => OutpostKit.Cargo(s, isFlat, hasPallet));

    /// <summary>The same on the ground, or on a slab: only how high it is over its pallet is said, and what is lowest has one.</summary>
    private static void StandOut(OutpostShell s, bool isFlat, Vector3 at, float turnDegrees)
    {
        var there = Vector3.Transform(at with { Y = 0 }, s.Frame);
        Stand(s, isFlat, at with { Y = at.Y + PalletHigh + s.GroundAt(there.X, there.Z) + SlabOver - there.Y }, turnDegrees, at.Y < 0.05f);
    }

    private void Light(byte number, OutpostLampSort sort, OutpostFace face, Vector3 way, float reach, float power, bool isFirst = false, float spread = 0) =>
        lamps.Add(new OutpostLamp(number, sort, face.At, Vector3.Normalize(way), reach, power, isFirst, face.Half, spread));
}
