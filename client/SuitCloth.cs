using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Moves what hangs loose on a suit: the skirt of a coat, in strips of two bones each, and the bag. Each strip hangs down whichever way the hips lean, is pushed out by
/// the leg that is behind it, is carried by the wind and by how fast its wearer goes, and swings a little before it is still. It is worked out and not simulated: a leg
/// never goes through the cloth, whatever the frames do. How far it may go is reckoned in <see cref="LooseCloth"/>. Who comes to be seen, or is put somewhere else, has it at rest at once. And where an elbow, a knee or a hip is bent it gives the cloth the shape that it lies in there.
/// </summary>
public partial class SuitCloth : SkeletonModifier3D
{
    private const float LongestStep = 1f / 30;

    // How much of the hips' lean it does not follow, on who stands.
    private const float Upright = 0.85f;

    // How much of a strip's angle the ones beside it take over.
    private const float Beside = 0.35f;
    private const float FloorGap = 0.02f;

    // Farther out than this no leg lifts the cloth: it slips aside, and the knee comes out between the two fronts.
    private const float LiftMost = 1.25f;
    private const float AsideMost = 0.85f;

    // So much farther than a leg asks for the cloth is lifted, once it is lifted well out.
    private const float LiftSpare = 0.15f;

    // A leg swings forward and back: so much of what is spared for that is spared at the sides, or the skirt would stand out like a bell. Behind, the lower half alone has all of it, for the shin: the upper one would stand out over the seat.
    private const float AtSides = 0.1f;

    private static readonly string[] Sides = ["Left", "Right"];

    // Along a leg from the hip to the knee and on to the ankle: where it is felt, how thick it is there with what is worn on it, and how much thicker before and behind, where trousers and a boot's shaft stand out as it is bent.
    private static readonly (bool Shin, float At, float Radius, float More)[] Leg =
    [
        (false, 0.12f, 0.098f, 0.03f), (false, 0.25f, 0.098f, 0.03f), (false, 0.38f, 0.097f, 0.03f), (false, 0.50f, 0.095f, 0), (false, 0.62f, 0.093f, 0), (false, 0.74f, 0.090f, 0), (false, 0.86f, 0.087f, 0), (false, 0.97f, 0.085f, 0),
        (true, 0.12f, 0.083f, 0.015f), (true, 0.27f, 0.081f, 0.015f), (true, 0.42f, 0.078f, 0.015f), (true, 0.57f, 0.075f, 0.015f), (true, 0.72f, 0.070f, 0.015f), (true, 0.87f, 0.066f, 0.015f),
    ];

    private readonly List<Strip> strips = [];
    private readonly List<Joint> joints = [];
    private readonly int[] legBones = new int[6];
    private readonly Vector3[] legs = new Vector3[2 * Leg.Length];
    private Basis hipsRest;
    private int hips = -1;
    private Vector3 last;
    private Vector3 speed;
    private bool begun;

    /// <summary>The wind in the world, in metres a second.</summary>
    public Vector3 Wind { get; set; }

    /// <summary>Whether a bone is of what hangs loose, as the tools name it; a suit has no other bones of its own.</summary>
    internal static bool IsLoose(string bone) => bone.StartsWith("skirt_", StringComparison.Ordinal) || bone == "bag";

    /// <summary>
    /// Takes up what hangs loose of the suit whose coat it is, and of the one whose bag it is, by their words, which their bones' names begin with; null where there is none. To be called when a suit has been changed, and it forgets the
    /// shapes of parts that are no more.
    /// </summary>
    internal void TakeUp(Skeleton3D skeleton, string? coat, string? pack)
    {
        joints.RemoveAll(j => !j.IsThere);
        strips.Clear();
        hips = skeleton.FindBone("Hips");
        var root = skeleton.GetBoneGlobalRest(hips);
        hipsRest = root.Basis;
        for (var i = 0; skeleton.FindBone($"{coat}_skirt_{i}_0") is var first and >= 0; i++)
        {
            strips.Add(new Strip(skeleton, first, skeleton.FindBone($"{coat}_skirt_{i}_1"), root, 0.085f, 0));
        }

        if (skeleton.FindBone($"{pack}_bag") is var bag and >= 0)
        {
            strips.Add(new Strip(skeleton, bag, -1, root, 0.12f, 0.062f));
        }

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
        if (strips.Count == 0 || GetSkeleton() is not { } skeleton)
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
        FeelLegs(skeleton);
        Need(pose, hang);
        Even();
        foreach (var strip in strips)
        {
            strip.Swing(hang, air, step, begun);
            strip.Write(skeleton, pose, hang);
        }

        begun = true;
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

    private void FeelLegs(Skeleton3D skeleton)
    {
        for (var side = 0; side < 2; side++)
        {
            var hip = skeleton.GetBoneGlobalPose(legBones[side * 3]).Origin;
            var knee = skeleton.GetBoneGlobalPose(legBones[(side * 3) + 1]).Origin;
            var ankle = skeleton.GetBoneGlobalPose(legBones[(side * 3) + 2]).Origin;
            for (var i = 0; i < Leg.Length; i++)
            {
                legs[(side * Leg.Length) + i] = Leg[i].Shin ? knee.Lerp(ankle, Leg[i].At) : hip.Lerp(knee, Leg[i].At);
            }
        }
    }

    private void Need(Transform3D pose, Basis hang)
    {
        foreach (var strip in strips)
        {
            strip.Begin(pose, hang);
            for (var i = 0; i < legs.Length; i++)
            {
                strip.Feel(legs[i], Leg[i % Leg.Length]);
            }

            strip.Settle(legs);
        }
    }

    /// <summary>Cloth that is pushed out draws what is beside it along; not over the slit behind, which is in the middle of the strips.</summary>
    private void Even()
    {
        var skirt = strips.FindAll(s => s.HasTwo);
        for (var i = 0; i < skirt.Count; i++)
        {
            // The two fronts slip away from each other, and what is beside them less.
            skirt[i].Slip((i < skirt.Count / 2 ? 1 : -1) * Mathf.Max(1 - (Math.Min(i, skirt.Count - 1 - i) * 0.4f), 0));
        }

        for (var i = 0; i < skirt.Count; i++)
        {
            var before = i == skirt.Count / 2 ? null : skirt[(i + skirt.Count - 1) % skirt.Count];
            var after = i == (skirt.Count / 2) - 1 ? null : skirt[(i + 1) % skirt.Count];
            skirt[i].Beside(before, after, SuitCloth.Beside);
        }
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

    /// <summary>One strip of cloth: where it begins, which way is out, and how far out its upper and lower half are.</summary>
    private sealed class Strip
    {
        private readonly int first;
        private readonly int second;
        private readonly Transform3D rest;
        private readonly Vector3 outward;
        private readonly Vector3 axis;
        private readonly float[] across = new float[2];
        private readonly Vector3 low;
        private readonly float half;
        private readonly float thick;
        private readonly float[] restAngle = new float[2];
        private readonly float[] least = new float[2];
        private readonly float[] need = new float[2];
        private readonly float[] even = new float[2];
        private readonly float[] angle = new float[2];
        private readonly float[] rate = new float[2];
        private readonly float length;
        private readonly Basis secondRest;
        private float beat;
        private float most;
        private float asideGoal;
        private float aside;
        private Vector3 from;
        private Vector3 middle;
        private Vector3 o;
        private Vector3 down;
        private Vector3 side;

        public Strip(Skeleton3D skeleton, int first, int second, Transform3D root, float half, float thick)
        {
            (this.first, this.second, this.half, this.thick) = (first, second, half, thick);
            rest = skeleton.GetBoneRest(first);
            var whole = root * rest;
            var out_ = whole.Origin - root.Origin;
            outward = new Vector3(out_.X, 0, out_.Z).Normalized();
            axis = Vector3.Down.Cross(outward);
            var (ahead, behind) = (Mathf.SmoothStep(0, 0.4f, outward.Z), Mathf.SmoothStep(0.35f, 0.9f, -outward.Z));
            (across[0], across[1]) = (Mathf.Lerp(AtSides, 1, ahead), Mathf.Lerp(AtSides, 1, Mathf.Max(ahead, behind)));
            var next = second >= 0 ? skeleton.GetBoneRest(second) : new Transform3D(Basis.Identity, new Vector3(0, 0.25f, 0));
            low = next.Origin;
            length = low.Length();
            secondRest = next.Basis;
            restAngle[0] = AngleOf(whole.Basis * low);
            restAngle[1] = AngleOf(whole.Basis * secondRest * Vector3.Up);
            (angle[0], angle[1]) = (restAngle[0], restAngle[1]);
            // Its own stiffness: it does not fall in toward the legs.
            (least[0], least[1]) = (restAngle[0] - 0.10f, restAngle[1] - 0.16f);
            beat = out_.X * 9 + out_.Z * 13;
        }

        public bool HasTwo => second >= 0;

        /// <summary>Where it hangs from in this frame, and which ways are out and down there.</summary>
        public void Begin(Transform3D pose, Basis hang)
        {
            from = pose * rest.Origin;
            (o, down, side) = (hang * outward, hang * Vector3.Down, hang * axis);
            (need[0], need[1]) = (least[0], least[1]);
            most = float.PositiveInfinity;
            if (HasTwo)
            {
                // It lies on the ground when its wearer sits, and does not go into it.
                var ground = LooseCloth.Ground(from.Y - FloorGap, 2 * length, o.Y, down.Y);
                need[0] = need[1] = Mathf.Max(need[0], (float)ground.Least);
                most = (float)ground.Most;
            }
        }

        /// <summary>A place on a leg, felt by the upper half.</summary>
        public void Feel(Vector3 at, (bool Shin, float At, float Radius, float More) leg) => need[0] = Mathf.Max(need[0], Wanted(0, from, at, leg.Radius + (leg.More * across[0]) + thick));

        /// <summary>The upper half is where it is; now the lower one feels the legs.</summary>
        public void Settle(Vector3[] legs)
        {
            Spare(0);
            middle = from + (Way(need[0]) * length);
            if (!HasTwo)
            {
                return;
            }

            for (var i = 0; i < legs.Length; i++)
            {
                var (_, _, radius, more) = Leg[i % Leg.Length];
                need[1] = Mathf.Max(need[1], Wanted(1, middle, legs[i], radius + (more * across[1])));
            }

            Spare(1);
        }

        // Between two strips, and where its folds go in, the cloth lies farther in than they do, and the more so the farther a leg lifts one of them. As it hangs on who stands there is nothing to spare.
        private void Spare(int part) => need[part] += LiftSpare * across[part] * Mathf.SmoothStep(0.03f, 0.33f, need[part] - restAngle[part]);

        /// <summary>Goes aside for a leg that is lifted higher than the cloth goes; away says which way, and how readily.</summary>
        public void Slip(float away)
        {
            var over = Mathf.Max(need[0], need[1]) - LiftMost;
            asideGoal = away * Mathf.Clamp(over * 1.3f, 0, AsideMost);
            (need[0], need[1]) = (Mathf.Min(need[0], Mathf.Min(most, LiftMost)), Mathf.Min(need[1], Mathf.Min(most, LiftMost)));
        }

        public void Beside(Strip? before, Strip? after, float share)
        {
            for (var i = 0; i < 2; i++)
            {
                var most = Mathf.Max(before is null ? -9 : before.need[i] - before.restAngle[i], after is null ? -9 : after.need[i] - after.restAngle[i]);
                even[i] = Mathf.Max(need[i], restAngle[i] + (most * share));
            }
        }

        public void Swing(Basis hang, Vector3 air, float step, bool begun)
        {
            var strong = air.Length();
            // Added up a frame at a time: the pace changes with the air, and must not change what has been.
            beat = (beat + (step * (2.3f + (0.25f * strong)))) % Mathf.Tau;
            var lift = (float)LooseCloth.Lift(air.Dot(hang * outward), strong, Mathf.Sin(beat));
            aside = begun ? Mathf.Lerp(aside, asideGoal, 1 - Mathf.Exp(-14 * step)) : asideGoal;
            for (var i = 0; i < 2; i++)
            {
                var nearest = HasTwo ? Mathf.Max(even[i], need[i]) : need[i];
                var goal = Mathf.Min(Mathf.Max(restAngle[i] + (lift * (HasTwo ? 1 + (0.5f * i) : 0.25f)), nearest), most);
                var (at, goes) = begun ? LooseCloth.Swing(angle[i], rate[i], goal, restAngle[i], need[i], step) : (goal, 0);
                (angle[i], rate[i]) = ((float)at, (float)goes);
            }
        }

        public void Write(Skeleton3D skeleton, Transform3D pose, Basis hang)
        {
            var whole = hang * (skeleton.GetBoneGlobalRest(skeleton.GetBoneParent(first)).Basis * rest.Basis);
            var slip = new Basis(o, aside);
            var upper = slip * new Basis(side, angle[0] - restAngle[0]) * whole;
            skeleton.SetBonePoseRotation(first, (pose.Basis.Inverse() * upper).Orthonormalized().GetRotationQuaternion());
            if (HasTwo)
            {
                var lower = slip * new Basis(side, angle[1] - restAngle[1]) * whole * secondRest;
                skeleton.SetBonePoseRotation(second, (upper.Inverse() * lower).Orthonormalized().GetRotationQuaternion());
            }
        }

        private Vector3 Way(float turn) => (down * Mathf.Cos(turn)) + (o * Mathf.Sin(turn));

        private float AngleOf(Vector3 way) => Mathf.Atan2(way.Dot(outward), -way.Y);

        /// <summary>How far out one half must hang, from a place, to go clear of a place on a leg.</summary>
        private float Wanted(int part, Vector3 start, Vector3 at, float radius)
        {
            var to = at - start;
            return (float)LooseCloth.Clear((to.Dot(o), to.Dot(down), Math.Max(Mathf.Abs(to.Dot(side)) - half, 0)), radius, length, least[part]);
        }
    }
}
