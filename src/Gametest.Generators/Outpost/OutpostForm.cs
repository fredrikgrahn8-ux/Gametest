using System.Numerics;

namespace Gametest.Generators;

/// <summary>One of the outpost's pieces, in one level of detail.</summary>
/// <param name="Key">Its plot's name, or what it is.</param>
/// <param name="Mesh">Its form.</param>
public sealed record OutpostPiece(string Key, OutpostMesh Mesh);

/// <summary>
/// The outpost's houses and things as they are seen, built on its plan (<see cref="OutpostPlan"/>) and on whatever ground it is put on: each house has its floor at its own door, and its ground wall goes down to where the ground is.
/// Built of the Landing's moulded modules and of concrete cast on the spot, and added to since in timber and sheet.
/// </summary>
public sealed partial class OutpostForm
{
    /// <summary>How many levels of detail there are.</summary>
    public const int Levels = 3;

    private readonly List<OutpostPiece> pieces = [];
    private readonly List<OutpostLamp> lamps = [];
    private readonly List<OutpostSmoke> smokes = [];
    private readonly List<OutpostThing> put = [];

    private OutpostForm(Func<double, double, double> ground, int level) => (this.ground, this.level) = (ground, level);

    /// <summary>How far a slab's top is over the ground, near enough.</summary>
    private const float SlabOver = 0.02f;

    private readonly Func<double, double, double> ground;
    private readonly int level;

    /// <summary>The pieces.</summary>
    public IReadOnlyList<OutpostPiece> Pieces => pieces;

    /// <summary>The lamps; the same in each level.</summary>
    public IReadOnlyList<OutpostLamp> Lamps => lamps;

    /// <summary>Where smoke comes up.</summary>
    public IReadOnlyList<OutpostSmoke> Smokes => smokes;

    /// <summary>The small things that stand about; the same in each level.</summary>
    public IReadOnlyList<OutpostThing> Put => put;

    /// <summary>The names that a small thing's form may have: a crate, a heavy crate, and those of <c>client/outpost/things.glb</c>.</summary>
    public static IReadOnlyList<string> ThingForms { get; } = ["crate", "heavy", "boots", "drum", "can", "truck", "sack", "spade", "tyre", "toolbox", "axe", "rack", "radio", "compressor"];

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

    /// <summary>Puts a small thing down in the frame that is set, turned so many degrees, and leaning so many toward its own front.</summary>
    private void Stand(OutpostShell s, string form, Vector3 at, float turnDegrees = 0, float leansDegrees = 0) =>
        put.Add(new OutpostThing(form, Matrix4x4.CreateRotationX(leansDegrees * MathF.PI / 180) * Matrix4x4.CreateRotationY(turnDegrees * MathF.PI / 180) * Matrix4x4.CreateTranslation(at) * s.Frame));

    /// <summary>The same on the ground, or on a slab: only how high it is over that is said.</summary>
    private void StandOut(OutpostShell s, string form, Vector3 at, float turnDegrees = 0, float leansDegrees = 0)
    {
        var there = Vector3.Transform(at with { Y = 0 }, s.Frame);
        Stand(s, form, at with { Y = at.Y + s.GroundAt(there.X, there.Z) + SlabOver - there.Y }, turnDegrees, leansDegrees);
    }

    private void Light(byte number, OutpostLampSort sort, Vector3 at, Vector3 way, float reach, float power, bool isFirst = false) =>
        lamps.Add(new OutpostLamp(number, sort, at, Vector3.Normalize(way), reach, power, isFirst));
}
