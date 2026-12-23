using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// A person's eyes and lids, after all else that moves the body: the eyes rest on something near where the head looks and leap from one thing to the next, the upper
/// lids go with them and blink. See <see cref="Gaze"/>, which says when.
/// </summary>
public partial class PersonFace : SkeletonModifier3D
{
    // How much of the eyes' way up and down the lids go with them, and how far down they are when the eyes look down.
    private const float LidFollows = 0.75f;

    private static readonly StringName Turned = "turned";
    private static readonly StringName Shut = "shut";
    private static ulong people;

    private readonly Gaze gaze = new(++people);
    private (int Bone, Quaternion Upright)[] eyes = [];
    private (int Bone, Quaternion Upright)[] lids = [];
    private MeshInstance3D? balls;
    private int head;
    private Quaternion upright;
    private float lidTurn;

    /// <summary>Whether one looks along a sight: the eyes are then still.</summary>
    internal bool Aims { get; set; }

    /// <summary>Puts it on a person's skeleton.</summary>
    internal static PersonFace AddTo(Skeleton3D skeleton, BodyMeasures measures)
    {
        (int, Quaternion) Bone(string name)
        {
            var bone = HandShape.Bone(skeleton, name);
            return (bone, skeleton.GetBoneGlobalRest(bone).Basis.Orthonormalized().GetRotationQuaternion());
        }

        var (head, upright) = Bone("Head");
        var face = new PersonFace
        {
            Name = "Face", head = head, upright = upright, eyes = [Bone("LeftEye"), Bone("RightEye")], lids = [Bone("lid_l"), Bone("lid_r")], lidTurn = measures.LidTurn,
            balls = skeleton.GetNodeOrNull<MeshInstance3D>("Eyes"),
        };
        skeleton.AddChild(face);
        return face;
    }

    /// <summary>Lets it be the last to move the bones, when others have been added.</summary>
    internal void GoLast() => GetParent().MoveChild(this, -1);

    public override void _ProcessModificationWithDelta(double delta)
    {
        if (GetSkeleton() is not { } skeleton)
        {
            return;
        }

        // The model faces +z in the skeleton's own space.
        var turned = skeleton.GetBoneGlobalPose(head).Basis.Orthonormalized().GetRotationQuaternion() * upright.Inverse();
        var looks = skeleton.GlobalBasis.Orthonormalized() * (turned * Vector3.Back);
        var now = gaze.Next((float)delta, Mathf.Atan2(looks.X, looks.Z), Mathf.Asin(Math.Clamp(looks.Y, -1, 1)), Aims);
        var eye = new Quaternion(Vector3.Up, now.Left) * new Quaternion(Vector3.Right, -now.Up);
        var lid = new Quaternion(Vector3.Right, Mathf.Lerp(-LidFollows * now.Up, lidTurn, now.Shut));
        foreach (var (bone, rest) in eyes)
        {
            Turn(skeleton, bone, turned * eye * rest);
        }

        foreach (var (bone, rest) in lids)
        {
            Turn(skeleton, bone, turned * lid * rest);
        }

        // The shade of the lids stays where they are when the ball under them turns.
        balls?.SetInstanceShaderParameter(Turned, new Vector2(now.Left, now.Up));
        balls?.SetInstanceShaderParameter(Shut, now.Shut);
    }

    private static void Turn(Skeleton3D skeleton, int bone, Quaternion wanted)
    {
        var parent = skeleton.GetBoneGlobalPose(skeleton.GetBoneParent(bone)).Basis.Orthonormalized().GetRotationQuaternion();
        skeleton.SetBonePoseRotation(bone, (parent.Inverse() * wanted).Normalized());
    }
}
