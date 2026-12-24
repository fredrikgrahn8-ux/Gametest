using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Moves what hangs loose on a suit: the skirt of a coat, in strips of two bones each, and the bag. Each strip hangs down whichever way the hips lean, is pushed out by
/// the leg that is behind it, is carried by the wind and by how fast its wearer goes, and swings a little before it is still. It is worked out and not simulated: a leg
/// never goes through the cloth, whatever the frames do. And where an elbow, a knee or a hip is bent it gives the cloth the shape that it lies in there.
/// </summary>
public partial class SuitCloth : SkeletonModifier3D
{
    // How stiff the swing is, and how soon it dies: a coat is heavy.
    private const float Pull = 70f;
    private const float Damping = 9f;
    private const float LongestStep = 1f / 30;

    // How far a metre a second of air lifts it, in radians, and how far at the most.
    private const float AirLifts = 0.026f;
    private const float AirMost = 0.45f;

    // How much of the hips' lean it does not follow.
    private const float Upright = 0.85f;

    // How much of a strip's angle the ones beside it take over.
    private const float Beside = 0.62f;
    private const float FloorGap = 0.02f;

    // Farther out than this no leg lifts the cloth: it slips aside, and the knee comes out between the two fronts.
    private const float LiftMost = 0.95f;
    private const float AsideMost = 0.85f;

    private static readonly string[] Sides = ["Left", "Right"];

    // Along a leg from the hip to the knee and on to the ankle: where it is felt, and how thick it is there with what is worn on it.
    private static readonly (bool Shin, float At, float Radius)[] Leg =
        [(false, 0.15f, 0.094f), (false, 0.4f, 0.092f), (false, 0.7f, 0.086f), (false, 0.97f, 0.082f), (true, 0.3f, 0.080f), (true, 0.6f, 0.074f), (true, 0.85f, 0.066f)];

    private readonly List<Strip> strips = [];
    private readonly List<Joint> joints = [];
    private readonly int[] legBones = new int[6];
    private readonly Vector3[] legs = new Vector3[14];
    private Basis hipsRest;
    private int hips = -1;
    private Vector3 last;
    private Vector3 speed;
    private bool begun;
    private double time;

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

    public override void _EnterTree() => GetParent<Skeleton3D>().SkeletonUpdated += Follow;

    public override void _ExitTree() => GetParent<Skeleton3D>().SkeletonUpdated -= Follow;

    public override void _ProcessModificationWithDelta(double delta)
    {
        if (strips.Count == 0 || GetSkeleton() is not { } skeleton)
        {
            return;
        }

        if (Away(skeleton) > PersonLevels.ClothMetres)
        {
            begun = false;
            return;
        }

        var step = Mathf.Clamp((float)delta, 0, LongestStep);
        time += step;
        var pose = skeleton.GetBoneGlobalPose(hips);
        var lean = pose.Basis * hipsRest.Inverse();
        var hang = Righted(lean);
        var air = Air(skeleton, pose.Origin, (float)delta);
        FeelLegs(skeleton);
        Need(pose, hang);
        Even();
        foreach (var strip in strips)
        {
            strip.Swing(hang, air, step, time, begun);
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
        return sine < 1e-4f ? lean : new Basis(axis / sine, Mathf.Atan2(sine, up.Y) * Upright) * lean;
    }

    /// <summary>The air that the cloth meets, in the skeleton's space: the wind, less how fast the wearer goes.</summary>
    private Vector3 Air(Skeleton3D skeleton, Vector3 at, float delta)
    {
        var here = skeleton.GlobalTransform * at;
        if (begun && delta > 0)
        {
            var now = (here - last) / delta;
            // A leap from one place to another is no wind.
            speed = now.LengthSquared() > 200 ? Vector3.Zero : speed.Lerp(now, Mathf.Min(8 * delta, 1));
        }

        last = here;
        return skeleton.GlobalBasis.Inverse() * (Wind - new Vector3(speed.X, speed.Y * 0.5f, speed.Z));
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
                strip.Feel(legs[i], Leg[i % Leg.Length].Radius);
            }

            strip.Settle(legs, Leg);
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
        private readonly Vector3 low;
        private readonly float half;
        private readonly float thick;
        private readonly float[] restAngle = new float[2];
        private readonly float[] need = new float[2];
        private readonly float[] even = new float[2];
        private readonly float[] angle = new float[2];
        private readonly float[] rate = new float[2];
        private readonly float length;
        private readonly Basis secondRest;
        private readonly float beat;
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
            var next = second >= 0 ? skeleton.GetBoneRest(second) : new Transform3D(Basis.Identity, new Vector3(0, 0.25f, 0));
            low = next.Origin;
            length = low.Length();
            secondRest = next.Basis;
            restAngle[0] = AngleOf(whole.Basis * low);
            restAngle[1] = AngleOf(whole.Basis * secondRest * Vector3.Up);
            (angle[0], angle[1]) = (restAngle[0], restAngle[1]);
            beat = out_.X * 9 + out_.Z * 13;
        }

        public bool HasTwo => second >= 0;

        /// <summary>Where it hangs from in this frame, and which ways are out and down there.</summary>
        public void Begin(Transform3D pose, Basis hang)
        {
            from = pose * rest.Origin;
            (o, down, side) = (hang * outward, hang * Vector3.Down, hang * axis);
            // Its own stiffness: it does not fall in toward the legs.
            (need[0], need[1]) = (restAngle[0] - 0.10f, restAngle[1] - 0.16f);
            if (HasTwo)
            {
                // It lies on the ground when its wearer sits, and does not go into it.
                var room = (from.Y - FloorGap) / (2 * length);
                need[0] = need[1] = Mathf.Max(need[0], room < 1 ? Mathf.Acos(Mathf.Clamp(room, 0.05f, 1)) : -9);
            }
        }

        /// <summary>A place on a leg, felt by the upper half.</summary>
        public void Feel(Vector3 at, float radius) => need[0] = Mathf.Max(need[0], Wanted(at, from, radius + thick, length * 1.15f));

        /// <summary>The upper half is where it is; now the lower one feels the legs.</summary>
        public void Settle(Vector3[] legs, (bool Shin, float At, float Radius)[] leg)
        {
            middle = from + (Way(need[0]) * length);
            if (!HasTwo)
            {
                return;
            }

            for (var i = 0; i < legs.Length; i++)
            {
                need[1] = Mathf.Max(need[1], Wanted(legs[i], middle, leg[i % leg.Length].Radius, length * 1.15f));
            }
        }

        /// <summary>Goes aside for a leg that is lifted higher than the cloth goes; away says which way, and how readily.</summary>
        public void Slip(float away)
        {
            var over = Mathf.Max(need[0], need[1]) - LiftMost;
            asideGoal = away * Mathf.Clamp(over * 1.3f, 0, AsideMost);
            (need[0], need[1]) = (Mathf.Min(need[0], LiftMost), Mathf.Min(need[1], LiftMost * 0.8f));
        }

        public void Beside(Strip? before, Strip? after, float share)
        {
            for (var i = 0; i < 2; i++)
            {
                var most = Mathf.Max(before is null ? -9 : before.need[i] - before.restAngle[i], after is null ? -9 : after.need[i] - after.restAngle[i]);
                even[i] = Mathf.Max(need[i], restAngle[i] + (most * share));
            }
        }

        public void Swing(Basis hang, Vector3 air, float step, double time, bool begun)
        {
            var strong = air.Length();
            var gust = Mathf.Sin(((float)time * (2.3f + (0.25f * strong))) + beat) * 0.35f;
            var lift = Mathf.Clamp(air.Dot(hang * outward) * AirLifts * (1 + gust), -AirMost, AirMost) + (0.004f * strong * gust);
            aside = begun ? Mathf.Lerp(aside, asideGoal, 1 - Mathf.Exp(-14 * step)) : asideGoal;
            for (var i = 0; i < 2; i++)
            {
                var least = HasTwo ? Mathf.Max(even[i], need[i]) : need[i];
                var goal = Mathf.Max(restAngle[i] + (lift * (HasTwo ? 1 + (0.5f * i) : 0.25f)), least);
                if (!begun)
                {
                    (angle[i], rate[i]) = (goal, 0);
                    continue;
                }

                rate[i] += ((goal - angle[i]) * Pull - (rate[i] * Damping)) * step;
                angle[i] += rate[i] * step;
                if (angle[i] < need[i])
                {
                    // The leg takes it along, and lets it go with the speed that it had.
                    rate[i] = step > 0 ? Mathf.Clamp((need[i] - angle[i]) / step * 0.3f, 0, 2.5f) : 0;
                    angle[i] = need[i];
                }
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

        /// <summary>How far out a line from a place must hang to go clear of a ball; far in where it is not in the way.</summary>
        private float Wanted(Vector3 at, Vector3 start, float radius, float reach)
        {
            var to = at - start;
            var beside = Mathf.Max(Mathf.Abs(to.Dot(side)) - half, 0);
            if (beside >= radius)
            {
                return -9;
            }

            var (x, z) = (to.Dot(o), to.Dot(down));
            var far = Mathf.Sqrt((x * x) + (z * z));
            var broad = Mathf.Sqrt((radius * radius) - (beside * beside));
            if (z < -0.02f || far - broad > reach || far < 0.02f)
            {
                return -9;
            }

            return Mathf.Min(Mathf.Atan2(x, z) + Mathf.Asin(Mathf.Min(broad / far, 0.95f)), 1.9f);
        }
    }
}
