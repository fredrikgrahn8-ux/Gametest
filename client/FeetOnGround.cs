using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Puts a body's feet on the drawn ground, as two skeleton modifiers around Godot's <see cref="TwoBoneIK3D"/>.
/// <para>
/// The first (<see cref="Lead"/> null) runs on the animated pose: it reads each foot where the movement put it, takes
/// the drawn ground's height under it (<see cref="GroundView.DrawnSurface"/>, the surface <see cref="GroundView.DrawnHeight"/> gives), lowers the hips as <see cref="FootPlacement.Place"/> says, and puts
/// the leg's IK target on that foot's ground, the foot as high over it as the movement lifts it over flat ground. The
/// IK then bends the legs. The second (<see cref="Lead"/> set to the first) runs after the IK and turns each foot as
/// the movement turned it, tilted onto the slope under it, so the sole lies on the ground and the toes are not in it.
/// </para>
/// <para>
/// The skeleton puts the animated pose back after it is drawn, so nothing here adds up from frame to frame.
/// </para>
/// <para>
/// A body in the air (<see cref="FootPlacement.Airborne"/>: before it first stands, or in a fall) is not placed, and the
/// first pass turns the <see cref="Legs"/> IK off until it is back on the ground, so its legs play as animated instead of
/// stretching down to the ground.
/// </para>
/// <para>
/// One who has a <see cref="Stance"/> also stands narrower than the clip has it, keeps each foot where it was set down (<see cref="StandingFeet"/>), and lets the hips down as far as is asked.
/// </para>
/// </summary>
public partial class FeetOnGround : SkeletonModifier3D
{
    private static readonly string[] FootNames = ["LeftFoot", "RightFoot"];
    private static readonly string[] LowerLegNames = ["LeftLowerLeg", "RightLowerLeg"];

    // Per foot: the foot's wanted rotation in skeleton space, written by the first pass, read by the second.
    private readonly Basis[] wanted = new Basis[2];
    private readonly int[] feet = [-1, -1];
    private readonly int[] lowerLegs = [-1, -1];
    private int hips = -1;

    // Whether the first pass placed the feet this frame: only then does the second turn them.
    private bool placed;

    // Whether the IK's influence is on, as the first pass last set it.
    private bool legsOn = true;

    /// <summary>The ground the feet stand on; nothing is placed without it.</summary>
    public IDrawnGround? Ground { get; set; }

    /// <summary>The node drawn at the standing point; its height is the standing height.</summary>
    public Node3D? Standing { get; set; }

    /// <summary>The IK targets of the left and right foot.</summary>
    public Node3D[] Targets { get; } = new Node3D[2];

    /// <summary>For the second pass: the first, whose wanted foot rotations it applies.</summary>
    public FeetOnGround? Lead { get; set; }

    /// <summary>How one of the two people stands; null for today's figure, whose feet are where the clip has them.</summary>
    internal Stance? Stance { get; set; }

    /// <summary>For the first pass: the IK that bends the legs, on only while the first pass places the feet.</summary>
    public SkeletonModifier3D? Legs { get; set; }

    public override void _ProcessModificationWithDelta(double delta)
    {
        if (GetSkeleton() is not { } skeleton || !Found(skeleton))
        {
            return;
        }

        if (Lead is null)
        {
            placed = Place(skeleton, delta);
            // Left on, the IK would bend the legs to where the targets were left, or down to the ground under a body in
            // the air.
            if (Legs is not null && placed != legsOn)
            {
                Legs.Influence = placed ? 1 : 0;
                legsOn = placed;
            }
        }
        else if (Lead.placed)
        {
            Turn(skeleton, Lead.wanted);
        }
    }

    /// <summary>Finds the bones once; false while the skeleton does not have them.</summary>
    private bool Found(Skeleton3D skeleton)
    {
        if (hips < 0)
        {
            hips = skeleton.FindBone("Hips");
            for (var i = 0; i < 2; i++)
            {
                feet[i] = skeleton.FindBone(FootNames[i]);
                lowerLegs[i] = skeleton.FindBone(LowerLegNames[i]);
            }
        }

        return hips >= 0 && feet[0] >= 0 && feet[1] >= 0 && lowerLegs[0] >= 0 && lowerLegs[1] >= 0;
    }

    /// <summary>The first pass; false if it placed nothing (no ground, no standing point, or a body in the air).</summary>
    private bool Place(Skeleton3D skeleton, double delta)
    {
        if (Ground is null || Standing is null || Targets[0] is null || Targets[1] is null)
        {
            return false;
        }

        var toWorld = skeleton.GlobalTransform;
        var toSkeleton = toWorld.Basis.Inverse();
        var standing = Standing.GlobalPosition.Y;
        if (FootPlacement.Airborne(standing, Ground.DrawnSurface(Standing.GlobalPosition.X, Standing.GlobalPosition.Z).Height))
        {
            return false;
        }

        Span<Vector3> at = stackalloc Vector3[2];
        Span<float> under = stackalloc float[2];
        Span<Vector3> up = stackalloc Vector3[2];
        for (var i = 0; i < 2; i++)
        {
            var pose = skeleton.GetBoneGlobalPose(feet[i]);
            at[i] = toWorld * pose.Origin;
        }

        Span<float> turned = stackalloc float[2];
        var raised = Stance?.Take(skeleton, hips, at, turned, delta) ?? 0;
        for (var i = 0; i < 2; i++)
        {
            (under[i], up[i]) = Ground.DrawnSurface(at[i].X, at[i].Z);
            // The foot keeps the movement's turn, tilted from flat onto the slope under it.
            var tilt = Tilt(up[i]);
            var basis = toWorld.Basis * skeleton.GetBoneGlobalPose(feet[i]).Basis;
            wanted[i] = toSkeleton * tilt * (Stance is null ? basis : new Basis(Vector3.Up, turned[i]) * basis);
            Stance?.Soles[i] = (new Vector3(at[i].X, under[i], at[i].Z), up[i], at[i].Y - standing);
        }

        var placement = FootPlacement.Place(standing, under[0], under[1]);
        var drop = (float)placement.HipDrop;
        if (drop > 0 || Stance is not null)
        {
            var parent = skeleton.GetBoneParent(hips);
            var down = toSkeleton * (new Vector3(0, raised - drop, 0) + (Stance?.Aside ?? Vector3.Zero));
            if (parent >= 0)
            {
                down = skeleton.GetBoneGlobalPose(parent).Basis.Inverse() * down;
            }

            skeleton.SetBonePosePosition(hips, skeleton.GetBonePosePosition(hips) + down);
        }

        Span<double?> raises = [placement.LeftRaise, placement.RightRaise];
        for (var i = 0; i < 2; i++)
        {
            var lowered = standing - drop;
            // The movement lifts the foot this much over flat ground; on a slope that is measured along the ground's up.
            var lift = at[i].Y - standing;
            var y = raises[i] is { } raise
                ? lowered + (float)raise + (lift / Math.Max(up[i].Y, 0.5f))
                : at[i].Y - drop;
            Targets[i].GlobalPosition = new Vector3(at[i].X, y, at[i].Z);
        }

        return true;
    }

    /// <summary>The rotation that turns straight up onto <paramref name="up"/> (a unit vector).</summary>
    private static Basis Tilt(Vector3 up)
    {
        var axis = Vector3.Up.Cross(up);
        var sine = axis.Length();
        return sine < 1e-4f ? Basis.Identity : new Basis(axis / sine, MathF.Atan2(sine, up.Y));
    }

    private void Turn(Skeleton3D skeleton, Basis[] footRotations)
    {
        for (var i = 0; i < 2; i++)
        {
            var shin = skeleton.GetBoneGlobalPose(lowerLegs[i]).Basis;
            var local = (shin.Inverse() * footRotations[i]).Orthonormalized();
            skeleton.SetBonePoseRotation(feet[i], local.GetRotationQuaternion());
        }
    }
}
