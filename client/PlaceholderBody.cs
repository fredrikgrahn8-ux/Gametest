using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The Quaternius placeholder body with its four movements, played from the speed shown (<see cref="Gait.Pick"/>,
/// held near its switch points by <see cref="GaitClipHold"/>).
/// <para>
/// One clip plays at a time. An <see cref="AnimationTree"/> has one input per clip, each clip through its own
/// <c>TimeScale</c>, into an <see cref="AnimationNodeTransition"/>. Each frame the picked clip's time scale is the pick's
/// play rate; when the pick changes clip, the transition cross-fades to it over <see cref="FadeSeconds"/>, the old
/// clip keeping its last rate while it fades out. Outside a fade no two loops play together, so a planted foot does not
/// slide: two loops of different lengths plant their feet at different moments.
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
    private const string Moves = "moves";
    internal const string MovesPath = "res://people/moves.res";
    private const string Transition = "Transition";

    // Longer than the fall takes.
    private const double PosedSeconds = 10;

    /// <summary>One knee on the ground, and the fall to the back, which one then lies on: of the two people alone.</summary>
    internal const string Kneel = "Kneel";
    internal const string Fall = "Death01";

    /// <summary>How long a change of clip cross-fades, in seconds.</summary>
    public const double FadeSeconds = 0.2;

    // One flat colour on every surface: today's capsule colour.
    private static readonly Color Flat = new(0.85f, 0.55f, 0.25f);

    // Made once: a string passed where a StringName is asked is converted, and allocated, on every call.
    private static readonly StringName TransitionRequest = $"parameters/{Transition}/transition_request";
    private static readonly string[] Clips = [Gait.Idle, Gait.Walk, Gait.Jog, Gait.Sprint];

    // Of the two people alone, who jog and run by these and not by the clips of the same speeds.
    private static readonly string[] PeoplesOwn = [Gait.Stroll, Gait.Trot, Gait.Run];
    private static readonly Dictionary<string, StringName> Rates =
        Clips.Concat(PeoplesOwn).ToDictionary(c => c, c => new StringName($"parameters/{c}Rate/scale"));

    /// <summary>Beyond this distance from the camera, in metres, the feet are not put on the ground.</summary>
    public const float IkMetres = 100;

    private static readonly string[] Sides = ["Left", "Right"];

    // Held for as long as the program runs: a scene that is let go of and loaded again for the next person, before the collector has done with it, leaves the engine an empty handle (godotengine/godot 112067). For the main thread only.
    private static readonly Dictionary<string, PackedScene> scenes = [];

    private static StandardMaterial3D? flatMaterial;

    // The modifiers that put the feet on the ground, on or off together.
    private readonly List<SkeletonModifier3D> feetModifiers = [];
    private FeetOnGround? feetOnGround;
    private IDrawnGround? ground;
    private bool feetOn;
    private string? posed;
    private AnimationNodeTransition? changes;

    // The clip, held near its switch points so a hovering speed does not cross-fade back and forth.
    private readonly GaitClipHold hold = new();
    private readonly LegsTurn way = new();
    private LegsTurned? turned;

    // Whether the weapon is at the eye: the chest then follows the legs least (ChestShare).
    private bool aims;
    private AnimationTree? tree;
    private Skeleton3D? skeleton;
    private double speed;

    /// <summary>Who it is; said before the body is in the tree.</summary>
    internal Figure Who { get; init; } = Figure.Today;

    /// <summary>The eyes and the lids of one who has them; null for today's figure.</summary>
    internal PersonFace? Face { get; private set; }

    /// <summary>How one of the two people stands; null for today's figure.</summary>
    internal Stance? Stance { get; private set; }

    /// <summary>
    /// A person who neither stands nor walks: <see cref="Kneel"/> or <see cref="Fall"/>, whatever the speed is; null for one who does. The clip then has the legs, and the ground does not.
    /// </summary>
    internal string? Posed
    {
        get => posed;
        set
        {
            if (value == posed || tree is null || !Who.IsPerson)
            {
                return;
            }

            // It takes longer to get down on a knee than to change the pace.
            changes!.XfadeTime = value == Fall ? 0.12 : 0.45;
            posed = value;
            tree.Set(TransitionRequest, value ?? Playing.Clip);
        }
    }

    /// <summary>What <see cref="Posed"/> says has been so for long: the body is at the clip's end at once. For who is seen for the first time.</summary>
    internal void PosedLongSince()
    {
        // The first asks for the clip, the second goes past its end, where it stays.
        tree?.Advance(0);
        tree?.Advance(PosedSeconds);
        // Only now is the clip it came from forgotten: otherwise the next step blends far past the end of the change, and throws the body away for one picture.
        tree?.Advance(0);
    }

    /// <summary>The speed shown, in metres per second; the movement and its pace follow it from the next frame.</summary>
    public double ShownSpeed
    {
        get => speed;
        set => speed = Math.Clamp(value, 0, Gait.MaxShownSpeed);
    }

    /// <summary>
    /// Whether its slow steps are the calm walk's (<see cref="Gait.AsSaid"/>), whatever the reason. Of the two people alone: today's figure has no such movement, and walks as it always has.
    /// </summary>
    internal bool Strolls { get; set; }

    /// <summary>
    /// Which way it goes, in degrees to the right of where it faces: hips and legs turn there, the chest some of the way, and the back turns again (<see cref="LegsTurned"/>). Of the two people alone, as <see cref="Strolls"/> is.
    /// </summary>
    internal double Way { get; set; }

    /// <summary>Whether the weapon's butt is in the shoulder: the legs then choose otherwise to the left (<see cref="LegsTurn.ShoulderedBackwardFrom"/>).</summary>
    internal bool IsShouldered { get; set; }

    /// <summary>How far the weapon has the chest turned, in degrees to the right, beside what it follows the legs: the hips are not turned the other way so far that the waist is wrung (<see cref="LegsTurn.MostWrung"/>).</summary>
    internal double ChestTurned { get; set; }

    /// <summary>The bones of their own that a stiff collar and the gaiter in it have on what is worn, or -1: they go with the neck, until the head comes down to a sight (<see cref="CollarBend"/>).</summary>
    internal (int Collar, int Gaiter) Throat { get; set; } = (-1, -1);

    /// <summary>Whether it stands still on its feet: it neither walks, nor kneels, nor lies.</summary>
    internal bool StandsStill => posed is null && Playing.Clip == Gait.Idle;

    /// <summary>Tells the legs how to go from the next frame.</summary>
    internal void Go(Going goes) => (ShownSpeed, Strolls, Way, IsShouldered, aims) = (goes.Speed, goes.Strolls, goes.Way, goes.IsShouldered, goes.Aims);

    /// <summary>How the hips and the legs of one of the two people are turned; null for today's figure.</summary>
    internal LegsTurned? Turned => turned;

    /// <summary>The ground the feet stand on; without it they are left as the movement puts them.</summary>
    public IDrawnGround? Ground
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

    /// <summary>How much longer this body's legs are than the placeholder's; the clips' natural speeds scale with it.</summary>
    public double LegLengthRatio { get; set; } = 1.0;

    /// <summary>The pick the body plays now.</summary>
    public GaitPick Playing { get; private set; } = Gait.Pick(0);

    /// <summary>The body's skeleton, once the body is ready.</summary>
    internal Skeleton3D? Skeleton => skeleton;

    /// <summary>The middle of the chest, in the world, as the movement has it.</summary>
    internal Vector3 Chest => skeleton is null ? GlobalPosition : skeleton.GlobalTransform * ChestOf(skeleton, HandShape.Bone(skeleton, "UpperChest"));

    /// <summary>The same in the skeleton's own space, as its bones stand now: a little over the joint of the uppermost bone of the chest.</summary>
    internal static Vector3 ChestOf(Skeleton3D skeleton, int upperChest) => skeleton.GetBoneGlobalPose(upperChest) * new Vector3(0, 0.08f, 0);

    public override void _Ready()
    {
        if (!scenes.TryGetValue(Who.Body, out var scene) || !IsInstanceValid(scene))
        {
            scenes[Who.Body] = scene = GD.Load<PackedScene>(Who.Body);
        }

        var body = scene.Instantiate<Node3D>();
        // The model faces +z; the player's forward (and its nose) is -z.
        body.Rotation = new Vector3(0, Mathf.Pi, 0);
        AddChild(body);

        if (Who.IsPerson)
        {
            PersonLook.Dress(body, Who);
            LegLengthRatio = Who.Measures.LegRatio;
        }
        else
        {
            flatMaterial ??= new StandardMaterial3D { AlbedoColor = Flat };
            foreach (var mesh in body.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
            {
                mesh.MaterialOverride = flatMaterial;
            }
        }

        // Each clip through its own time scale into one input of the transition.
        var transition = new AnimationNodeTransition { XfadeTime = FadeSeconds };
        var blend = new AnimationNodeBlendTree();
        blend.AddNode(Transition, transition, new Vector2(400, 0));
        for (var i = 0; i < Clips.Length; i++)
        {
            var clip = Clips[i];
            AddMovement(clip, clip, i);
        }

        if (Who.IsPerson)
        {
            for (var i = 0; i < PeoplesOwn.Length; i++)
            {
                AddMovement(PeoplesOwn[i], $"{Moves}/{PeoplesOwn[i]}", Clips.Length + i);
            }

            foreach (var pose in new[] { Kneel, Fall })
            {
                transition.AddInput(pose);
                blend.AddNode(pose, new AnimationNodeAnimation { Animation = $"{Moves}/{pose}" }, new Vector2(0, transition.InputCount * 150));
                blend.ConnectNode(Transition, transition.InputCount - 1, pose);
            }
        }

        changes = transition;
        blend.ConnectNode("output", 0, Transition);

        // The tree is a child of the body's root, its root node (".."), so its tracks (%GeneralSkeleton:<bone>) resolve.
        tree = new AnimationTree { TreeRoot = blend };
        tree.AddAnimationLibrary("", GD.Load<AnimationLibrary>(LibraryPath));
        if (Who.IsPerson)
        {
            tree.AddAnimationLibrary(Moves, GD.Load<AnimationLibrary>(MovesPath));
        }

        body.AddChild(tree);
        // A transition has no input until one is asked for: without this the body stands in its rest pose.
        tree.Set(TransitionRequest, Playing.Clip);
        tree.Active = true;

        skeleton = body.GetNode<Skeleton3D>("%GeneralSkeleton");
        AddFeet(skeleton);
        if (Who.IsPerson)
        {
            Face = PersonFace.AddTo(skeleton, Who.Measures);
        }

        void AddMovement(string clip, string animation, int input)
        {
            transition.AddInput(clip);
            blend.AddNode(clip, new AnimationNodeAnimation { Animation = animation }, new Vector2(0, input * 150));
            blend.AddNode($"{clip}Rate", new AnimationNodeTimeScale(), new Vector2(200, input * 150));
            blend.ConnectNode($"{clip}Rate", 0, clip);
            blend.ConnectNode(Transition, input, $"{clip}Rate");
        }
    }

    /// <summary>
    /// Adds, under the skeleton and in this order: the pass that lowers the hips and puts the IK targets on the ground,
    /// one <see cref="TwoBoneIK3D"/> with a setting per leg, and the pass that tilts the feet onto the slope.
    /// </summary>
    private void AddFeet(Skeleton3D skeleton)
    {
        Stance = Who.IsPerson ? new Stance() : null;
        if (Who.IsPerson)
        {
            skeleton.AddChild(turned = new LegsTurned { Name = "LegsTurned", Active = false });
        }

        feetOnGround = new FeetOnGround { Name = "FeetOnGround", Ground = ground, Standing = this, Stance = Stance, Active = false };
        var legs = new TwoBoneIK3D { Name = "Legs", Active = false };
        var tilt = new FeetOnGround { Name = "FeetTilt", Lead = feetOnGround, Active = false };
        feetOnGround.Legs = legs;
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
            if (turned is not null)
            {
                turned.Knees[i] = (pole, pole.Position);
            }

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
        var on = ground is not null && posed is null
            && (camera is null || GlobalPosition.DistanceSquaredTo(camera.GlobalPosition) <= IkMetres * IkMetres);
        if (on != feetOn)
        {
            foreach (var modifier in feetModifiers)
            {
                modifier.Active = on;
            }

            feetOn = on;
        }

        Choose(delta);
    }

    /// <summary>
    /// For a check that needs no frames: stops the body's own frame updates, then picks the clip and moves the movement
    /// on by <paramref name="delta"/> seconds, now.
    /// </summary>
    internal void AdvanceByHand(double delta)
    {
        if (tree is null)
        {
            return;
        }

        SetProcess(false);
        tree.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        Choose(delta);
        tree.Advance(delta);
    }

    /// <summary>Picks the clip and its rate from the shown speed, and turns the legs to where it goes; a new clip is cross-faded to.</summary>
    private void Choose(double delta)
    {
        if (tree is null)
        {
            return;
        }

        var pick = hold.Pick(speed, LegLengthRatio);
        if (turned is not null)
        {
            pick = Gait.AsSaid(Gait.OfPeople(pick, speed, LegLengthRatio), Strolls, speed, LegLengthRatio);
            way.Go(posed is null ? speed : 0, Way, delta, IsShouldered, ChestTurned, aims);
            turned.Turn(way.Legs, way.Hips, way.Chest);
            Stance!.LegsTurned = turned.Legs;
            pick = pick with { PlayRate = pick.PlayRate * way.Along };
        }

        Stance?.Stands = pick.Clip == Gait.Idle;
        if (posed is not null)
        {
            return;
        }

        if (pick == Playing)
        {
            return;
        }

        tree.Set(Rates[pick.Clip], pick.PlayRate);
        if (pick.Clip != Playing.Clip)
        {
            changes!.XfadeTime = FadeSeconds;
            tree.Set(TransitionRequest, pick.Clip);
        }

        Playing = pick;
    }
}
