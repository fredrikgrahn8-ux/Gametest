using Gametest.Rules.Bodies;
using Godot;
using Num = System.Numerics;

namespace Gametest.Client;

/// <summary>How one finger lies: how far its joints are bent, in degrees, and how far each bone's skin is from the form, in millimetres.</summary>
internal readonly record struct FingerFit(string Name, float[] Bends, float[] FromForm);

/// <summary>
/// One carbine in one body's hands, worked out once and without a frame being drawn: where both wrists are on it, how the
/// fingers have closed on its form, and how the body stands in each pose for the left hand to reach and the eye to come to
/// the sight. The carbine's own coordinates are those of <see cref="HandsCarbine"/>; the poses are described at
/// <see cref="WeaponStance"/>.
/// </summary>
internal sealed class CarbineHold
{
    // The arm is not used to its full length: a straight arm looks broken, and the chest moves a little.
    private const float ArmUsed = 0.96f;

    // Skin and cloth give way under the butt; and at least so much of it lies against the shoulder.
    private const float ButtPressedMetres = 0.01f;
    private const float ButtOnShoulderMetres = 0.022f;

    // How the chest slopes where the butt lies, as measured on the placeholder: a carbine that points down meets it with
    // the lower end.
    private static readonly Vector3 ShoulderSlope = new Vector3(0, 0.57f, 0.82f).Normalized();

    // The right eye from the head's joint, as measured on the placeholder.
    public static readonly Vector3 RightEye = new(-0.034f, 0.1f, 0.095f);

    /// <summary>How much longer than it is the neck may be drawn to bring the eye to the sight.</summary>
    public const float NeckStretch = 1.3f;

    // How far the outer joints of a thumb that is laid on something may be bent.
    private static readonly float[] ThumbBends = [0.05f, 0.3f, 0.6f];

    // The parts of the carbine that a hand can reach are within this of its point.
    private const float NearHandMetres = 0.16f;

    // The carbine's own axes, as Godot's humanoid sees them when it is held level and straight ahead.
    private static readonly Basis Level = new(Vector3.Back, Vector3.Up, Vector3.Left);

    private readonly Skeleton3D skeleton;
    private readonly HandsCarbine carbine;
    private readonly HandShape right;
    private readonly HandShape left;
    private readonly int chest;
    private readonly int neck;
    private readonly int head;

    // The right hand's fingers with the forefinger along the side, and that finger on the trigger; and its turns at the root.
    private readonly float[][] rightFingers;
    private readonly float[] onTrigger;
    private readonly Quaternion alongTurn;
    private readonly Quaternion triggerTurn;
    private readonly float[][] leftFingers;
    private readonly Quaternion rightThumb;
    private readonly Quaternion leftThumb;
    private readonly WeaponStance[] stances;

    /// <summary>Settles both palms on the carbine, closes the fingers, and works out each pose.</summary>
    public CarbineHold(Skeleton3D skeleton, HandShape right, HandShape left, HandsCarbine carbine)
    {
        (this.skeleton, this.right, this.left, this.carbine) = (skeleton, right, left, carbine);
        (chest, neck, head) = (skeleton.FindBone("UpperChest"), skeleton.FindBone("Neck"), skeleton.FindBone("Head"));

        // The right hand round the grip: the palm at its right and rear, the fingers round the front. The knuckles are a little
        // to the right of the wrist, so that the web of the thumb is behind the grip, and a little up from square to the
        // grip, which spares the wrist.
        const float turned = 0.1f;
        var raised = carbine.Handling.FingersUp;
        var down = carbine.GripDown;
        var forward = Num.Vector3.Normalize(Num.Vector3.Cross(Num.Vector3.UnitZ, down));
        var (sin, cos) = MathF.SinCos(turned);
        var fingers = (cos * forward) + (sin * Num.Vector3.UnitZ) - (raised * down);
        var palm = (sin * forward) - (cos * Num.Vector3.UnitZ);
        var grip = carbine.Near(carbine.Grip, NearHandMetres, "grip");
        RightWrist = right.Settle(carbine.Grip + (carbine.Handling.GripLower * down), fingers, palm, grip);
        // On the grip alone: the magazine and the guard are near enough to stop a finger that would go past them.
        rightFingers = right.Close(RightWrist, grip);
        (rightThumb, rightFingers[HandShape.Thumb]) = LayThumb(right, RightWrist, carbine.Near(carbine.Grip, NearHandMetres));

        // The hand leans with the grip; the forefinger does not: along the side it points a little up, out of the guard.
        var lean = MathF.Atan2(-down.X, -down.Y) - raised;
        alongTurn = new Quaternion(Vector3.Forward, lean + carbine.Handling.ForefingerUp);
        var (least, most) = carbine.Handling.ForefingerIn;
        rightFingers[HandShape.Forefinger] = right.CloseOne(
            HandShape.Forefinger, RightWrist, carbine.Near(carbine.Grip, NearHandMetres), alongTurn, [least, 0, 0], [most, 0.12f, 0.1f]);
        (triggerTurn, onTrigger) = OnTrigger(lean);

        // The left hand under the handguard, from its left: the fingers up its right side and the thumb up its left.
        const float across = 0.95f;
        const float tipped = 0.3f;
        (sin, cos) = MathF.SinCos(across);
        var guard = carbine.Near(carbine.Support, NearHandMetres);
        LeftWrist = left.Settle(
            carbine.Support, new Num.Vector3(cos, 0, sin), new Num.Vector3(0, MathF.Cos(tipped), MathF.Sin(tipped)), guard);
        leftFingers = left.Close(LeftWrist, guard);
        (leftThumb, leftFingers[HandShape.Thumb]) = LayThumb(left, LeftWrist, guard);

        stances = [.. Enum.GetValues<HoldPose>().Select(pose => WorkOut(PoseWish.Of(pose).With(carbine.Handling)))];
    }

    /// <summary>The right hand on the carbine, in its coordinates.</summary>
    public Limb RightWrist { get; }

    /// <summary>The left hand.</summary>
    public Limb LeftWrist { get; }

    /// <summary>The foremost point of the sight's line for the eye.</summary>
    public Vector3 EyeBehindSight => new(carbine.SightRear - carbine.EyeRelief, carbine.SightLine.Y, 0);

    /// <summary>How near the sight that is, in metres.</summary>
    public float EyeRelief => carbine.EyeRelief;

    /// <summary>The frozen points that the palms hold.</summary>
    public (Num.Vector3 Right, Num.Vector3 Left) Points => (carbine.Grip, carbine.Support);

    public WeaponStance this[HoldPose pose] => stances[(int)pose];

    /// <summary>Bends the skeleton's fingers, the right forefinger so much on the trigger, from 0 to 1.</summary>
    public void Bend(float trigger)
    {
        right.Bend(skeleton, rightFingers, rightThumb, alongTurn);
        if (trigger > 0)
        {
            var along = rightFingers[HandShape.Forefinger];
            right.BendOne(
                skeleton, HandShape.Forefinger, [Mathf.Lerp(along[0], onTrigger[0], trigger), Mathf.Lerp(along[1], onTrigger[1], trigger), Mathf.Lerp(along[2], onTrigger[2], trigger)],
                alongTurn.Slerp(triggerTurn, trigger));
        }

        left.Bend(skeleton, leftFingers, leftThumb, Quaternion.Identity);
    }

    /// <summary>How each finger lies on the form, for the check: the right hand's, with the forefinger on the trigger last, and the left's.</summary>
    public (IReadOnlyList<FingerFit> Right, IReadOnlyList<FingerFit> Left) Fit()
    {
        var (atGrip, atGuard) = (carbine.Near(carbine.Grip, NearHandMetres), carbine.Near(carbine.Support, NearHandMetres));
        FingerFit Of(HandShape hand, Limb wrist, IReadOnlyList<Num.Vector3> form, int finger, float[] bends, Quaternion root) => new(
            HandShape.Names[finger], [.. bends.Select(b => Mathf.RadToDeg(b))],
            [.. hand.FromForm(finger, wrist, form, carbine.IsWithin, root, bends).Select(m => m * 1000)]);
        Quaternion Root(int finger, Quaternion thumb, Quaternion forefinger) => finger switch
        {
            HandShape.Thumb => thumb,
            HandShape.Forefinger => forefinger,
            _ => Quaternion.Identity,
        };
        return (
            [
                .. rightFingers.Select((bends, i) => Of(right, RightWrist, atGrip, i, bends, Root(i, rightThumb, alongTurn))),
                Of(right, RightWrist, atGrip, HandShape.Forefinger, onTrigger, triggerTurn) with { Name = "Trigger" },
            ],
            [.. leftFingers.Select((bends, i) => Of(left, LeftWrist, atGuard, i, bends, Root(i, leftThumb, Quaternion.Identity)))]);
    }

    /// <summary>
    /// The thumb laid on the form. It is not closed as the fingers are: it comes from the side, and what it does at its root says
    /// most. Of the ways that it can lie the one is taken where its two outer bones are nearest the form without going into it,
    /// and among those as good the one that bends it least.
    /// </summary>
    private (Quaternion Turn, float[] Bends) LayThumb(HandShape hand, Limb wrist, IReadOnlyList<Num.Vector3> form)
    {
        const float unwilling = 0.004f;
        const float into = 12f;
        var ways =
            from inward in Enumerable.Range(-3, 9).Select(i => 0.15f * i)
            from over in Enumerable.Range(-4, 9).Select(i => 0.15f * i)
            from bend in ThumbBends
            select (Turn: new Quaternion(Vector3.Back, inward) * new Quaternion(Vector3.Up, over), Bends: new[] { 0f, bend, bend }, Moved: Math.Abs(inward) + Math.Abs(over) + bend);
        var best = ways.MinBy(Cost);
        return (best.Turn, best.Bends);

        float Cost((Quaternion Turn, float[] Bends, float Moved) way)
        {
            var from = hand.FromForm(HandShape.Thumb, wrist, form, carbine.IsWithin, way.Turn, way.Bends, samples: 3);
            // The first bone is the ball of the thumb, whose flesh gives way.
            return (into * Math.Max(-from[0] - 0.006f, 0)) + from.Skip(1).Sum(m => m < 0 ? -into * m : m) + (unwilling * way.Moved);
        }
    }

    /// <summary>
    /// The forefinger bent round the trigger, turned at its root so that it goes through the guard with as much room as it can
    /// have.
    /// </summary>
    private (Quaternion Turn, float[] Bends) OnTrigger(float lean)
    {
        var trigger = carbine.Near(carbine.Grip, NearHandMetres, "trigger");
        var others = carbine.Near(carbine.Grip, NearHandMetres, but: "trigger");
        return Enumerable.Range(-3, 10)
            .Select(i =>
            {
                var turn = new Quaternion(Vector3.Forward, lean + (0.04f * i));
                return (turn, bends: right.CloseOne(HandShape.Forefinger, RightWrist, trigger, turn, [0.05f, 0.25f, 0.85f], [0.3f, 0.65f, 1.5f]));
            })
            .MaxBy(t => right.FromForm(HandShape.Forefinger, RightWrist, others, carbine.IsWithin, t.turn, t.bends).Min());
    }

    /// <summary>A pose for this carbine: the chest turned until the left hand reaches, and the carbine against it.</summary>
    private WeaponStance WorkOut(PoseWish wish)
    {
        var chestAt = skeleton.GetBoneGlobalRest(chest).Origin;
        var aimed = WeaponStance.Turn(wish.Weapon.Left, wish.Weapon.Up, wish.Weapon.Roll) * Level;
        var headTurn = WeaponStance.Turn(0, wish.Head.Up, wish.Head.Roll);
        var shoulders = (
            Left: new Basis(Vector3.Up, -Mathf.DegToRad(wish.ShouldersForward.Left)) * new Basis(Vector3.Back, Mathf.DegToRad(wish.ShouldersUp.Left)),
            Right: new Basis(Vector3.Up, Mathf.DegToRad(wish.ShouldersForward.Right)) * new Basis(Vector3.Back, -Mathf.DegToRad(wish.ShouldersUp.Right)));

        Basis ChestAt(double turn) => WeaponStance.Turn(0, -wish.Lean, 0) * new Basis(Vector3.Up, (float)-turn);

        // The carbine's origin from the chest's joint, in the aim's directions.
        Vector3 WeaponAt(Basis turned)
        {
            var place = turned * (wish.Place - chestAt);
            if (!wish.Shouldered)
            {
                return place - (aimed * HandShape.ToGodot(carbine.Grip));
            }

            // As high in the shoulder as brings the sight's line, when level, to the eye: the neck bends to the side for it,
            // and a neck that bends far reaches less high.
            var neckAt = turned * (skeleton.GetBoneGlobalRest(neck).Origin - chestAt);
            var eye = headTurn * RightEye;
            var reach = NeckStretch * skeleton.GetBoneRest(head).Origin.Length();
            var aside = Math.Min(new Vector2(place.X - eye.X - neckAt.X, wish.HeadForward).Length(), 0.95f * reach);
            var rise = MathF.Sqrt((reach * reach) - (aside * aside));
            var (lower, upper) = carbine.ButtEnds;
            var plate = Math.Clamp(place.Y - (neckAt.Y + rise + eye.Y - carbine.SightLine.Y), lower + ButtOnShoulderMetres, upper - ButtOnShoulderMetres);
            var at = place - (aimed * new Vector3(carbine.Butt.X, plate, 0));
            var slope = turned * ShoulderSlope;
            // Only what lies against the shoulder and not what stands over it.
            var into = new[] { lower, plate }.Max(end => (place - (at + (aimed * new Vector3(carbine.Butt.X, end, 0)))).Dot(slope));
            return at + ((into - ButtPressedMetres) * slope);
        }

        Vector3 ShoulderAt(Basis turned, Basis drawn, HandShape arm)
        {
            var root = skeleton.GetBoneGlobalRest(arm.Shoulder);
            return turned * (root.Origin - chestAt + (drawn * (skeleton.GetBoneGlobalRest(arm.UpperArm).Origin - root.Origin)));
        }

        double Stretch(double turn)
        {
            var turned = ChestAt(turn);
            var wrist = WeaponAt(turned) + (aimed * HandShape.ToGodot(LeftWrist.At));
            return wrist.DistanceTo(ShoulderAt(turned, shoulders.Left, left));
        }

        var least = WeaponHold.LeastTurn(
            Stretch, ArmUsed * left.ArmLength, Mathf.DegToRad(wish.ChestTurn.Least), Mathf.DegToRad(wish.ChestTurn.Most));
        var standing = ChestAt(least);
        var at = WeaponAt(standing);
        Vector3 Elbow(HandShape arm, Limb wrist, Basis drawn, Vector3 asked) => HandShape.ToGodot(WeaponHold.Elbow(
            HandShape.ToNum(ShoulderAt(standing, drawn, arm)), HandShape.ToNum(at + (aimed * HandShape.ToGodot(wrist.At))),
            skeleton.GetBoneRest(arm.LowerArm).Origin.Length(), skeleton.GetBoneRest(arm.Hand).Origin.Length(),
            HandShape.ToNum(asked), HandShape.ToNum(aimed * HandShape.ToGodot(wrist.Y))));
        return new WeaponStance
        {
            Chest = standing.GetRotationQuaternion(),
            FeetTurn = (float)least * wish.FeetTurn,
            Weapon = aimed.GetRotationQuaternion(),
            WeaponAt = standing.Inverse() * at,
            Hangs = wish.Shouldered ? 0.1f : 1,
            LeftShoulder = shoulders.Left.GetRotationQuaternion(),
            RightShoulder = shoulders.Right.GetRotationQuaternion(),
            LeftElbow = Elbow(left, LeftWrist, shoulders.Left, wish.Elbows.Left),
            RightElbow = Elbow(right, RightWrist, shoulders.Right, wish.Elbows.Right),
            Head = headTurn.GetRotationQuaternion(),
            Sighted = wish.Sighted,
            Trigger = wish.Trigger,
        };
    }
}
