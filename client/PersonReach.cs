using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>A hand's palm somewhere in the world: where, which way the fingers go and which way the palm faces.</summary>
internal readonly record struct PalmAt(Vector3 At, Vector3 Fingers, Vector3 Palm);

/// <summary>
/// What a person does with back, head and hands beside the weapon (<see cref="WeaponHands"/>), as three skeleton modifiers. The first, before the weapon's, bends the back and turns the head. The second, after them, says where
/// the hands go: to a tool, or to a place in the world; Godot's <see cref="TwoBoneIK3D"/> bends the arms; and the third lays the hands and puts the tool in them. All of it is by weights that go from 0 to 1, so that nothing begins
/// or ends with a leap, and what the weights say nothing of is left as it was.
/// </summary>
public partial class PersonReach : SkeletonModifier3D
{
    private enum Part
    {
        Back,
        Reach,
        Lay,
    }

    // The arm is not used to its full length.
    private const float ArmUsed = 0.97f;

    // The head turns no farther than this from the chest, to the side and up and down.
    private const float MostAside = 1.15f;
    private const float MostUp = 0.75f;

    private Part part;
    private PersonReach first = null!;
    private PlaceholderBody body = null!;
    private WeaponHands weapon = null!;
    private TwoBoneIK3D arms = null!;
    private HandShape[] hands = [];
    private Node3D[] targets = [];
    private Node3D[] poles = [];
    private int[] spine = [];
    private int neck;
    private int head;
    private HandOn[] open = [];
    private readonly Quaternion[] wrists = new Quaternion[2];
    private readonly float[] strength = new float[2];
    private Transform3D toolAt;

    /// <summary>How far the back is bent forward from upright and how far to the right, how far the chest is turned to the left, and how much of the clip's own back is left out; degrees, and 0 to 1.</summary>
    internal (float Lean, float Right, float Left, float Own) Back { get; set; }

    /// <summary>How far the shoulders are drawn up, in degrees.</summary>
    internal float Shrug { get; set; }

    /// <summary>What the head turns to, in the world, and how much it does.</summary>
    internal (Vector3 At, float Weight) Sees { get; set; }

    /// <summary>How the head is turned beside that, to the left and up, in degrees.</summary>
    internal (float Left, float Up) Looks { get; set; }

    /// <summary>The tool's node, which is put where the hands are; and how the hands hold it. Null for none.</summary>
    internal (Node3D Node, ToolHold Hold)? Tool { get; set; }

    /// <summary>Where the tool is when both hands work with it, in the world, and how much they do; else it hangs in the right hand.</summary>
    internal (Transform3D At, float Weight) Works { get; set; }

    /// <summary>Where the bare palms are, the right and the left, how much, and how bent their fingers are.</summary>
    internal (PalmAt At, float Weight, float Bent)[] Palms { get; } = new (PalmAt, float, float)[2];

    /// <summary>Where the head and the hands were last drawn, in the world: the skeleton itself has its animated pose back by then.</summary>
    internal (Transform3D Head, Transform3D Right, Transform3D Left) Drawn { get; private set; }

    /// <summary>Where the middle of the chest was last drawn, as the skeleton itself has it: where that stands now it is now, and somebody who jogs is eight centimetres on by the next picture.</summary>
    internal Vector3 Chest { get; private set; }

    /// <summary>The body's hands.</summary>
    internal (HandShape Right, HandShape Left) Hands => (hands[0], hands[1]);

    /// <summary>Puts the modifiers on the body's skeleton, round the weapon's, which are there already.</summary>
    internal static PersonReach AddTo(PlaceholderBody body, WeaponHands weapon)
    {
        var skeleton = body.Skeleton ?? throw new InvalidOperationException("the body is not ready");
        int Bone(string name) => HandShape.Bone(skeleton, name);
        var reach = new PersonReach
        {
            Name = "Back", part = Part.Back, body = body, weapon = weapon, hands = [new HandShape(skeleton, "Right", body.Who.Measures), new HandShape(skeleton, "Left", body.Who.Measures)],
            spine = [Bone("Spine"), Bone("Chest"), Bone("UpperChest")], neck = Bone("Neck"), head = Bone("Head"),
        };
        reach.first = reach;
        reach.open = [PersonTools.Open(reach.hands[0], 0), PersonTools.Open(reach.hands[1], 0)];
        skeleton.AddChild(reach);
        skeleton.MoveChild(reach, weapon.GetIndex());
        skeleton.AddChild(new PersonReach { Name = "Reach", part = Part.Reach, first = reach });
        reach.arms = new TwoBoneIK3D { Name = "ReachArms", Active = false, SettingCount = 2 };
        skeleton.AddChild(reach.arms);
        skeleton.AddChild(new PersonReach { Name = "Lay", part = Part.Lay, first = reach });
        reach.targets = [new Node3D { Name = "RightReach" }, new Node3D { Name = "LeftReach" }];
        reach.poles = [new Node3D { Name = "RightReachPole" }, new Node3D { Name = "LeftReachPole" }];
        for (var i = 0; i < 2; i++)
        {
            skeleton.AddChild(reach.targets[i]);
            skeleton.AddChild(reach.poles[i]);
            var side = i == 0 ? "Right" : "Left";
            reach.arms.SetRootBoneName(i, $"{side}UpperArm");
            reach.arms.SetMiddleBoneName(i, $"{side}LowerArm");
            reach.arms.SetEndBoneName(i, $"{side}Hand");
            reach.arms.SetTargetNode(i, reach.arms.GetPathTo(reach.targets[i]));
            reach.arms.SetPoleNode(i, reach.arms.GetPathTo(reach.poles[i]));
            reach.arms.SetPoleDirection(i, SecondaryDirection.MinusZ);
        }

        body.Face?.GoLast();
        return reach;
    }

    public override void _ProcessModificationWithDelta(double delta)
    {
        if (GetSkeleton() is not { } skeleton)
        {
            return;
        }

        switch (part)
        {
            case Part.Back:
                Bend(skeleton);
                break;
            case Part.Reach:
                first.Reach(skeleton);
                break;
            default:
                first.Lay(skeleton);
                break;
        }
    }

    /// <summary>The back from the hip, the chest a part more by each bone, the shoulders, and the head after what it sees.</summary>
    private void Bend(Skeleton3D skeleton)
    {
        var level = WeaponHands.Global(skeleton, head);
        var leans = new Quaternion(Vector3.Back, Mathf.DegToRad(Back.Right)) * new Quaternion(Vector3.Right, Mathf.DegToRad(Back.Lean));
        for (var i = 0; i < spine.Length; i++)
        {
            // The spine's bones are not turned at rest.
            var own = i == 0 ? WeaponHands.Global(skeleton, spine[i]).Slerp(Quaternion.Identity, Back.Own) : skeleton.GetBonePoseRotation(spine[i]).Slerp(Quaternion.Identity, Back.Own);
            var side = new Quaternion(Vector3.Up, Mathf.DegToRad(Back.Left) / spine.Length);
            if (i == 0)
            {
                WeaponHands.Turn(skeleton, spine[i], leans * side * own);
            }
            else
            {
                skeleton.SetBonePoseRotation(spine[i], side * own);
            }
        }

        if (Shrug > 0)
        {
            for (var i = 0; i < 2; i++)
            {
                WeaponHands.Turn(skeleton, hands[i].Shoulder, new Quaternion(i == 0 ? Vector3.Forward : Vector3.Back, Mathf.DegToRad(Shrug)) * WeaponHands.Global(skeleton, hands[i].Shoulder));
            }
        }

        // The head keeps to where it was, whatever the back does, but for what it turns to.
        var chest = WeaponHands.Global(skeleton, spine[^1]);
        var straight = new Quaternion(Vector3.Up, Mathf.DegToRad(Looks.Left)) * level.Slerp(Quaternion.Identity, Back.Own) * new Quaternion(Vector3.Right, -Mathf.DegToRad(Looks.Up));
        if (Sees.Weight > 0)
        {
            var to = skeleton.GlobalTransform.AffineInverse() * Sees.At - skeleton.GetBoneGlobalPose(head).Origin - new Vector3(0, 0.08f, 0);
            var aside = Math.Clamp(Mathf.Atan2(to.X, to.Z), -MostAside, MostAside);
            var up = Math.Clamp(Mathf.Atan2(to.Y, new Vector2(to.X, to.Z).Length()), -MostUp, MostUp);
            straight = straight.Slerp(new Quaternion(Vector3.Up, aside) * new Quaternion(Vector3.Right, -up), Sees.Weight);
        }

        WeaponHands.Turn(skeleton, neck, chest.Slerp(straight, 0.5f));
        WeaponHands.Turn(skeleton, head, straight);
    }

    /// <summary>Where the wrists go, from where they are now.</summary>
    private void Reach(Skeleton3D skeleton)
    {
        var from = skeleton.GlobalTransform.AffineInverse();
        for (var i = 0; i < 2; i++)
        {
            strength[i] = 0;
        }

        if (Tool is { } tool)
        {
            var hand = skeleton.GetBoneGlobalPose(hands[0].Hand).Orthonormalized();
            var hangs = hand * Placed(tool.Hold.Right.Wrist).AffineInverse();
            toolAt = hangs;
            if (Works.Weight > 0)
            {
                var part = Mathf.SmoothStep(0, 1, Works.Weight);
                var works = (from * Works.At).Orthonormalized();
                // What the right arm cannot reach, the tool is nearer.
                var shoulder = skeleton.GetBoneGlobalPose(hands[0].UpperArm).Origin;
                var wrist = works * HandShape.ToGodot(tool.Hold.Right.Wrist.At);
                works.Origin += shoulder + (wrist - shoulder).LimitLength(hands[0].ArmLength * ArmUsed) - wrist;
                toolAt = hangs.InterpolateWith(works, part);
                Aim(skeleton, 0, toolAt * Placed(tool.Hold.Right.Wrist), 1);
                Aim(skeleton, 1, toolAt * Placed(tool.Hold.Left.Wrist), part);
            }
        }

        for (var i = 0; i < 2; i++)
        {
            var (at, weight, _) = Palms[i];
            if (weight > 0)
            {
                var facing = Limb.Facing(HandShape.ToNum(from * at.At), HandShape.ToNum(from.Basis * at.Palm), HandShape.ToNum(from.Basis * at.Fingers));
                Aim(skeleton, i, Placed(facing) * Placed(open[i].Wrist), Mathf.SmoothStep(0, 1, weight));
            }
        }

        var any = strength[0] > 0 || strength[1] > 0;
        if (arms.Active != any)
        {
            arms.Active = any;
        }

        for (var i = 0; i < 2 && any; i++)
        {
            if (strength[i] <= 0)
            {
                Aim(skeleton, i, skeleton.GetBoneGlobalPose(hands[i].Hand).Orthonormalized(), 0);
            }
        }
    }

    /// <summary>Tells the arm's IK where a wrist is to be, so much of the way from where it is; and keeps the elbow where it was as far as it is not moved.</summary>
    private void Aim(Skeleton3D skeleton, int which, Transform3D wrist, float weight)
    {
        var arm = hands[which];
        var (shoulder, elbow, now) = (skeleton.GetBoneGlobalPose(arm.UpperArm).Origin, skeleton.GetBoneGlobalPose(arm.LowerArm).Origin, skeleton.GetBoneGlobalPose(arm.Hand).Orthonormalized());
        var at = now.Origin.Lerp(wrist.Origin, weight);
        targets[which].Position = at;
        wrists[which] = now.Basis.GetRotationQuaternion().Slerp(wrist.Basis.GetRotationQuaternion(), weight).Normalized();
        var was = (elbow - shoulder.Lerp(now.Origin, 0.5f)).Normalized();
        var side = which == 0 ? -1 : 1;
        var wish = new Vector3(0.6f * side, -0.8f, -0.35f);
        poles[which].Position = shoulder.Lerp(at, 0.5f) + (0.6f * was.Lerp(wish.Normalized(), weight).Normalized());
        strength[which] = Math.Max(strength[which], weight);
    }

    /// <summary>The hands on the arms that the IK has bent, their fingers, and the tool in them.</summary>
    private void Lay(Skeleton3D skeleton)
    {
        for (var i = 0; i < 2; i++)
        {
            if (strength[i] > 0)
            {
                WeaponHands.SetHand(skeleton, hands[i], wrists[i]);
            }
        }

        if (Tool is { } tool)
        {
            hands[0].Bend(skeleton, tool.Hold.Right.Fingers, tool.Hold.Right.Thumb, Quaternion.Identity);
            if (Works.Weight > 0.5f)
            {
                hands[1].Bend(skeleton, tool.Hold.Left.Fingers, tool.Hold.Left.Thumb, Quaternion.Identity);
            }

            // Where the arm did not come all the way, the tool is in the hand all the same.
            tool.Node.GlobalTransform = skeleton.GlobalTransform * skeleton.GetBoneGlobalPose(hands[0].Hand).Orthonormalized() * Placed(tool.Hold.Right.Wrist).AffineInverse();
        }

        for (var i = 0; i < 2; i++)
        {
            if (Palms[i].Weight > 0.4f)
            {
                var laid = PersonTools.Open(hands[i], Palms[i].Bent);
                hands[i].Bend(skeleton, laid.Fingers, laid.Thumb, Quaternion.Identity);
            }
        }

        weapon.Sling(skeleton);
        var world = skeleton.GlobalTransform;
        Drawn = (world * skeleton.GetBoneGlobalPose(head), world * skeleton.GetBoneGlobalPose(hands[0].Hand), world * skeleton.GetBoneGlobalPose(hands[1].Hand));
        Chest = PlaceholderBody.ChestOf(skeleton, spine[^1]);
    }

    private static Transform3D Placed(in Limb limb) => new(new Basis(HandShape.ToGodot(limb.X), HandShape.ToGodot(limb.Y), HandShape.ToGodot(limb.Z)), HandShape.ToGodot(limb.At));
}
