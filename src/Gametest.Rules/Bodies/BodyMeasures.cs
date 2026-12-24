using System.Numerics;
using System.Text.Json;

namespace Gametest.Rules.Bodies;

/// <summary>
/// What a hold needs to know of one body beside its skeleton: where its skin is. Every body has a file of its own, which
/// <c>tools/person/fit.py</c> measures on its form, and today's figure has the numbers that its holds were first made with. In metres, and in the directions of the bone
/// that each is told from: a hand's x is toward the thumb, y toward the fingers and z out of the palm; the head's and the chest's y is up and z ahead.
/// </summary>
public sealed record BodyMeasures
{
    private const int PalmPoints = 6;
    private const int FingerCount = 5;
    private const int Joints = 3;

    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    /// <summary>The palm's skin from the wrist; the third is under the middle of the hand.</summary>
    public required IReadOnlyList<Vector3> Palm { get; init; }

    /// <summary>
    /// Where on the right palm the grip lies, from the middle of the hand: toward the thumb, so that the hand is low on it and three fingers are under the guard; and toward
    /// the fingers, or away from them where the forefinger is short and the hand must be farther round for it to reach before the trigger.
    /// </summary>
    public required Vector3 RightHolds { get; init; }

    /// <summary>From the bone to the skin of each finger's inside, the thumb's first.</summary>
    public required IReadOnlyList<float> Fingers { get; init; }

    /// <summary>
    /// How far each finger is spread at its root, in degrees and toward the thumb, the thumb's own first: closed on a grip they would else lie so close together that they look like one. Empty for not at all.
    /// </summary>
    public IReadOnlyList<float> Spread { get; init; } = [];

    /// <summary>How thick the gloves are.</summary>
    public required float Glove { get; init; }

    /// <summary>The right eye from the head's joint.</summary>
    public required Vector3 RightEye { get; init; }

    /// <summary>Which way the chest faces where a butt lies; not of any certain length.</summary>
    public required Vector3 ShoulderSlope { get; init; }

    /// <summary>The right cheek and jaw as balls just under the skin, from the head's joint.</summary>
    public required IReadOnlyList<(Vector3 Middle, float Radius)> Cheek { get; init; }

    /// <summary>How far the forefinger's joints are bent on the trigger, at the least and at the most.</summary>
    public required IReadOnlyList<float> TriggerFrom { get; init; }

    public required IReadOnlyList<float> TriggerTo { get; init; }

    /// <summary>How far the outer joints of a thumb that is laid on something may be bent.</summary>
    public required IReadOnlyList<float> ThumbBends { get; init; }

    /// <summary>
    /// What is otherwise when the right hand is laid with its wrist further out, for a feed behind the grip or a stock round the thumb; null where all of it is the same. Whether a weapon can be made at
    /// all does not ask this: its arms are today's figure's for everybody, for how one is built decides nothing in the game.
    /// </summary>
    public OtherHold? Turned { get; init; }

    /// <summary>Where the places on the front of today's figure are on this one; null for that figure itself.</summary>
    public ChestPlace? Chest { get; init; }

    /// <summary>How the left hand lies under a handguard, in radians: how far across it the fingers go, from along it at 0, and how far the palm is tipped over to its left side.</summary>
    public float LeftAcross { get; init; } = 0.95f;

    public float LeftTipped { get; init; } = 0.3f;

    /// <summary>
    /// How much of the left thumb's direction is toward the muzzle at the least, from 0 to 1, for a hand whose thumb would else stand off from the palm in a sharp fold; 0 lets it lie where it bends least, as today's figure's does.
    /// </summary>
    public float LeftThumbAhead { get; init; }

    /// <summary>How this body stands with a butt in its shoulder, where that is not as today's figure does; null for that figure itself.</summary>
    public AimStance? Aims { get; init; }

    /// <summary>How this body stands with the weapon let down, one way for each kind of person; empty for today's figure, which has the one way that all weapons say.</summary>
    public IReadOnlyList<RestStance> Rests { get; init; } = [];

    /// <summary>The upper arm and the forearm together.</summary>
    public double ArmMetres { get; init; }

    /// <summary>How long the legs are, in today's figure's legs.</summary>
    public double LegRatio { get; init; } = 1;

    /// <summary>How long this body's stride is in the sprint, beside what its legs' length says.</summary>
    public double SprintStride { get; init; } = 1;

    /// <summary>How far the upper lid turns to shut the eye, in radians; 0 where there is no lid.</summary>
    public float LidTurn { get; init; }

    /// <summary>A place on the front of today's figure, on this body.</summary>
    public Vector3 OnChest(Vector3 place) => Chest is { } chest ? chest.Of(place) : place;

    /// <summary>Reads a body's file.</summary>
    /// <exception cref="InvalidDataException">It does not say all that a hold needs.</exception>
    public static BodyMeasures Read(string json)
    {
        Said said;
        try
        {
            said = JsonSerializer.Deserialize<Said>(json, Options) ?? throw new InvalidDataException("a body's file is empty");
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"a body's file could not be read: {e.Message}", e);
        }

        return new BodyMeasures
        {
            Palm = [.. Rows(said.Palm, PalmPoints, "palm").Select(p => At(p, "palm"))],
            RightHolds = At(said.RightHolds, "rightHolds"),
            Fingers = Row(said.Fingers, FingerCount, "fingers"),
            Spread = said.Spread is { } spread ? Row(spread, FingerCount, "spread") : [],
            Glove = said.Glove ?? throw Missing("glove"),
            RightEye = At(said.RightEye, "rightEye"),
            ShoulderSlope = At(said.ShoulderSlope, "shoulderSlope"),
            Cheek = [.. Rows(said.Cheek, 1, "cheek").Select(c => c.Length == 4 ? (new Vector3(c[0], c[1], c[2]), c[3]) : throw Missing("cheek"))],
            TriggerFrom = Row(said.TriggerFrom, Joints, "triggerFrom"),
            TriggerTo = Row(said.TriggerTo, Joints, "triggerTo"),
            ThumbBends = Row(said.ThumbBends, 1, "thumbBends"),
            Turned = said.Turned is { } turned
                ? new OtherHold(At(turned.RightHolds, "turned.rightHolds"), Row(turned.TriggerFrom, Joints, "turned.triggerFrom"), Row(turned.TriggerTo, Joints, "turned.triggerTo"))
                : null,
            Chest = said.Chest is { } chest
                ? new ChestPlace(One(chest.Aside, "chest.aside"), One(chest.Up, "chest.up"), [.. Rows(chest.Forward, 2, "chest").Select(f => f.Length == 2 ? new Vector2(f[0], f[1]) : throw Missing("chest"))])
                : null,
            Aims = said.Aims is { } aims
                ? new AimStance(
                    At(aims.Butt, "aims.butt"), One(aims.Cant, "aims.cant"), One(aims.Lean, "aims.lean"), Pair(aims.Turn, "aims.turn"), One(aims.Arm, "aims.arm"), One(aims.Hand, "aims.hand"), At(aims.Head, "aims.head"), One(aims.Neck, "aims.neck"), Pair(aims.Forward, "aims.forward"), Pair(aims.Up, "aims.up"))
                : null,
            Rests = [.. (said.Rests ?? []).Select(r => new RestStance(
                At(r.Butt, "rests.butt"), At(r.Weapon, "rests.weapon"), One(r.Lean, "rests.lean"), Pair(r.Turn, "rests.turn"), One(r.Arm, "rests.arm"), Pair(r.Forward, "rests.forward"), Pair(r.Up, "rests.up"), At(r.Left, "rests.left"), At(r.Right, "rests.right")))],
            LeftAcross = said.LeftAcross,
            LeftTipped = said.LeftTipped,
            LeftThumbAhead = said.LeftThumbAhead,
            ArmMetres = said.ArmMetres,
            LegRatio = said.LegRatio,
            SprintStride = said.SprintStride,
            LidTurn = said.LidTurn,
        };
    }

    private static float[] Row(float[]? given, int least, string name) => given is not null && given.Length >= least ? given : throw Missing(name);

    private static float[][] Rows(float[][]? given, int least, string name) => given is not null && given.Length >= least ? given : throw Missing(name);

    private static Vector3 At(float[]? given, string name) => given is { Length: 3 } ? new Vector3(given[0], given[1], given[2]) : throw Missing(name);

    private static (float, float) Pair(float[]? given, string name) => given is { Length: 2 } ? (given[0], given[1]) : throw Missing(name);

    private static float One(float? given, string name) => given ?? throw Missing(name);

    private static InvalidDataException Missing(string name) => new($"a body's file does not say its {name}");

    private sealed record Said(
        float[][]? Palm, float[]? RightHolds, float[]? Fingers, float? Glove, float[]? RightEye, float[]? ShoulderSlope, float[][]? Cheek, float[]? TriggerFrom, float[]? TriggerTo, float[]? ThumbBends,
        SaidTurned? Turned, SaidChest? Chest, SaidAims? Aims, SaidRest[]? Rests, float[]? Spread, double ArmMetres = 0.495, double LegRatio = 1, double SprintStride = 1, float LidTurn = 0, float LeftAcross = 0.95f, float LeftTipped = 0.3f, float LeftThumbAhead = 0);

    private sealed record SaidTurned(float[]? RightHolds, float[]? TriggerFrom, float[]? TriggerTo);

    private sealed record SaidAims(float[]? Butt, float? Cant, float? Lean, float[]? Turn, float? Arm, float? Hand, float[]? Head, float? Neck, float[]? Forward, float[]? Up);

    private sealed record SaidRest(float[]? Butt, float[]? Weapon, float? Lean, float[]? Turn, float? Arm, float[]? Forward, float[]? Up, float[]? Left, float[]? Right);

    private sealed record SaidChest(float? Aside, float? Up, float[][]? Forward);
}

/// <summary>What of a body's hold is otherwise with the wrist further out; see <see cref="BodyMeasures"/> for each.</summary>
/// <param name="RightHolds">Where on the palm the grip lies.</param>
/// <param name="TriggerFrom">How far the forefinger is bent on the trigger, at the least.</param>
/// <param name="TriggerTo">And at the most.</param>
public sealed record OtherHold(Vector3 RightHolds, IReadOnlyList<float> TriggerFrom, IReadOnlyList<float> TriggerTo);

/// <summary>
/// How a body stands with a butt in its shoulder and the eye behind the sight. Angles are in degrees. A weapon that is long, or whose hand is laid further out, is held as it asks beside this.
/// </summary>
/// <param name="Butt">Where the butt's middle is on the body at rest, in metres: in the hollow between the collarbone and the arm, and not on the collarbone by the neck.</param>
/// <param name="Cant">How far the weapon's top is rolled in toward the face. It turns about the bore, which points where it did.</param>
/// <param name="Lean">How far the upper body leans forward.</param>
/// <param name="Turn">The least and the most that the chest turns to the right.</param>
/// <param name="Arm">How much of the left arm's length is used at the most: a straight arm holds nothing.</param>
/// <param name="Hand">How far ahead of the butt the left hand is at the most, in metres: on a long handguard it is laid nearer than at its middle.</param>
/// <param name="Head">The head's turn to the left, up, and over toward the stock.</param>
/// <param name="Neck">How much longer than it is the neck may be drawn.</param>
/// <param name="Forward">How far the left and the right shoulder are drawn forward.</param>
/// <param name="Up">And up.</param>
public sealed record AimStance(
    Vector3 Butt, float Cant, float Lean, (float Least, float Most) Turn, float Arm, float Hand, Vector3 Head, float Neck, (float Left, float Right) Forward, (float Left, float Right) Up);

/// <summary>
/// How a body stands with the weapon let down and the butt still against it: what carries a weapon is the shoulder, and the hands hold it there. Angles are in degrees.
/// </summary>
/// <param name="Butt">Where the butt's middle is on the body at rest, in metres.</param>
/// <param name="Weapon">The weapon's direction to the left and up, and its roll, the top to the right.</param>
/// <param name="Lean">How far the upper body leans forward.</param>
/// <param name="Turn">The least and the most that the chest turns to the right.</param>
/// <param name="Arm">How much of the left arm's length is used at the most.</param>
/// <param name="Forward">How far the left and the right shoulder are drawn forward.</param>
/// <param name="Up">And up.</param>
/// <param name="Left">Where the left elbow points: to the left, up and ahead.</param>
/// <param name="Right">And the right one.</param>
public sealed record RestStance(Vector3 Butt, Vector3 Weapon, float Lean, (float Least, float Most) Turn, float Arm, (float Left, float Right) Forward, (float Left, float Right) Up, Vector3 Left, Vector3 Right);

/// <summary>Where the front of today's figure is on another body.</summary>
/// <param name="Aside">How much nearer the middle.</param>
/// <param name="Up">How much higher up.</param>
/// <param name="Forward">At heights on today's figure, in order, how much farther ahead.</param>
public sealed record ChestPlace(float Aside, float Up, IReadOnlyList<Vector2> Forward)
{
    /// <summary>A place on today's figure, on the other body.</summary>
    public Vector3 Of(Vector3 place)
    {
        var i = 0;
        while (i < Forward.Count - 2 && Forward[i + 1].X <= place.Y)
        {
            i++;
        }

        var (one, two) = (Forward[i], Forward[i + 1]);
        var part = Math.Clamp((place.Y - one.X) / (two.X - one.X), 0, 1);
        return new Vector3(place.X * Aside, place.Y + Up, place.Z + one.Y + ((two.Y - one.Y) * part));
    }
}
