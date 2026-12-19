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
/// </summary>
public partial class PlaceholderBody : Node3D
{
    private const string BodyPath = "res://placeholder/quaternius-body/body.gltf";
    private const string LibraryPath = "res://placeholder/quaternius-body/locomotion.tres";
    private const string SlotA = "A";
    private const string SlotB = "B";

    // One flat colour on every surface: today's capsule colour.
    private static readonly Color Flat = new(0.85f, 0.55f, 0.25f);

    // Made once: a string passed where a StringName is asked is converted, and allocated, on every call.
    private static readonly StringName BlendAmount = "parameters/Blend2/blend_amount";
    private static readonly StringName TimeScaleAmount = "parameters/TimeScale/scale";
    private static readonly Dictionary<string, StringName> Names = new[] { Gait.Idle, Gait.Walk, Gait.Jog, Gait.Sprint }
        .ToDictionary(c => c, c => new StringName(c));

    private static StandardMaterial3D? flatMaterial;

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
    }

    public override void _Process(double delta)
    {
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
