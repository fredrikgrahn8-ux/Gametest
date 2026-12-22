using Gametest.Rules.Bodies;
using Godot;
using Num = System.Numerics;

namespace Gametest.Client;

/// <summary>How well one hand holds.</summary>
/// <param name="FromPointMm">From the palm's skin to the frozen point, in millimetres.</param>
/// <param name="ArmUsed">How much of the arm's length is used; 1 is a straight arm.</param>
/// <param name="WristDegrees">How far the hand is bent from the forearm.</param>
internal readonly record struct HandHold(float FromPointMm, float ArmUsed, float WristDegrees);

/// <summary>How well both hands hold the carbine, and, aiming, how far the eye is from the sight's line in millimetres.</summary>
internal readonly record struct WeaponHeld(HandHold Right, HandHold Left, float EyeMm);

/// <summary>
/// Puts a carbine in the hands of the placeholder's body, as two skeleton modifiers round Godot's <see cref="TwoBoneIK3D"/>,
/// after the body's own.
/// <para>
/// The first (<see cref="lead"/> null) runs on the animated pose with the feet on the ground: it turns the spine, the
/// shoulders, the neck and the head as the pose asks, puts the carbine where the pose has it against the chest, and each
/// arm's target at the wrist of a hand whose palm lies on the frozen point. The IK bends the arms. The second turns the
/// hands to the carbine, takes half of a hand's twist up in the forearm, and bends the fingers, which have been closed on
/// the form itself once for each carbine.
/// </para>
/// <para>
/// So the carbine is never moved to the hands: a pose places it, and the hands follow it, whatever its measures are.
/// Only when aiming it moves a little in the shoulder, so that the sight's line meets the eye.
/// </para>
/// </summary>
public partial class WeaponHands : SkeletonModifier3D
{
    // How long it takes to go from one pose to another.
    private const double ChangeSeconds = 0.45;

    // How much of its movement the upper body keeps from the animation while it holds the carbine.
    private const float Liveliness = 0.45f;

    // The arm is not used to its full length: a straight arm looks broken, and the chest moves a little.
    private const float ArmUsed = 0.96f;

    // Skin and cloth give way under the butt.
    private const float ButtPressedMetres = 0.008f;

    // The butt plate's middle under the bore, and how far from it the shoulder may be, up and down: still on the plate.
    private const float ButtMiddle = -0.02f;
    private const float ButtSlide = 0.04f;

    // The plate's lower and upper end under and over the bore, and how the chest slopes where it lies, as measured on the
    // placeholder: a carbine that points down meets it with the lower end.
    private static readonly float[] ButtEnds = [-0.075f, 0.034f];
    private static readonly Vector3 ShoulderSlope = new Vector3(0, 0.57f, 0.82f).Normalized();

    // The right eye from the head's joint, as measured on the placeholder; and how near the rear end of the sight's tube
    // it comes, which is this far behind the frozen point over the middle of the receiver.
    private static readonly Vector3 RightEye = new(-0.034f, 0.1f, 0.095f);
    private const float SightBehindMetres = 0.051f;
    private const float EyeReliefMetres = 0.06f;

    // How much longer than it is the neck may be drawn to bring the eye to the sight.
    private const float NeckStretch = 1.3f;

    // How far the carbine may move in the shoulder for the sight to come to the eye.
    private const float SettleMetres = 0.025f;

    // The parts of the carbine that a hand can reach are within this of its point.
    private const float NearHandMetres = 0.16f;

    // The turns of the thumbs at their roots; see HandShape.Close.
    private static readonly Quaternion RightThumb = new(Vector3.Back, 0.35f);
    private static readonly Quaternion LeftThumb = new(Vector3.Back, 0.1f);

    // The carbine's own axes, as Godot's humanoid sees them when it is held level and straight ahead.
    private static readonly Basis Level = new(Vector3.Back, Vector3.Up, Vector3.Left);

    private static readonly string[] SpineNames = ["Spine", "Chest", "UpperChest"];

    private readonly WeaponStance[] stances = new WeaponStance[Enum.GetValues<HoldPose>().Length];
    private WeaponHands? lead;
    private PlaceholderBody body = null!;
    private Node3D weapon = null!;
    private HandShape right = null!;
    private HandShape left = null!;
    private TwoBoneIK3D arms = null!;
    private Node3D[] targets = [];
    private Node3D[] poles = [];
    private int[] spine = [];
    private int neck;
    private int head;

    // The hands on the carbine, in its own coordinates, and their fingers.
    private Limb rightWrist;
    private Limb leftWrist;
    private float[][] rightFingers = [];
    private float[][] leftFingers = [];
    // The forefinger along the side and on the trigger: how it is bent, and how it is turned at its root.
    private float[] fingerAlong = [];
    private float[] fingerOnTrigger = [];
    private Quaternion alongTurn = Quaternion.Identity;
    private Quaternion triggerTurn = Quaternion.Identity;
    private HandsCarbine? held;

    private WeaponStance from;
    private WeaponStance now;
    private HoldPose pose = HoldPose.AtRest;
    private double changed = 1;
    private Transform3D weaponNow = Transform3D.Identity;
    private float eyeMiss;

    /// <summary>How the figure holds the carbine; another is gone to over a moment.</summary>
    internal HoldPose Pose
    {
        get => pose;
        set
        {
            if (value != pose)
            {
                pose = value;
                from = now;
                changed = 0;
            }
        }
    }

    /// <summary>How much the figure walks, 0 to 1: its feet then point where it goes.</summary>
    internal float Walking { get; set; }

    /// <summary>Puts the modifiers on the body's skeleton; the carbine is a child of <paramref name="weapon"/>, which is moved.</summary>
    internal static WeaponHands AddTo(PlaceholderBody body, Node3D weapon)
    {
        var skeleton = body.Skeleton ?? throw new InvalidOperationException("the body is not ready");
        var hands = new WeaponHands
        {
            Name = "WeaponHands",
            body = body,
            weapon = weapon,
            right = new HandShape(skeleton, "Right"),
            left = new HandShape(skeleton, "Left"),
            spine = [.. SpineNames.Select(name => skeleton.FindBone(name))],
            neck = skeleton.FindBone("Neck"),
            head = skeleton.FindBone("Head"),
            Active = false,
        };
        hands.arms = new TwoBoneIK3D { Name = "Arms", Active = false };
        skeleton.AddChild(hands);
        skeleton.AddChild(hands.arms);
        skeleton.AddChild(new WeaponHands { Name = "WeaponFingers", lead = hands, Active = false });
        hands.arms.SettingCount = 2;
        hands.targets = [new Node3D { Name = "RightWrist" }, new Node3D { Name = "LeftWrist" }];
        hands.poles = [new Node3D { Name = "RightElbowPole" }, new Node3D { Name = "LeftElbowPole" }];
        for (var i = 0; i < 2; i++)
        {
            skeleton.AddChild(hands.targets[i]);
            skeleton.AddChild(hands.poles[i]);
            var side = i == 0 ? "Right" : "Left";
            hands.arms.SetRootBoneName(i, $"{side}UpperArm");
            hands.arms.SetMiddleBoneName(i, $"{side}LowerArm");
            hands.arms.SetEndBoneName(i, $"{side}Hand");
            hands.arms.SetTargetNode(i, hands.arms.GetPathTo(hands.targets[i]));
            hands.arms.SetPoleNode(i, hands.arms.GetPathTo(hands.poles[i]));
            // The elbow's point is at the lower arm's -z in this skeleton.
            hands.arms.SetPoleDirection(i, SecondaryDirection.MinusZ);
        }

        return hands;
    }

    /// <summary>
    /// Takes this carbine in the hands: settles both palms on it, closes the fingers, and works out each pose for it.
    /// </summary>
    internal void Take(HandsCarbine carbine)
    {
        held = carbine;
        var skeleton = GetSkeleton();
        TakeGrip(carbine);
        TakeSupport(carbine);
        foreach (var asked in Enum.GetValues<HoldPose>())
        {
            stances[(int)asked] = WorkOut(skeleton, carbine, PoseWish.Of(asked));
        }

        // The poses have moved: what is shown goes there at once.
        now = from = stances[(int)pose];
        changed = 1;
        foreach (var modifier in skeleton.GetChildren().OfType<SkeletonModifier3D>().Where(m => m is WeaponHands || m == arms))
        {
            modifier.Active = true;
        }
    }

    /// <summary>Shows the pose at once, without the way there.</summary>
    internal void Hurry() => changed = 1;

    /// <summary>How well the carbine is held, as last drawn. The skeleton itself has its animated pose back by then.</summary>
    internal WeaponHeld Held { get; private set; }

    public override void _ProcessModificationWithDelta(double delta)
    {
        if (GetSkeleton() is not { } skeleton)
        {
            return;
        }

        if (lead is null)
        {
            Pass(delta);
            Stand(skeleton);
        }
        else
        {
            lead.TurnHands(skeleton);
        }
    }

    /// <summary>The right hand round the grip: the palm at its right and rear, the fingers round the front.</summary>
    private void TakeGrip(HandsCarbine carbine)
    {
        // The knuckles are a little to the right of the wrist, so that the web of the thumb is behind the grip.
        const float turned = 0.3f;
        var down = carbine.GripDown;
        var forward = Num.Vector3.Normalize(Num.Vector3.Cross(Num.Vector3.UnitZ, down));
        var (sin, cos) = MathF.SinCos(turned);
        var fingers = (cos * forward) + (sin * Num.Vector3.UnitZ);
        var palm = (sin * forward) - (cos * Num.Vector3.UnitZ);
        var near = carbine.Near(carbine.Grip, NearHandMetres);
        rightWrist = right.Settle(carbine.Grip, fingers, palm, carbine.Near(carbine.Grip, NearHandMetres, "grip"));
        rightFingers = right.Close(rightWrist, near, RightThumb);
        // The hand leans with the grip; the forefinger does not: along the side it points a little up, out of the guard.
        var lean = MathF.Atan2(-down.X, -down.Y);
        alongTurn = new Quaternion(Vector3.Forward, lean + 0.32f);
        triggerTurn = new Quaternion(Vector3.Forward, lean);
        fingerAlong = right.CloseOne(HandShape.Forefinger, rightWrist, near, alongTurn, [-0.05f, 0, 0], [0.12f, 0.12f, 0.1f]);
        fingerOnTrigger = right.CloseOne(
            HandShape.Forefinger, rightWrist, carbine.Near(carbine.Grip, NearHandMetres, "trigger"), triggerTurn, [0.05f, 0.25f, 0.85f], [0.3f, 0.65f, 1.5f]);
    }

    /// <summary>The left hand under the handguard, from its left: the fingers up its right side and the thumb up its left.</summary>
    private void TakeSupport(HandsCarbine carbine)
    {
        const float across = 0.85f;
        const float tipped = 0.3f;
        var (sin, cos) = MathF.SinCos(across);
        var fingers = new Num.Vector3(cos, 0, sin);
        var palm = new Num.Vector3(0, MathF.Cos(tipped), MathF.Sin(tipped));
        var near = carbine.Near(carbine.Support, NearHandMetres);
        leftWrist = left.Settle(carbine.Support, fingers, palm, near);
        leftFingers = left.Close(leftWrist, near, LeftThumb);
    }

    /// <summary>A pose for this carbine: the chest turned until the left hand reaches, and the carbine against it.</summary>
    private WeaponStance WorkOut(Skeleton3D skeleton, HandsCarbine carbine, PoseWish wish)
    {
        var chestAt = skeleton.GetBoneGlobalRest(spine[^1]).Origin;
        var aimed = WeaponStance.Turn(wish.Weapon.Left, wish.Weapon.Up, wish.Weapon.Roll) * Level;
        var headTurn = WeaponStance.Turn(0, wish.Head.Up, wish.Head.Roll);
        var shoulders = (
            Left: new Basis(Vector3.Up, -Mathf.DegToRad(wish.ShouldersForward.Left)) * new Basis(Vector3.Back, Mathf.DegToRad(wish.ShouldersUp.Left)),
            Right: new Basis(Vector3.Up, Mathf.DegToRad(wish.ShouldersForward.Right)) * new Basis(Vector3.Back, -Mathf.DegToRad(wish.ShouldersUp.Right)));

        Basis ChestAt(double turn) => WeaponStance.Turn(0, -wish.Lean, 0) * new Basis(Vector3.Up, (float)-turn);

        // The carbine's origin from the chest's joint, in the aim's directions.
        Vector3 WeaponAt(Basis chest)
        {
            var place = chest * (wish.Place - chestAt);
            if (!wish.Shouldered)
            {
                return place - (aimed * HandShape.ToGodot(carbine.Grip));
            }

            // As high in the shoulder as brings the sight's line, when level, to the eye: the neck bends to the side for it,
            // and a neck that bends far reaches less high.
            var neckAt = chest * (skeleton.GetBoneGlobalRest(neck).Origin - chestAt);
            var eye = headTurn * RightEye;
            var reach = NeckStretch * skeleton.GetBoneRest(head).Origin.Length();
            var aside = Math.Min(Math.Abs(place.X - eye.X - neckAt.X), 0.9f * reach);
            var rise = 0.95f * MathF.Sqrt((reach * reach) - (aside * aside));
            var plate = Math.Clamp(place.Y - (neckAt.Y + rise + eye.Y - carbine.SightLine.Y), ButtMiddle - ButtSlide, ButtMiddle + ButtSlide);
            var at = place - (aimed * new Vector3(carbine.Butt.X, plate, 0));
            var slope = chest * ShoulderSlope;
            var into = ButtEnds.Max(end => (place - (at + (aimed * new Vector3(carbine.Butt.X, end, 0)))).Dot(slope));
            return at + ((into - ButtPressedMetres) * slope);
        }

        Vector3 ShoulderAt(Basis chest, Basis drawn, HandShape arm)
        {
            var root = skeleton.GetBoneGlobalRest(arm.Shoulder);
            return chest * (root.Origin - chestAt + (drawn * (skeleton.GetBoneGlobalRest(arm.UpperArm).Origin - root.Origin)));
        }

        double Stretch(double turn)
        {
            var chest = ChestAt(turn);
            var wrist = WeaponAt(chest) + (aimed * HandShape.ToGodot(leftWrist.At));
            return wrist.DistanceTo(ShoulderAt(chest, shoulders.Left, left));
        }

        var turned = WeaponHold.LeastTurn(
            Stretch, ArmUsed * left.ArmLength, Mathf.DegToRad(wish.ChestTurn.Least), Mathf.DegToRad(wish.ChestTurn.Most));
        var standing = ChestAt(turned);
        var at = WeaponAt(standing);
        Vector3 Elbow(HandShape arm, Limb wrist, Basis drawn, Vector3 asked) => HandShape.ToGodot(WeaponHold.Elbow(
            HandShape.ToNum(ShoulderAt(standing, drawn, arm)), HandShape.ToNum(at + (aimed * HandShape.ToGodot(wrist.At))),
            skeleton.GetBoneRest(arm.LowerArm).Origin.Length(), skeleton.GetBoneRest(arm.Hand).Origin.Length(),
            HandShape.ToNum(asked), HandShape.ToNum(aimed * HandShape.ToGodot(wrist.Y))));
        return new WeaponStance
        {
            Chest = standing.GetRotationQuaternion(),
            FeetTurn = (float)turned * wish.FeetTurn,
            Weapon = aimed.GetRotationQuaternion(),
            WeaponAt = standing.Inverse() * at,
            Hangs = wish.Shouldered ? 0.1f : 1,
            LeftShoulder = shoulders.Left.GetRotationQuaternion(),
            RightShoulder = shoulders.Right.GetRotationQuaternion(),
            LeftElbow = Elbow(left, leftWrist, shoulders.Left, wish.Elbows.Left),
            RightElbow = Elbow(right, rightWrist, shoulders.Right, wish.Elbows.Right),
            Head = headTurn.GetRotationQuaternion(),
            Sighted = wish.Sighted,
            Trigger = wish.Trigger,
        };
    }

    /// <summary>Goes on toward the pose asked for.</summary>
    private void Pass(double delta)
    {
        changed = Math.Min(changed + (delta / ChangeSeconds), 1);
        now = WeaponStance.Between(from, stances[(int)pose], (float)Mathf.SmoothStep(0, 1, changed));
        // When the feet stand to the right of the aim, the whole body does; the carbine still points where the figure faces.
        body.Rotation = new Vector3(0, -FeetTurnNow, 0);
    }

    private float FeetTurnNow => now.FeetTurn * (1 - Walking);

    /// <summary>The first pass: the upper body, the carbine, and where the arms go.</summary>
    private void Stand(Skeleton3D skeleton)
    {
        // From the aim's directions to the skeleton's, whose feet stand turned.
        var aim = new Quaternion(Vector3.Up, FeetTurnNow);
        var wanted = aim * now.Chest;
        var chest = Quaternion.Identity;
        for (var i = 0; i < spine.Length; i++)
        {
            // The spine's bones are not turned at rest. Each turns a part more than the one under it.
            var animated = skeleton.GetBoneGlobalPose(spine[i]).Basis.GetRotationQuaternion();
            chest = Quaternion.Identity.Slerp(wanted, (i + 1f) / spine.Length) * Quaternion.Identity.Slerp(animated, Liveliness);
            Turn(skeleton, spine[i], chest);
        }

        var chestAt = skeleton.GetBoneGlobalPose(spine[^1]).Origin;
        var follows = Quaternion.Identity.Slerp(chest * wanted.Inverse(), now.Hangs);
        weaponNow = new Transform3D(new Basis(follows * aim * now.Weapon), chestAt + (chest * now.WeaponAt));
        PlaceHead(skeleton, aim);
        weapon.GlobalTransform = skeleton.GlobalTransform * weaponNow;

        Turn(skeleton, right.Shoulder, chest * now.RightShoulder * Rest(skeleton, right.Shoulder));
        Turn(skeleton, left.Shoulder, chest * now.LeftShoulder * Rest(skeleton, left.Shoulder));
        PlaceArm(skeleton, 0, right, rightWrist, aim * now.RightElbow);
        PlaceArm(skeleton, 1, left, leftWrist, aim * now.LeftElbow);
    }

    private void PlaceArm(Skeleton3D skeleton, int which, HandShape arm, Limb wrist, Vector3 elbow)
    {
        var shoulder = skeleton.GetBoneGlobalPose(arm.UpperArm).Origin;
        var target = weaponNow * HandShape.ToGodot(wrist.At);
        targets[which].Position = target;
        poles[which].Position = shoulder.Lerp(target, 0.5f) + elbow.Normalized();
    }

    /// <summary>The head looks where the carbine is to point; aiming, it comes down to the sight with the neck.</summary>
    private void PlaceHead(Skeleton3D skeleton, Quaternion aim)
    {
        var looks = aim * now.Head;
        var root = skeleton.GetBoneGlobalPose(neck).Origin;
        var upright = skeleton.GetBoneRest(head).Origin;

        // Without the sight the neck goes half as far as the head.
        var chest = skeleton.GetBoneGlobalPose(spine[^1]).Basis.GetRotationQuaternion();
        var bent = chest.Slerp(looks, 0.5f);
        var at = root + (bent * upright);
        var eye = looks * RightEye;
        if (now.Sighted > 0)
        {
            var line = weaponNow * new Vector3(held!.SightLine.X - SightBehindMetres - EyeReliefMetres, held.SightLine.Y, 0);
            var ahead = weaponNow.Basis.X;
            var sighted = HandShape.ToGodot(WeaponHold.HeadBehindSight(
                HandShape.ToNum(root), upright.Length(), upright.Length() * NeckStretch, HandShape.ToNum(line), HandShape.ToNum(ahead), HandShape.ToNum(eye)));
            at = at.Lerp(sighted, now.Sighted);
            var off = at + eye - line;
            var beside = off - (off.Dot(ahead) * ahead);
            // What is left, because the figure breathes and no two carbines are alike, the carbine moves in the shoulder.
            var moved = beside.LimitLength(SettleMetres) * now.Sighted;
            weaponNow.Origin += moved;
            eyeMiss = (beside - moved).Length();
        }

        // The neck is turned the shortest way onto the head's place, and drawn out to it.
        var toward = at - root;
        var onto = new Quaternion((bent * upright).Normalized(), toward.Normalized()) * bent;
        Turn(skeleton, neck, onto);
        skeleton.SetBonePosePosition(head, onto.Inverse() * toward);
        Turn(skeleton, head, looks);
    }

    /// <summary>The second pass: the hands' turn on the arms that the IK has bent, and the fingers.</summary>
    private void TurnHands(Skeleton3D skeleton)
    {
        TurnHand(skeleton, right, rightWrist);
        TurnHand(skeleton, left, leftWrist);
        var fingers = rightFingers.ToArray();
        fingers[HandShape.Forefinger] = [.. fingerAlong.Zip(fingerOnTrigger, (along, on) => Mathf.Lerp(along, on, now.Trigger))];
        right.Bend(skeleton, fingers, RightThumb, alongTurn.Slerp(triggerTurn, now.Trigger));
        left.Bend(skeleton, leftFingers, LeftThumb, Quaternion.Identity);
        Held = new WeaponHeld(HowHeld(skeleton, right, held!.Grip), HowHeld(skeleton, left, held.Support), eyeMiss * 1000);
    }

    private HandHold HowHeld(Skeleton3D skeleton, HandShape arm, Num.Vector3 point)
    {
        var hand = skeleton.GetBoneGlobalPose(arm.Hand);
        var palm = weaponNow.AffineInverse() * (hand * HandShape.ToGodot(arm.PalmMiddle));
        return new HandHold(
            palm.DistanceTo(HandShape.ToGodot(point)) * 1000,
            skeleton.GetBoneGlobalPose(arm.UpperArm).Origin.DistanceTo(hand.Origin) / arm.ArmLength,
            Mathf.RadToDeg(skeleton.GetBoneGlobalPose(arm.LowerArm).Basis.Y.AngleTo(hand.Basis.Y)));
    }

    private void TurnHand(Skeleton3D skeleton, HandShape arm, Limb wrist)
    {
        var wanted = (weaponNow.Basis * new Basis(HandShape.ToGodot(wrist.X), HandShape.ToGodot(wrist.Y), HandShape.ToGodot(wrist.Z)))
            .Orthonormalized().GetRotationQuaternion();
        var forearm = skeleton.GetBoneGlobalPose(arm.LowerArm).Basis.Orthonormalized().GetRotationQuaternion();
        var at = skeleton.GetBoneGlobalPose(arm.Hand).Origin;

        // The part of the hand's turn that is about the forearm's own length: an arm twists between the elbow and the wrist.
        var turned = forearm.Inverse() * wanted * skeleton.GetBoneRest(arm.Hand).Basis.GetRotationQuaternion().Inverse();
        var twist = 2 * MathF.Atan2(turned.Y, turned.W);
        Turn(skeleton, arm.LowerArm, forearm * new Quaternion(Vector3.Up, Mathf.Wrap(twist, -Mathf.Pi, Mathf.Pi) / 2));
        Turn(skeleton, arm.Hand, wanted);
        // The wrist is a little beside the forearm's axis, and stays where the IK put it.
        skeleton.SetBonePosePosition(arm.Hand, skeleton.GetBoneGlobalPose(arm.LowerArm).AffineInverse() * at);
    }

    /// <summary>Turns a bone so that it stands like this in the skeleton's space.</summary>
    private static void Turn(Skeleton3D skeleton, int bone, Quaternion turned)
    {
        var parent = skeleton.GetBoneGlobalPose(skeleton.GetBoneParent(bone)).Basis.Orthonormalized().GetRotationQuaternion();
        skeleton.SetBonePoseRotation(bone, (parent.Inverse() * turned).Normalized());
    }

    private static Quaternion Rest(Skeleton3D skeleton, int bone) => skeleton.GetBoneGlobalRest(bone).Basis.Orthonormalized().GetRotationQuaternion();
}
