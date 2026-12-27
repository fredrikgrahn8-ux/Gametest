using Godot;

namespace Gametest.Client;

/// <summary>
/// Turns the hips and the legs of one of the two people to where they go (<see cref="Gametest.Rules.Bodies.LegsTurn"/>), and the back again above them, a part by each of its joints, up to the chest,
/// which goes some of the way with them. The arms go with the chest, and the head looks where the movement has it look. It is the first of the skeleton's modifiers: the feet are put on the ground where they then are, and the weapon is held on the back that is turned.
/// </summary>
public partial class LegsTurned : SkeletonModifier3D
{
    private static readonly string[] SpineNames = ["Spine", "Chest", "UpperChest"];
    private static readonly string[] LegNames = ["LeftUpperLeg", "RightUpperLeg"];

    private readonly int[] spine = new int[SpineNames.Length];
    private readonly int[] legs = new int[LegNames.Length];
    private readonly Quaternion[] stood = new Quaternion[SpineNames.Length + LegNames.Length];
    private int hips = -1;
    private int head;

    /// <summary>How far the legs, the hips and the chest are turned, in radians to the left, as Godot has it.</summary>
    internal float Legs { get; private set; }

    internal float Hips { get; private set; }

    internal float Chest { get; private set; }

    /// <summary>What the knees point at, the left and the right, and where that is before a body that goes straight ahead.</summary>
    internal (Node3D Pole, Vector3 Ahead)[] Knees { get; } = new (Node3D, Vector3)[LegNames.Length];

    /// <summary>Says how far, in degrees to the right.</summary>
    internal void Turn(double legsRight, double hipsRight, double chestRight)
    {
        (Legs, Hips, Chest) = (-(float)Mathf.DegToRad(legsRight), -(float)Mathf.DegToRad(hipsRight), -(float)Mathf.DegToRad(chestRight));
        // The chest comes to rest last.
        var turns = Mathf.Abs(Legs) > 1e-4f || Mathf.Abs(Chest) > 1e-4f;
        if (turns || Active)
        {
            for (var i = 0; i < Knees.Length; i++)
            {
                // From the hip's own joint, straight on where the leg goes.
                var (pole, ahead) = Knees[i];
                pole.Position = new Vector3(ahead.X, ahead.Y, 0).Rotated(Vector3.Up, Hips) + new Vector3(0, 0, ahead.Z).Rotated(Vector3.Up, Legs);
            }
        }

        Active = turns;
    }

    /// <summary>How far a joint of the back is turned, the lowest first: from the hips' turn to the chest's in equal parts, and the uppermost has the chest's.</summary>
    internal float Left(int joint, int joints) => ((Hips * (joints - 1 - joint)) + (Chest * (joint + 1))) / joints;

    public override void _ProcessModificationWithDelta(double delta)
    {
        if (GetSkeleton() is { } skeleton)
        {
            Apply(skeleton);
        }
    }

    /// <summary>Turns the bones as they are posed now.</summary>
    internal void Apply(Skeleton3D skeleton)
    {
        if (hips < 0)
        {
            hips = HandShape.Bone(skeleton, "Hips");
            head = HandShape.Bone(skeleton, "Head");
            for (var i = 0; i < spine.Length; i++)
            {
                spine[i] = HandShape.Bone(skeleton, SpineNames[i]);
            }

            for (var i = 0; i < legs.Length; i++)
            {
                legs[i] = HandShape.Bone(skeleton, LegNames[i]);
            }
        }

        var root = skeleton.GetBoneGlobalPose(hips);
        for (var i = 0; i < stood.Length; i++)
        {
            stood[i] = WeaponHands.Global(skeleton, i < spine.Length ? spine[i] : legs[i - spine.Length]);
        }

        // Before anything under it is turned.
        var looks = WeaponHands.Global(skeleton, head);

        // The hips are over the feet as before, whichever way these go.
        var parent = skeleton.GetBoneGlobalPose(skeleton.GetBoneParent(hips));
        skeleton.SetBonePosePosition(hips, parent.AffineInverse() * root.Origin.Rotated(Vector3.Up, Legs));
        WeaponHands.Turn(skeleton, hips, new Quaternion(Vector3.Up, Hips) * root.Basis.Orthonormalized().GetRotationQuaternion());
        for (var i = 0; i < spine.Length; i++)
        {
            WeaponHands.Turn(skeleton, spine[i], new Quaternion(Vector3.Up, Left(i, spine.Length)) * stood[i]);
        }

        WeaponHands.Turn(skeleton, head, looks);
        for (var i = 0; i < legs.Length; i++)
        {
            WeaponHands.Turn(skeleton, legs[i], new Quaternion(Vector3.Up, Legs) * stood[spine.Length + i]);
        }
    }
}
