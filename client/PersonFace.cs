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

    // The ways of the face that make_person.py has given the nearest form.
    private static readonly string[] Ways = ["strains", "braces", "aims"];

    // How soon the face changes, and how far from straight ahead the eyes go to something.
    private const float ChangesIn = 0.35f;
    private const float Reaches = 0.5f;

    // How much of their own small leaps the eyes keep when they are on something.
    private const float Restless = 0.35f;

    private static readonly StringName Turned = "turned";
    private static readonly StringName Shut = "shut";
    private static ulong people;

    private readonly Gaze gaze = new(++people);
    private (int Bone, Quaternion Upright)[] eyes = [];
    private (int Bone, Quaternion Upright)[] lids = [];
    private MeshInstance3D? balls;
    private MeshInstance3D? skin;
    private int[] ways = [];
    private readonly float[] shown = new float[Ways.Length];
    private int head;
    private Quaternion upright;
    private float lidTurn;

    /// <summary>Whether one looks along a sight: the eyes are then still.</summary>
    internal bool Aims { get; set; }

    /// <summary>What the eyes are on, in the world, while it is within their reach; null when they go where they like.</summary>
    internal Vector3? Near { get; set; }

    /// <summary>How hard one strains, and how much one holds the face against cold and rain, from 0 to 1. The face goes there over a moment, and what is asked of it is small: it is a tension and no grimace.</summary>
    internal (float Strains, float Braces) Feels { get; set; }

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
            balls = skeleton.GetNodeOrNull<MeshInstance3D>("Eyes"), skin = skeleton.GetNodeOrNull<MeshInstance3D>("Head"),
        };
        face.ways = [.. Ways.Select(way => face.skin?.FindBlendShapeByName(way) ?? -1)];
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
        if (Near is { } place && !Aims)
        {
            var to = (skeleton.GlobalBasis.Orthonormalized() * new Basis(turned)).Inverse() * (place - (skeleton.GlobalTransform * skeleton.GetBoneGlobalPose(eyes[0].Bone).Origin));
            var (left, up) = (Mathf.Atan2(to.X, to.Z), Mathf.Atan2(to.Y, new Vector2(to.X, to.Z).Length()));
            if (Math.Abs(left) < Reaches && Math.Abs(up) < Reaches)
            {
                now = now with { Left = left + (Restless * now.Left), Up = up + (Restless * now.Up) };
            }
        }

        Set((float)delta);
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

    private void Set(float delta)
    {
        Span<float> wanted = [Feels.Strains, Feels.Braces * (1 - (0.6f * Feels.Strains)), Aims ? 1 : 0];
        for (var i = 0; i < ways.Length; i++)
        {
            var now = Mathf.Lerp(shown[i], wanted[i], 1 - Mathf.Exp(-delta / ChangesIn));
            if (ways[i] >= 0 && Math.Abs(now - shown[i]) > 1e-4f)
            {
                skin!.SetBlendShapeValue(ways[i], now);
            }

            shown[i] = now;
        }
    }

    private static void Turn(Skeleton3D skeleton, int bone, Quaternion wanted)
    {
        var parent = skeleton.GetBoneGlobalPose(skeleton.GetBoneParent(bone)).Basis.Orthonormalized().GetRotationQuaternion();
        skeleton.SetBonePoseRotation(bone, (parent.Inverse() * wanted).Normalized());
    }
}
