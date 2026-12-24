using Gametest.Generators;
using Gametest.Rules.Bodies;
using Godot;
using Num = System.Numerics;

namespace Gametest.Client;

/// <summary>How the figure holds the carbine.</summary>
internal enum HoldPose
{
    /// <summary>Across the body, the muzzle down to the left.</summary>
    AtRest,

    /// <summary>The butt in the shoulder, the muzzle down in front.</summary>
    Ready,

    /// <summary>Level, the eye behind the sight.</summary>
    Aiming,
}

/// <summary>
/// What a pose asks for, whatever the carbine. Angles are in degrees. Directions and turns are seen from above, with the
/// aim straight ahead (+z), the figure's left at +x and up at +y.
/// </summary>
internal sealed record PoseWish
{
    /// <summary>The least and the most that the chest turns to the right, so that the left shoulder comes forward.</summary>
    public (float Least, float Most) ChestTurn { get; init; }

    // A body that has the butt in the hollow of its shoulder is nearer the sight, and gives so much of the way that a long weapon asks of today's figure.
    private const float LessForWeight = 0.5f;

    /// <summary>How far the upper body leans forward.</summary>
    public float Lean { get; init; }

    /// <summary>How much of the chest's turn the feet take when the figure stands.</summary>
    public float FeetTurn { get; init; }

    /// <summary>How much of its own small movements the upper body keeps from the animation: who aims stands still.</summary>
    public float Lively { get; init; }

    /// <summary>How far each shoulder is drawn forward.</summary>
    public (float Left, float Right) ShouldersForward { get; init; }

    /// <summary>How far each shoulder is drawn up.</summary>
    public (float Left, float Right) ShouldersUp { get; init; }

    /// <summary>The carbine's direction: to the left and up; and its roll, the top to the right.</summary>
    public (float Left, float Up, float Roll) Weapon { get; init; }

    /// <summary>Where the butt is on the chest, or, where the carbine is not in the shoulder, the grip; at rest, in metres.</summary>
    public Vector3 Place { get; init; }

    /// <summary>Whether the butt is in the shoulder; otherwise the carbine hangs in the hands and goes with the chest.</summary>
    public bool Shouldered { get; init; }

    /// <summary>Whether the butt is where one brings it to aim, and not let down there for want of another place.</summary>
    public bool IsUsual { get; init; }

    /// <summary>Whether the weapon is let down from there: the middle of the butt is then against the body, whatever the eye would need, and it goes with the chest.</summary>
    public bool IsLetDown { get; init; }

    /// <summary>How much of the left arm's length is used at the most, where the pose itself says.</summary>
    public float? MostArm { get; init; }

    /// <summary>How far to the side of the elbows, down and back they point: right and left.</summary>
    public (Vector3 Left, Vector3 Right) Elbows { get; init; }

    /// <summary>The head: to the left and up, and its roll, the top to the right.</summary>
    public (float Left, float Up, float Roll) Head { get; init; }

    /// <summary>How far forward the neck is pushed, in metres, where the eye is to come to the sight.</summary>
    public float HeadForward { get; init; }

    /// <summary>How much the eye is behind the sight, 0 or 1.</summary>
    public float Sighted { get; init; }

    /// <summary>How much the finger is on the trigger, 0 or 1.</summary>
    public float Trigger { get; init; }

    public static PoseWish Of(HoldPose pose) => pose switch
    {
        HoldPose.AtRest => new()
        {
            ChestTurn = (4, 30), Lean = 1, FeetTurn = 0, Lively = 0.45f,
            ShouldersForward = (12, 6), ShouldersUp = (-6, -6),
            Weapon = (68, -38, 10), Place = new(-0.08f, 1.16f, 0.21f),
            Elbows = (new(0.6f, -1f, -0.3f), new(-0.8f, -0.8f, -0.6f)),
            Head = (0, -2, 0),
        },
        HoldPose.Ready => Shoulder with
        {
            Lean = 4, Lively = 0.3f, ShouldersUp = (0, -1), Place = new(-0.13f, 1.445f, 0.076f), Weapon = (0, -26, 0), Head = (0, -6, 3),
            Elbows = (Shoulder.Elbows.Left, new(-0.5f, -0.8f, -1f)),
        },
        _ => Shoulder with
        {
            Weapon = (0, 0, 0), Head = (-14, -9, 16), HeadForward = 0.075f, Sighted = 1, Trigger = 1,
        },
    };

    /// <summary>
    /// The same for a weapon that asks for more of the body. Where the shooting hand is laid further out, the forearm comes to the weapon from its right side also at rest; across the body it would then have to go
    /// through the stock. So there the butt stays in the shoulder, and the muzzle is let down.
    /// </summary>
    public PoseWish With(WeaponHandling handling) => (handling.IsTurned && !Shouldered
        ? Shoulder with
        {
            IsUsual = false, Lean = 2, Lively = 0.4f, ShouldersUp = (0, -1), Place = new(-0.145f, 1.465f, 0.115f), Weapon = (4, -37, 25), Head = Head, Elbows = (Shoulder.Elbows.Left, new(-0.6f, -0.8f, -0.8f)),
        }
        : this).Leaning(handling);

    /// <summary>The same for a body that stands with a butt in its shoulder in a way of its own. How high the muzzle points stays as it is.</summary>
    public PoseWish For(BodyMeasures body, WeaponHandling handling)
    {
        var there = this with { Place = HandShape.ToGodot(body.OnChest(HandShape.ToNum(Place))) };
        if (!IsUsual || body.Aims is not { } own)
        {
            return there;
        }

        // Before it is brought up to the eye the butt lies a little lower.
        return this with
        {
            ChestTurn = own.Turn, Lean = Lean + own.Lean - ((1 - LessForWeight) * handling.LeansMore), ShouldersForward = own.Forward, ShouldersUp = Sighted > 0 ? own.Up : ShouldersUp,
            Place = HandShape.ToGodot(own.Butt) + (handling.ButtIn * Vector3.Right) + (Sighted > 0 ? Vector3.Zero : new Vector3(0, -0.03f, 0.005f)), Weapon = Weapon with { Roll = Weapon.Roll - own.Cant },
            Head = Sighted > 0 ? (own.Head.X, own.Head.Y - (LessForWeight * handling.HeadFurther.Down), own.Head.Z + (LessForWeight * handling.HeadFurther.Over)) : Head,
        };
    }

    /// <summary>The weapon let down as a body has it that has ways of its own.</summary>
    public static PoseWish Of(RestStance own, WeaponHandling handling) => new()
    {
        ChestTurn = own.Turn, Lean = own.Lean, FeetTurn = 0.5f, Lively = 0.45f, ShouldersForward = own.Forward, ShouldersUp = own.Up, Shouldered = true, IsLetDown = true, MostArm = own.Arm,
        Weapon = (own.Weapon.X, own.Weapon.Y, own.Weapon.Z), Place = HandShape.ToGodot(own.Butt) + (handling.ButtIn * Vector3.Right), Elbows = (HandShape.ToGodot(own.Left), HandShape.ToGodot(own.Right)), Head = (0, -2, 0),
    };

    private PoseWish Leaning(WeaponHandling handling) => this with
    {
        Lean = Lean + (Shouldered ? handling.LeansMore : 0),
        Weapon = Weapon with { Up = Weapon.Up + (Shouldered ? 0 : handling.MuzzleRaised) },
        Place = Place + ((Shouldered ? handling.ButtIn : 0) * Vector3.Right),
        Head = Head with { Up = Head.Up - (Sighted * handling.HeadFurther.Down), Roll = Head.Roll + (Sighted * handling.HeadFurther.Over) },
    };

    private static PoseWish Shoulder => new()
    {
        ChestTurn = (8, 65), Lean = 6, FeetTurn = 0.5f, Lively = 0.12f,
        ShouldersForward = (32, 10), ShouldersUp = (0, 8),
        Place = new(-0.13f, 1.5f, 0.06f), Shouldered = true, IsUsual = true,
        Elbows = (new(0.25f, -1f, -0.1f), new(-0.6f, -0.95f, -0.6f)),
    };
}

/// <summary>
/// A pose worked out for one carbine. The turns are in the aim's own directions; places are from the upper chest's joint,
/// in the chest's own directions.
/// </summary>
internal readonly record struct WeaponStance
{
    /// <summary>How far the back leans, all of it from the hip; and then its turn from straight ahead, which it takes bone by bone.</summary>
    public Quaternion Lean { get; init; }

    public Quaternion Turned { get; init; }

    /// <summary>The chest's turn from straight ahead and upright.</summary>
    public Quaternion Chest => Lean * Turned;

    /// <summary>The part of the chest's turn that the feet take.</summary>
    public float FeetTurn { get; init; }

    /// <summary>How much of its own small movements the upper body keeps, 0 to 1.</summary>
    public float Lively { get; init; }

    /// <summary>The carbine's own directions, and its origin from the chest.</summary>
    public Quaternion Weapon { get; init; }

    public Vector3 WeaponAt { get; init; }

    /// <summary>How much the carbine follows the chest's small movements, 0 to 1.</summary>
    public float Hangs { get; init; }

    public Quaternion LeftShoulder { get; init; }

    public Quaternion RightShoulder { get; init; }

    public Vector3 LeftElbow { get; init; }

    public Vector3 RightElbow { get; init; }

    public Quaternion Head { get; init; }

    public float Sighted { get; init; }

    public float Trigger { get; init; }

    /// <summary>Between two stances.</summary>
    public static WeaponStance Between(in WeaponStance from, in WeaponStance to, float part) => new()
    {
        Lean = from.Lean.Slerp(to.Lean, part),
        Turned = from.Turned.Slerp(to.Turned, part),
        FeetTurn = Mathf.Lerp(from.FeetTurn, to.FeetTurn, part),
        Lively = Mathf.Lerp(from.Lively, to.Lively, part),
        Weapon = from.Weapon.Slerp(to.Weapon, part),
        WeaponAt = from.WeaponAt.Lerp(to.WeaponAt, part),
        Hangs = Mathf.Lerp(from.Hangs, to.Hangs, part),
        LeftShoulder = from.LeftShoulder.Slerp(to.LeftShoulder, part),
        RightShoulder = from.RightShoulder.Slerp(to.RightShoulder, part),
        LeftElbow = from.LeftElbow.Lerp(to.LeftElbow, part),
        RightElbow = from.RightElbow.Lerp(to.RightElbow, part),
        Head = from.Head.Slerp(to.Head, part),
        Sighted = Mathf.Lerp(from.Sighted, to.Sighted, part),
        Trigger = Mathf.Lerp(from.Trigger, to.Trigger, part),
    };

    /// <summary>A turn: to the left, then up, then rolled with the top to the right; in degrees.</summary>
    public static Basis Turn(float left, float up, float roll) =>
        new Basis(Vector3.Up, Mathf.DegToRad(left)) * new Basis(Vector3.Right, -Mathf.DegToRad(up)) * new Basis(Vector3.Back, Mathf.DegToRad(roll));
}
