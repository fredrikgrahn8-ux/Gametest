using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The Quaternius placeholder body with its four movements, played from the speed shown (<see cref="Gait.Pick"/>).
/// <para>
/// An <see cref="AnimationTree"/> blends two of the four clips: two animation slots, a <c>Blend2</c> whose amount is
/// the weight of the second slot, and a <c>TimeScale</c> after it. Each frame the pick's two clips are put in the slots
/// (a clip already in a slot stays there, so the clip shared by two neighbouring blends does not jump in its loop),
/// the blend amount is the pick's weight of the clip in the second slot, and the time scale is the pick's play rate.
/// The played speed so equals <c>PlayRate * ((1 - Blend) * vA + Blend * vB)</c>, the no-sliding identity.
/// </para>
/// <para>
/// The feet stand on the drawn ground (<see cref="FeetOnGround"/>): Godot's <see cref="TwoBoneIK3D"/> bends each leg,
/// upper leg to foot, so the foot reaches its IK target, the knee turned toward a pole in front of it. Beyond
/// <see cref="IkMetres"/> from the camera the IK is off and the movement plays as authored.
/// </para>
/// </summary>
public partial class PlaceholderBody : Node3D
{
    internal const string BodyPath = "res://placeholder/quaternius-body/body.gltf";
    internal const string LibraryPath = "res://placeholder/quaternius-body/locomotion.tres";
    private const string SlotA = "A";
    private const string SlotB = "B";

    // One flat colour on every surface: today's capsule colour.
    private static readonly Color Flat = new(0.85f, 0.55f, 0.25f);

    // Made once: a string passed where a StringName is asked is converted, and allocated, on every call.
    private static readonly StringName BlendAmount = "parameters/Blend2/blend_amount";
    private static readonly StringName TimeScaleAmount = "parameters/TimeScale/scale";
    private static readonly Dictionary<string, StringName> Names = new[] { Gait.Idle, Gait.Walk, Gait.Jog, Gait.Sprint }
        .ToDictionary(c => c, c => new StringName(c));

    /// <summary>Beyond this distance from the camera, in metres, the feet are not put on the ground.</summary>
    public const float IkMetres = 100;

    private static readonly string[] Sides = ["Left", "Right"];

    private static StandardMaterial3D? flatMaterial;

    // The modifiers that put the feet on the ground, on or off together.
    private readonly List<SkeletonModifier3D> feetModifiers = [];
    private FeetOnGround? feetOnGround;
    private GroundView? ground;
    private bool feetOn;

    private AnimationTree? tree;
    private AnimationNodeAnimation? slotA;
    private AnimationNodeAnimation? slotB;

    // The clips in the slots, kept here so that no frame reads them back from the engine.
    private string inA = Gait.Idle;
    private string inB = Gait.Idle;
    private double speed;

    /// <summary>The speed shown, in metres per second; the movement and its pace follow it from the next frame.</summary>
    public double ShownSpeed
    {
        get => speed;
        set => speed = Math.Clamp(value, 0, Gait.MaxShownSpeed);
    }

    /// <summary>The ground the feet stand on; without it they are left as the movement puts them.</summary>
    public GroundView? Ground
    {
        get => ground;
        set
        {
            ground = value;
            if (feetOnGround is not null)
            {
                feetOnGround.Ground = value;
            }
        }
    }

    /// <summary>Whether the feet are put on the ground now: a ground, and the camera within <see cref="IkMetres"/>.</summary>
    public bool FeetOnGroundNow => feetOn;

    /// <summary>The pick the body plays now.</summary>
    public GaitPick Playing { get; private set; } = Gait.Pick(0);

    public override void _Ready()
    {
        var body = GD.Load<PackedScene>(BodyPath).Instantiate<Node3D>();
        // The model faces +z; the player's forward (and its nose) is -z.
        body.Rotation = new Vector3(0, Mathf.Pi, 0);
        AddChild(body);

        flatMaterial ??= new StandardMaterial3D { AlbedoColor = Flat };
        foreach (var mesh in body.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            mesh.MaterialOverride = flatMaterial;
        }

        slotA = new AnimationNodeAnimation { Animation = Gait.Idle };
        slotB = new AnimationNodeAnimation { Animation = Gait.Idle };
        var blend = new AnimationNodeBlendTree();
        blend.AddNode(SlotA, slotA, new Vector2(0, 0));
        blend.AddNode(SlotB, slotB, new Vector2(0, 200));
        blend.AddNode("Blend2", new AnimationNodeBlend2(), new Vector2(200, 100));
        blend.AddNode("TimeScale", new AnimationNodeTimeScale(), new Vector2(400, 100));
        blend.ConnectNode("Blend2", 0, SlotA);
        blend.ConnectNode("Blend2", 1, SlotB);
        blend.ConnectNode("TimeScale", 0, "Blend2");
        blend.ConnectNode("output", 0, "TimeScale");

        // The tree is a child of the body's root, its root node (".."), so its tracks (%GeneralSkeleton:<bone>) resolve.
        tree = new AnimationTree { TreeRoot = blend };
        tree.AddAnimationLibrary("", GD.Load<AnimationLibrary>(LibraryPath));
        body.AddChild(tree);
        Apply(Playing);
        tree.Active = true;

        AddFeet(body.GetNode<Skeleton3D>("%GeneralSkeleton"));
    }

    /// <summary>
    /// Adds, under the skeleton and in this order: the pass that lowers the hips and puts the IK targets on the ground,
    /// one <see cref="TwoBoneIK3D"/> with a setting per leg, and the pass that tilts the feet onto the slope.
    /// </summary>
    private void AddFeet(Skeleton3D skeleton)
    {
        feetOnGround = new FeetOnGround { Name = "FeetOnGround", Ground = ground, Standing = this, Active = false };
        var legs = new TwoBoneIK3D { Name = "Legs", Active = false };
        var tilt = new FeetOnGround { Name = "FeetTilt", Lead = feetOnGround, Active = false };
        skeleton.AddChild(feetOnGround);
        skeleton.AddChild(legs);
        skeleton.AddChild(tilt);
        feetModifiers.AddRange([feetOnGround, legs, tilt]);

        legs.SettingCount = Sides.Length;
        for (var i = 0; i < Sides.Length; i++)
        {
            var side = Sides[i];
            var target = new Node3D { Name = $"{side}FootTarget", TopLevel = true };
            AddChild(target);
            feetOnGround.Targets[i] = target;

            // The pole: in front of the knee, on its side (the model faces +z in the skeleton's space).
            var upperLeg = skeleton.FindBone($"{side}UpperLeg");
            var pole = new Node3D { Name = $"{side}KneePole", Position = new Vector3(skeleton.GetBoneRest(upperLeg).Origin.X, 0.5f, 1f) };
            skeleton.AddChild(pole);

            legs.SetRootBoneName(i, $"{side}UpperLeg");
            legs.SetMiddleBoneName(i, $"{side}LowerLeg");
            legs.SetEndBoneName(i, $"{side}Foot");
            legs.SetTargetNode(i, legs.GetPathTo(target));
            legs.SetPoleNode(i, legs.GetPathTo(pole));
            // The lower leg's -z axis is the front of the shin in this skeleton: the knee bends toward the pole.
            legs.SetPoleDirection(i, SkeletonModifier3D.SecondaryDirection.MinusZ);
        }
    }

    public override void _Process(double delta)
    {
        var camera = GetViewport().GetCamera3D();
        var on = ground is not null
            && (camera is null || GlobalPosition.DistanceSquaredTo(camera.GlobalPosition) <= IkMetres * IkMetres);
        if (on != feetOn)
        {
            foreach (var modifier in feetModifiers)
            {
                modifier.Active = on;
            }

            feetOn = on;
        }

        var pick = Gait.Pick(speed);
        if (pick != Playing)
        {
            Apply(pick);
            Playing = pick;
        }
    }

    /// <summary>Puts the pick's clips in the slots, keeping a clip that is already in one, and sets weight and rate.</summary>
    private void Apply(GaitPick pick)
    {
        if (tree is null || slotA is null || slotB is null)
        {
            return;
        }

        double weightOfB;
        if (pick.ClipA == pick.ClipB)
        {
            if (inB == pick.ClipA)
            {
                weightOfB = 1;
            }
            else
            {
                inA = Put(slotA, inA, pick.ClipA);
                weightOfB = 0;
            }
        }
        else if (inA == pick.ClipB || inB == pick.ClipA)
        {
            inA = Put(slotA, inA, pick.ClipB);
            inB = Put(slotB, inB, pick.ClipA);
            weightOfB = 1 - pick.Blend;
        }
        else
        {
            inA = Put(slotA, inA, pick.ClipA);
            inB = Put(slotB, inB, pick.ClipB);
            weightOfB = pick.Blend;
        }

        tree.Set(BlendAmount, weightOfB);
        tree.Set(TimeScaleAmount, pick.PlayRate);
    }

    /// <summary>Gives <paramref name="slot"/> the clip, unless it plays it already; returns the clip.</summary>
    private static string Put(AnimationNodeAnimation slot, string current, string clip)
    {
        if (current != clip)
        {
            slot.Animation = Names[clip];
        }

        return clip;
    }
}
