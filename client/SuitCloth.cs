using Gametest.Rules.Bodies;
using Godot;
using Num = System.Numerics;

namespace Gametest.Client;

/// <summary>
/// Moves what hangs loose on a suit: the skirt of a coat, in strips of two bones each, and the bag. The skirt hangs down whichever way the hips lean, is pushed out by the legs that are behind it, is carried by the wind and by how
/// fast its wearer goes, and swings a little before it is still: <see cref="SkirtCloth"/> reckons where its strips are, and here they are read from the skeleton and written to it. Who comes to be seen, or is put somewhere else, has it
/// at rest at once. And where an elbow, a knee or a hip is bent it gives the cloth the shape that it lies in there.
/// </summary>
public partial class SuitCloth : SkeletonModifier3D
{
    /// <summary>The bones that a stiff collar and the gaiter in it bend by. They are not moved here but where the head is put to the sight (<see cref="WeaponHands"/>).</summary>
    internal const string Collar = "collar";
    internal const string Gaiter = "gaiter";

    private const float LongestStep = 1f / 30;

    // How much of the hips' lean it does not follow, on who stands.
    private const float Upright = 0.85f;
    private const float FloorGap = 0.02f;

    // How soon who stops stands, and who sets off does not: about as soon as the legs have come to where they stand.
    private const float StandsSeconds = 0.3f;

    private static readonly string[] Sides = ["Left", "Right"];

    // Along a leg from the hip to the knee and on to the ankle: where the bag feels it, how thick it is there with what is worn on it, and how much thicker before the body.
    private static readonly (bool Shin, float At, float Radius, float More)[] Leg =
    [
        (false, 0.12f, 0.098f, 0.03f), (false, 0.25f, 0.098f, 0.03f), (false, 0.38f, 0.097f, 0.03f), (false, 0.50f, 0.095f, 0), (false, 0.62f, 0.093f, 0), (false, 0.74f, 0.090f, 0), (false, 0.86f, 0.087f, 0), (false, 0.97f, 0.085f, 0),
        (true, 0.12f, 0.083f, 0.015f), (true, 0.27f, 0.081f, 0.015f), (true, 0.42f, 0.078f, 0.015f), (true, 0.57f, 0.075f, 0.015f), (true, 0.72f, 0.070f, 0.015f), (true, 0.87f, 0.066f, 0.015f),
    ];

    private readonly List<Joint> joints = [];
    private readonly int[] legBones = new int[6];
    private readonly SkirtLeg[] legs = new SkirtLeg[2];
    private Skirt? skirt;
    private Bag? bag;
    private Basis hipsRest;
    private int hips = -1;
    private Vector3 last;
    private Vector3 speed;
    private bool begun;
    private float stands;

    /// <summary>Whose suit it is.</summary>
    internal PlaceholderBody? Body { get; init; }

    /// <summary>The wind in the world, in metres a second.</summary>
    public Vector3 Wind { get; set; }

    /// <summary>Whether a bone is the suit's own, as the tools name them: of what hangs loose, or round its neck.</summary>
    internal static bool IsOwn(string bone) => bone.StartsWith("skirt_", StringComparison.Ordinal) || bone is "bag" or Collar or Gaiter;

    /// <summary>
    /// Takes up what hangs loose of the suit whose coat it is, and of the one whose bag it is, by their words, which their bones' names begin with; null where there is none. To be called when a suit has been changed, and it forgets the
    /// shapes of parts that are no more.
    /// </summary>
    internal void TakeUp(Skeleton3D skeleton, string? coat, string? pack)
    {
        joints.RemoveAll(j => !j.IsThere);
        hips = skeleton.FindBone("Hips");
        var root = skeleton.GetBoneGlobalRest(hips);
        hipsRest = root.Basis;
        skirt = Skirt.Of(skeleton, coat, root);
        bag = skeleton.FindBone($"{pack}_bag") is var held and >= 0 ? new Bag(skeleton, held, root) : null;
        for (var side = 0; side < 2; side++)
        {
            legBones[side * 3] = skeleton.FindBone($"{Sides[side]}UpperLeg");
            legBones[(side * 3) + 1] = skeleton.FindBone($"{Sides[side]}LowerLeg");
            legBones[(side * 3) + 2] = skeleton.FindBone($"{Sides[side]}Foot");
        }

        begun = false;
    }

    /// <summary>Takes up the shapes that a part has at bent joints.</summary>
    internal void Shape(Skeleton3D skeleton, MeshInstance3D part, IReadOnlyList<SuitBend> bends)
    {
        foreach (var bend in bends)
        {
            if (part.FindBlendShapeByName(bend.Shape) is var shape and >= 0)
            {
                joints.Add(new Joint(skeleton, part, shape, bend));
            }
        }
    }

    public override void _EnterTree()
    {
        begun = false;
        GetParent<Skeleton3D>().SkeletonUpdated += Follow;
    }

    public override void _ExitTree() => GetParent<Skeleton3D>().SkeletonUpdated -= Follow;

    public override void _ProcessModificationWithDelta(double delta)
    {
        if ((skirt is null && bag is null) || GetSkeleton() is not { } skeleton)
        {
            return;
        }

        if (!skeleton.IsVisibleInTree() || Away(skeleton) > PersonLevels.ClothMetres)
        {
            begun = false;
            return;
        }

        var step = Mathf.Clamp((float)delta, 0, LongestStep);
        var pose = skeleton.GetBoneGlobalPose(hips);
        var lean = pose.Basis * hipsRest.Inverse();
        var hang = Righted(lean);
        var air = Air(skeleton, pose.Origin, (float)delta);
        var turn = hang.GetRotationQuaternion();
        for (var side = 0; side < 2; side++)
        {
            legs[side] = new SkirtLeg(At(side * 3), At((side * 3) + 1), At((side * 3) + 2));
        }

        stands = Mathf.MoveToward(stands, Body is { StandsStill: true } ? 1 : 0, begun ? step / StandsSeconds : 1);
        var slant = Body?.Turned is { } turned ? turned.Legs - turned.Hips : 0;
        skirt?.Move(skeleton, pose, new SkirtMoment(legs[0], legs[1], new Num.Quaternion(turn.X, turn.Y, turn.Z, turn.W), HandShape.ToNum(air), FloorGap, slant, stands), step, !begun);
        bag?.Move(skeleton, pose, hang, legs, air, step, begun);
        begun = true;

        Num.Vector3 At(int bone) => HandShape.ToNum(skeleton.GetBoneGlobalPose(legBones[bone]).Origin);
    }

    /// <summary>The shapes at the joints, when all that moves the bones has done so: the hands are laid on a weapon after the cloth has been moved, and an arm is then bent in another way than the clip has it.</summary>
    private void Follow()
    {
        var skeleton = GetParent<Skeleton3D>();
        // Only the nearest form has them.
        if (joints.Count > 0 && Away(skeleton) < PersonLevels.NearMetres + 1)
        {
            joints.ForEach(j => j.Follow(skeleton));
        }
    }

    private float Away(Skeleton3D skeleton) => GetViewport().GetCamera3D() is { } camera ? camera.GlobalPosition.DistanceTo(skeleton.GlobalPosition) : 0;

    /// <summary>The hips' turn without most of their lean.</summary>
    private static Basis Righted(Basis lean)
    {
        var up = lean * Vector3.Up;
        var axis = up.Cross(Vector3.Up);
        var sine = axis.Length();
        return sine < 1e-4f ? lean : new Basis(axis / sine, Mathf.Atan2(sine, up.Y) * Upright * (float)LooseCloth.Hangs(up.Y)) * lean;
    }

    /// <summary>The air that the cloth meets, in the skeleton's space: the wind, less how fast the wearer goes. Who has been put somewhere else has not gone there: for him it begins anew.</summary>
    private Vector3 Air(Skeleton3D skeleton, Vector3 at, float delta)
    {
        var here = skeleton.GlobalTransform * at;
        begun = begun && !LooseCloth.IsLeap(here.DistanceTo(last));
        if (!begun)
        {
            speed = Vector3.Zero;
        }
        else if (delta > 0)
        {
            speed = speed.Lerp(((here - last) / delta).LimitLength((float)LooseCloth.MostAir), Mathf.Min(8 * delta, 1));
        }

        last = here;
        return (skeleton.GlobalBasis.Inverse() * (Wind - new Vector3(speed.X, speed.Y * 0.5f, speed.Z))).LimitLength((float)LooseCloth.MostAir);
    }

    /// <summary>A shape of one part, and the joint that it follows.</summary>
    private sealed class Joint
    {
        // Less of a change than this is not seen, and is not told.
        private const float Seen = 0.01f;

        private readonly MeshInstance3D part;
        private readonly int shape;
        private readonly SuitBend bend;
        private readonly int above;
        private readonly int joint;
        private readonly int below;
        private readonly Vector3 hang;
        private float told = -1;

        public Joint(Skeleton3D skeleton, MeshInstance3D part, int shape, SuitBend bend)
        {
            (this.part, this.shape, this.bend) = (part, shape, bend);
            var side = bend.Shape[^1] == 'l' ? "Left" : "Right";
            var limb = bend.Shape[..^2] switch
            {
                "elbow" => (side + "UpperArm", side + "LowerArm", side + "Hand"),
                "knee" => (side + "UpperLeg", side + "LowerLeg", side + "Foot"),
                "hip" => ("Hips", side + "UpperLeg", side + "LowerLeg"),
                _ => throw new FormatException($"there is no joint for the shape '{bend.Shape}'"),
            };
            (above, joint, below) = (skeleton.FindBone(limb.Item1), skeleton.FindBone(limb.Item2), skeleton.FindBone(limb.Item3));
            // A thigh is bent from straight down, and not from the way to the middle of the hips.
            hang = limb.Item1 == "Hips" ? skeleton.GetBoneGlobalRest(above).Basis.Inverse() * Vector3.Down : Vector3.Zero;
        }

        public bool IsThere => GodotObject.IsInstanceValid(part);

        public void Follow(Skeleton3D skeleton)
        {
            if (!IsThere || !part.IsVisibleInTree())
            {
                return;
            }

            var from = skeleton.GetBoneGlobalPose(above);
            var at = skeleton.GetBoneGlobalPose(joint).Origin;
            var before = hang == Vector3.Zero ? at - from.Origin : from.Basis * hang;
            var much = (float)bend.At(Mathf.RadToDeg(before.AngleTo(skeleton.GetBoneGlobalPose(below).Origin - at)));
            if (Mathf.Abs(much - told) > Seen)
            {
                part.SetBlendShapeValue(shape, told = much);
            }
        }
    }

    /// <summary>The bones of a skirt's strips, and where they are.</summary>
    private sealed class Skirt
    {
        private readonly (int Upper, int Lower)[] bones;
        private readonly Transform3D[] rests;
        private readonly (Basis Upper, Basis Lower)[] turns;
        private readonly Num.Vector3[] held;
        private readonly SkirtCloth cloth;

        private Skirt(Skeleton3D skeleton, List<(int Upper, int Lower)> strips, Transform3D root)
        {
            bones = [.. strips];
            held = new Num.Vector3[bones.Length];
            rests = [.. strips.Select(s => skeleton.GetBoneRest(s.Upper))];
            turns = [.. strips.Select(s => (skeleton.GetBoneGlobalRest(s.Upper).Basis, skeleton.GetBoneGlobalRest(s.Lower).Basis))];
            cloth = new SkirtCloth(
                [.. strips.Select(s =>
                {
                    var (upper, lower) = (skeleton.GetBoneGlobalRest(s.Upper), skeleton.GetBoneGlobalRest(s.Lower));
                    // The lower half is as long as the upper one, along its own bone.
                    return new SkirtStrip(HandShape.ToNum(upper.Origin), HandShape.ToNum(lower.Origin), HandShape.ToNum(lower.Origin + (lower.Basis.Y.Normalized() * upper.Origin.DistanceTo(lower.Origin))));
                })],
                HandShape.ToNum(root.Origin));
        }

        /// <summary>The skirt of a coat by its word; null where it has none.</summary>
        public static Skirt? Of(Skeleton3D skeleton, string? coat, Transform3D root)
        {
            var strips = new List<(int, int)>();
            while (skeleton.FindBone($"{coat}_skirt_{strips.Count}_0") is var upper and >= 0)
            {
                strips.Add((upper, skeleton.FindBone($"{coat}_skirt_{strips.Count}_1")));
            }

            return strips.Count == 0 ? null : new Skirt(skeleton, strips, root);
        }

        public void Move(Skeleton3D skeleton, Transform3D pose, in SkirtMoment now, float step, bool isNew)
        {
            for (var i = 0; i < bones.Length; i++)
            {
                held[i] = HandShape.ToNum(pose * rests[i].Origin);
            }

            cloth.Move(held, now, step, isNew);
            for (var i = 0; i < bones.Length; i++)
            {
                var (upper, lower) = cloth.Turns(i);
                var above = To(upper) * turns[i].Upper;
                skeleton.SetBonePoseRotation(bones[i].Upper, (pose.Basis.Inverse() * above).Orthonormalized().GetRotationQuaternion());
                skeleton.SetBonePoseRotation(bones[i].Lower, (above.Inverse() * To(lower) * turns[i].Lower).Orthonormalized().GetRotationQuaternion());
            }

            static Basis To(Num.Quaternion turn) => new(new Quaternion(turn.X, turn.Y, turn.Z, turn.W));
        }
    }

    /// <summary>The bag: it hangs from one bone, swings out from the body and back, and lies outside the legs.</summary>
    private sealed class Bag
    {
        private const float Half = 0.085f;
        private const float Thick = 0.062f;
        private const float Long = 0.25f;

        // How much of what lifts cloth lifts it.
        private const float Lifted = 0.25f;
        private const float Spare = 0.15f;

        private readonly int bone;
        private readonly Transform3D rest;
        private readonly Vector3 outward;
        private readonly Vector3 axis;
        private readonly float across;
        private readonly float restAngle;
        private float angle;
        private float rate;
        private float beat;

        public Bag(Skeleton3D skeleton, int bone, Transform3D root)
        {
            this.bone = bone;
            rest = skeleton.GetBoneRest(bone);
            var whole = root * rest;
            var out_ = whole.Origin - root.Origin;
            outward = new Vector3(out_.X, 0, out_.Z).Normalized();
            axis = Vector3.Down.Cross(outward);
            across = Mathf.Lerp(0.1f, 1, Mathf.SmoothStep(0, 0.4f, outward.Z));
            angle = restAngle = Mathf.Atan2(whole.Basis.Y.Dot(outward), -whole.Basis.Y.Y);
            beat = (out_.X * 9) + (out_.Z * 13);
        }

        public void Move(Skeleton3D skeleton, Transform3D pose, Basis hang, SkirtLeg[] legs, Vector3 air, float step, bool begun)
        {
            var from = pose * rest.Origin;
            var (o, down, side) = (hang * outward, hang * Vector3.Down, hang * axis);
            var stays = restAngle - 0.10f;
            var least = stays;
            foreach (var leg in legs)
            {
                foreach (var (shin, at, radius, more) in Leg)
                {
                    var to = HandShape.ToGodot(shin ? Num.Vector3.Lerp(leg.Knee, leg.Ankle, at) : Num.Vector3.Lerp(leg.Hip, leg.Knee, at)) - from;
                    least = Mathf.Max(least, (float)LooseCloth.Clear((to.Dot(o), to.Dot(down), Math.Max(Mathf.Abs(to.Dot(side)) - Half, 0)), radius + (more * across) + Thick, Long, stays));
                }
            }

            least += Spare * across * Mathf.SmoothStep(0.03f, 0.33f, least - restAngle);
            var strong = air.Length();
            // Added up a frame at a time: the pace changes with the air, and must not change what has been.
            beat = (beat + (step * (2.3f + (0.25f * strong)))) % Mathf.Tau;
            var goal = Mathf.Max(restAngle + ((float)LooseCloth.Lift(air.Dot(o), strong, Mathf.Sin(beat)) * Lifted), least);
            var (now, goes) = begun ? LooseCloth.Swing(angle, rate, goal, restAngle, least, step) : (goal, 0);
            (angle, rate) = ((float)now, (float)goes);
            var turned = new Basis(side, angle - restAngle) * hang * (skeleton.GetBoneGlobalRest(skeleton.GetBoneParent(bone)).Basis * rest.Basis);
            skeleton.SetBonePoseRotation(bone, (pose.Basis.Inverse() * turned).Orthonormalized().GetRotationQuaternion());
        }
    }
}
