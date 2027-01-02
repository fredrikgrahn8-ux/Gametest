using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using Gametest.Client.Net;
using Gametest.Generators;
using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules;
using Gametest.Rules.Bodies;
using Gametest.Rules.Camera;
using Gametest.Rules.Gui;
using Gametest.Rules.People;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The test match on the small world's ground, drawn by Terrain3D at 2.3 m (<see cref="GroundView"/>, baked off the
/// main thread). The own player is a person that stands on the drawn ground with Godot's physics, moved by the keys
/// and the mouse; it is held until the ground's collision is under it, and no state is sent before it first stands.
/// The others are drawn behind through the interpolator, by as much as their states arrive apart (at least 150 ms),
/// at the ground's own height at the server's x and z. A <see cref="PutBack"/> glides the own body back to the
/// put-back state over 150 ms, and the next states are sent from there. With the smoke flag it runs headless, draws
/// no ground, never moves, and quits. With a timeline, the player of timelines presses the input actions from the
/// moment the own player first stands, in place of the keys. Shift (the
/// action <c>run</c>) runs, but not backward; left Ctrl, or the pad's B button (the action <c>creep</c>), creeps at 1.5 m/s and wins
/// over run; X (the action <c>stroll</c>) goes over between the jog and the calm walk (<see cref="PaceChoice"/>); the line at the top tells how another player takes in this one. Tab (the action
/// <c>mark</c>) marks the nearest other, or lets go of the mark; the line under it shows the lock and the marked
/// player's suit, and an orange ring lies at the marked player's feet. 1 (the action <c>fire</c>) fires an aimed shot
/// at the marked player. The own suit is at the bottom left, a hit on the own player flashes in red for a second, and
/// a downed player no longer moves. A carried load slows the pace speeds above (CarriedLoad.SpeedCmPerSecond),
/// the cheat climb excepted. The lines named here are the old screen's, which F3 brings back; the quiet screen and its
/// keys are in <c>MatchGui.cs</c>.
/// </summary>
public partial class Match : Node3D
{
    private const float CheatSpeedFactor = 3f;
    private const int BorderHalfMetres = 50;
    private const float LiftMetres = 0.5f;
    private const ulong CollisionWaitMs = 2_000;
    private const float FallLimitMetres = 5f;
    private const float BorderLiftMetres = 0.04f;
    private const string HitchOption = "--hitch-every=";
    private const int HitchMs = 300;

    // Set to anything, both windows of a test match draw as always, whichever is in front (WindowBehind): a way back without another build. The second window has it from the first.
    private const string DrawBothVariable = "GAMETEST_DRAW_BOTH";

    private const int FallsBeforeWarning = 3;
    private const ulong SmokeWelcomeLimitMs = 15_000;
    private const long HitShownMs = 1_000;
    private const ulong RefusalShownMs = 3_000;
    private const int PickUpReachCm = 200;

    private readonly Dictionary<int, (Player Node, Interpolator Interpolator, GaitTracker Gait)> others = [];

    // What was last told of each other player.
    private readonly Dictionary<int, Other> othersTold = [];

    private PackedScene playerScene = null!;
    private Camera3D camera = null!;
    private Label status = null!;
    private Label cellServerLine = null!;
    private BorderView border = null!;
    private BuoyView buoys = null!;
    private CoarseView coarse = null!;
    private WorkSiteView workSites = null!;
    private SiloView silo = null!;
    private OutpostHud outpost = null!;

    // Only where the server has said that the fallen car is there.
    private CarView? car;
    private TraceView traces = null!;
    private CrateView crates = null!;
    private LandView? land;

    // What covers it until it can be seen without a stop.
    private LandStart? start;
    private Label controlsLine = null!;
    private Connection? connection;
    private IPAddress address = IPAddress.Loopback;
    private bool smoke;
    private ulong smokeSendingMs = ClientOptions.DefaultSmokeSeconds * 1_000UL;
    private Timeline? timeline;
    private int? slot;
    private ControlHandoff? handoff;
    private ComradeHud comrade = null!;
    private bool hasControls;

    // What was held already when the screen that the match begins with went away.
    // The engine's own names of the actions, which are asked for in every picture: a text given instead makes a new name each time.
    private static readonly Dictionary<string, StringName> actionNames = InputMap.GetActions().ToDictionary(a => a.ToString());
    private readonly KeysFromBefore keys = new([.. actionNames.Keys], a => Input.IsActionPressed(actionNames[a]), a => Input.GetActionStrength(actionNames[a]));

    // Until when the other window is asked to take the controls, and when it is asked next.
    private ulong askingUntilMs;
    private ulong askNextAtMs;

    /// <summary>
    /// Whether the gamepad plays this window, and the pointer is hidden: set by a gamepad button or a stick beyond the dead zone;
    /// cleared by the mouse, by <c>release_mouse</c>, a hand-over or the controls leaving the window.
    /// </summary>
    private bool gamepadPlays;

    /// <summary>Keeps the pointer in sight after <c>release_mouse</c>: a stick that was held through it goes on moving and turning, and hides the pointer only once it has been let go.</summary>
    private readonly StickGuard stickGuard = new();

    /// <summary>Whether the right stick looked last frame; only for the log line where it starts and stops.</summary>
    private bool stickLooked;
    private Label handoffLine = null!;
    private Label childLine = null!;
    private Label perceptionLine = null!;
    private readonly PerceptionShown perceptionShown = new();
    private ulong perceptionLineAtMs;
    private Label lockLine = null!;
    private Label warningLine = null!;
    private Label sensorLine = null!;
    private bool? sensorNotices;
    private MeshInstance3D lockRing = null!;
    private readonly MarkHeld markHeld = new();
    private You? lastYou;

    /// <summary>Whether a shot has slowed the own player, who can only walk: as the newest world state has it.</summary>
    private bool OnlyWalks => lastYou?.OnlyWalksTurns > 0;

    private Label channelsPanel = null!;
    private Label suitLine = null!;
    private Label hitLine = null!;
    private Label backpackLine = null!;
    private Label chargeLine = null!;
    private Label lampLine = null!;
    private Label refusalLine = null!;
    private Label inBackpackLine = null!;
    private Label handsLine = null!;
    private Label wornLine = null!;
    private Label movingLine = null!;
    private Label abilityBar = null!;
    private Label disturbanceLine = null!;
    private string disturbanceKey = "";
    private int toolInHand;
    private ThingKind? toolKind;
    private int lastHeld;
    private int usedSlot;
    private ulong usedAtMs;
    private bool padAbility1Pressed;
    private bool padAbility2Pressed;
    private Label stepsPanel = null!;
    private int oreTold = Silo.Ore;
    private Label workLine = null!;
    private Label holdsOnLine = null!;
    private ulong refusalAtMs;
    private byte[]? places;
    private int movingThingId;
    private byte movingTo;
    private int movingTurnsLeft;
    private ulong movingAtMs;
    private string movingKey = "";
    private CrateRecipe? movingRecipe;
    private byte movingFrom;
    private CrateRecipe? movingOutRecipe;
    private List<(ThingKind Kind, GearPlace Place)> carriedKinds = [];
    private bool lampWanted;
    private WorkHold workHold = new();
    private bool workHeld;
    private WorkWay wayWanted = WorkWay.Safe;
    private bool padRunPressed;
    private bool padShoulder;
    private JobNow? job;
    private ulong jobAtMs;
    private readonly StoopsForThings stoops = new();
    private static readonly string[] TapActions =
    [
        "way", "safely", "mark", "channels", "pick_up", "give", "lamp", "hand", "wear", "old_screen", "bag", "fire", "ability_1", "ability_2",
        "come_along", "stroll", "shoulder",
    ];

    // Jog or walk, by the key that goes over between them.
    private readonly PaceChoice pace = new();

    private readonly KeyTaps taps = new();
    private string workKey = "";
    private int lampThingId;
    private List<(int Id, CrateRecipe Recipe)> lampCarried = [];
    private int[]? lampCharges;
    private string lampKey = "";
    private ThingSeen[] carried = [];
    private int carriedG;
    private readonly HitShown hitShown = new(HitShownMs);
    private ulong hitLineAtMs;
    private bool downed;
    private int? childPid;
    private string childLog = "";
    private ulong childStartedAtMs;
    private string? childShown;
    private SecondWindowJoin? secondJoin;
    private bool childJoined;

    private GroundView ground = null!;
    private CharacterBody3D body = null!;
    private float capsuleHalf;
    private bool groundReady;
    private bool bodyPlaced;
    private bool held = true;
    private ulong heldSinceMs;
    private bool standing;
    private Vector2 wish;
    private readonly PutBackGlide glide = new();
    private int falls;
    private bool stoppedAtEdge;
    private double hitchEverySeconds;
    private double sinceHitch;

    /// <summary>
    /// Whether the own body is kept off ground the server would refuse (<see cref="StepGuard"/>): the seam Task 5's
    /// <c>--cheat-*</c> start options turn off, so a cheating client walks where it likes and the server must catch it.
    /// </summary>
    private bool predictGround = true;

    // What the window says while its player waits to be let in again; null when it does not.
    private string? letInSoon;

    /// <summary>Test only (<c>--cheat-speed</c>): the own body moves at <see cref="CheatSpeedFactor"/> times run speed.</summary>
    private bool cheatSpeed;

    /// <summary>Test only (<c>--cheat-climb</c>): the own body runs the way it faces, whatever the ground.</summary>
    private bool cheatClimb;
    private IReadOnlyList<BorderSegment> borders = [];

    private Welcome? welcome;
    private Player? own;

    /// <summary>The world's time of day, set from the Welcome and every Positions; it drives the Sun and the sky.</summary>
    private readonly DayClock dayClock = new();
    private DirectionalLight3D sun = null!;

    /// <summary>The scene's own Sun basis; the day's light turns it, so at T0 it stays exactly as the scene has it.</summary>
    private Basis sceneSun;

    /// <summary>The scene Sun's own <c>shadow_enabled</c>, kept while the sun gives light.</summary>
    private bool sceneSunShadow;
    private Godot.Environment sky = null!;

    /// <summary>The world's weather (0 clear, 1 fog, 2 rain), set from the Welcome and every Positions.</summary>
    private byte weather;

    /// <summary>The weather whose fog and rain are set now; -1 before the first look is applied.</summary>
    private int shownWeather = -1;

    /// <summary>The rain around the camera, made in code; hidden unless it rains.</summary>
    private CpuParticles3D rain = null!;

    /// <summary>The own body's shown speed in metres per second, not smoothed (<see cref="Gait.OwnShownSpeed"/>).</summary>
    private double ownShownSpeed;

    /// <summary>Which way the own body last went, as a heading in degrees.</summary>
    private double ownShownBearing;

    private float x;
    private float z;
    private double headingDegrees;

    /// <summary>The camera's turn around the character, beside the heading: where it was put, or on its way back; in degrees.</summary>
    private double cameraYawOffset;

    /// <summary>All of the camera's turn beside the heading: <see cref="cameraYawOffset"/>, and what it goes round one who lies with a wall behind.</summary>
    private double CameraYawDegrees => cameraYawOffset + cameraOverFallen.RoundDegreesNow;

    /// <summary>The camera's pitch over the feet, in degrees; today's angle by default.</summary>
    private double cameraPitch = CameraRig.DefaultPitchDegrees;

    /// <summary>The camera's distance from the feet, in metres; today's distance by default.</summary>
    private double cameraDistance = CameraRig.DefaultDistanceMetres;
    private readonly CameraAtWalls cameraAtWalls = new();
    private readonly CameraOverFallen cameraOverFallen = new();

    // The other camera, over the shoulder, when the player has chosen it.
    private ShoulderCamera shoulder = null!;
    private ClientTurns? clientTurns;
    private State lastSent = new(0, 0, 0);
    private Roster? roster;
    private View? view;
    private ulong startedAtMs;
    private ulong welcomedAtMs;
    private bool finished;

    /// <summary>The first of the two ports a test match's windows reach each other on; set before the node enters the tree.</summary>
    public int HandoffPort { get; set; } = HandoffPorts.First;

    /// <summary>
    /// Sets where to connect, whether this is the smoke run and how long a smoke client sends before it quits;
    /// called before the node enters the tree.
    /// </summary>
    public void Setup(IPAddress gatewayAddress, bool smokeRun, int? testMatchSlot = null, int smokeSeconds = ClientOptions.DefaultSmokeSeconds)
    {
        address = gatewayAddress;
        smoke = smokeRun;
        slot = smokeRun ? null : testMatchSlot;
        smokeSendingMs = (ulong)smokeSeconds * 1_000UL;
    }

    /// <summary>
    /// Has the player of timelines press <paramref name="played"/> from the Welcome on; this window then holds the
    /// controls without focus. Called before the node enters the tree.
    /// </summary>
    public void PlayTimeline(Timeline played) => timeline = played;

    /// <summary>
    /// Has the first window of a test match watch the second process <paramref name="pid"/> on its HUD until the
    /// other player appears; called before the node enters the tree.
    /// </summary>
    public void WatchSecondWindow(int pid, string logFile, bool joined = false)
    {
        childPid = pid;
        childLog = logFile;
        childJoined = joined;
    }

    public override void _Ready()
    {
        playerScene = GD.Load<PackedScene>("res://Player.tscn");
        camera = GetNode<Camera3D>("Camera");
        shoulder = new ShoulderCamera(!smoke && timeline is null);
        status = GetNode<Label>("Hud/Status");
        ground = GetNode<GroundView>("Ground");
        body = GetNode<CharacterBody3D>("Body");
        sun = GetNode<DirectionalLight3D>("Sun");
        sceneSun = sun.Basis;
        sceneSunShadow = sun.ShadowEnabled;
        sky = GetNode<WorldEnvironment>("Environment").Environment;
        rain = MakeRain();
        AddChild(rain);
        capsuleHalf = ((CapsuleShape3D)GetNode<CollisionShape3D>("Body/Shape").Shape).Height / 2;
        border = new BorderView { Name = "Border" };
        AddChild(border);
        buoys = new BuoyView { Name = "Buoys" };
        AddChild(buoys);
        traces = new TraceView { Name = "Traces" };
        AddChild(traces);
        crates = new CrateView { Name = "Crates" };
        AddChild(crates);
        coarse = new CoarseView { Name = "Coarse" };
        AddChild(coarse);
        workSites = new WorkSiteView { Name = "WorkSites", Visible = false };
        AddChild(workSites);
        silo = new SiloView { Name = "Silo", Visible = false };
        AddChild(silo);
        if (!smoke)
        {
            land = new LandView(new LookChoice(OS.GetCmdlineUserArgs(), LookSettings.Load(), RenderingServer.GetVideoAdapterType() == RenderingDevice.DeviceType.IntegratedGpu, sharesCard: slot is not null))
            {
                Pressed = look => says.Say(new Word(WordKind.Look, (int)look), (long)Time.GetTicksMsec()),
            };
            AddChild(land);
            land.Meet(ground, camera, GetNode<WorldEnvironment>("Environment"), sun, silo, crates, buoys);
            land.Meet(traces, border);
            AddChild(new StopWatcher { Name = "Stops", IsSeen = () => land is { IsShown: true, IsCovered: false } });
            if (land.Look != LandLook.Old && timeline is null)
            {
                start = new LandStart(land, camera, sun);
                AddChild(start);
            }
        }

        outpost = new OutpostHud { Name = "Outpost" };
        AddChild(outpost);
        controlsLine = new Label
        {
            Text = "A click or F1 in the other window, or Back on the gamepad there, gives the controls here",
            Visible = false,
            Position = new Vector2(16, 44),
        };
        handoffLine = new Label { Visible = false, Position = new Vector2(16, 72), Modulate = Colors.Orange };
        cellServerLine = new Label
        {
            Visible = false,
            AnchorLeft = 1,
            AnchorRight = 1,
            OffsetLeft = -316,
            OffsetRight = -16,
            OffsetTop = 12,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        var hud = MakeScreen(GetNode("Hud"));
        hud.AddChild(cellServerLine);
        hud.AddChild(controlsLine);
        hud.AddChild(handoffLine);
        childLine = new Label
        {
            Visible = false,
            AnchorRight = 1,
            OffsetLeft = 16,
            OffsetRight = -16,
            OffsetTop = 100,
            AutowrapMode = TextServer.AutowrapMode.Arbitrary,
        };
        hud.AddChild(childLine);
        perceptionLine = new Label
        {
            Visible = false,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            OffsetLeft = -300,
            OffsetRight = 300,
            OffsetTop = 12,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        perceptionLine.AddThemeFontSizeOverride("font_size", 24);
        hud.AddChild(perceptionLine);
        lockLine = new Label
        {
            Visible = false,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            OffsetLeft = -300,
            OffsetRight = 300,
            OffsetTop = 48,
            HorizontalAlignment = HorizontalAlignment.Center,
            Modulate = Colors.Orange,
        };
        lockLine.AddThemeFontSizeOverride("font_size", 24);
        hud.AddChild(lockLine);
        warningLine = new Label
        {
            Visible = false,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            OffsetLeft = -300,
            OffsetRight = 300,
            OffsetTop = 84,
            HorizontalAlignment = HorizontalAlignment.Center,
            Modulate = Colors.Orange,
        };
        warningLine.AddThemeFontSizeOverride("font_size", 24);
        hud.AddChild(warningLine);
        sensorLine = new Label
        {
            Visible = false,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            OffsetLeft = -300,
            OffsetRight = 300,
            OffsetTop = 120,
            HorizontalAlignment = HorizontalAlignment.Center,
            Modulate = Colors.White,
        };
        sensorLine.AddThemeFontSizeOverride("font_size", 24);
        hud.AddChild(sensorLine);
        suitLine = new Label
        {
            Visible = false,
            AnchorTop = 1,
            AnchorBottom = 1,
            OffsetLeft = 16,
            OffsetRight = 416,
            OffsetTop = -48,
            OffsetBottom = -12,
        };
        suitLine.AddThemeFontSizeOverride("font_size", 24);
        hud.AddChild(suitLine);
        backpackLine = new Label
        {
            Visible = false,
            AnchorTop = 1,
            AnchorBottom = 1,
            OffsetLeft = 16,
            OffsetRight = 516,
            OffsetTop = -84,
            OffsetBottom = -48,
        };
        backpackLine.AddThemeFontSizeOverride("font_size", 24);
        hud.AddChild(backpackLine);
        chargeLine = new Label
        {
            Visible = false,
            AnchorTop = 1,
            AnchorBottom = 1,
            OffsetLeft = 16,
            OffsetRight = 516,
            OffsetTop = -120,
            OffsetBottom = -84,
        };
        chargeLine.AddThemeFontSizeOverride("font_size", 24);
        hud.AddChild(chargeLine);
        lampLine = new Label
        {
            Visible = false,
            AnchorTop = 1,
            AnchorBottom = 1,
            OffsetLeft = 16,
            OffsetRight = 516,
            OffsetTop = -156,
            OffsetBottom = -120,
        };
        lampLine.AddThemeFontSizeOverride("font_size", 24);
        hud.AddChild(lampLine);
        refusalLine = new Label
        {
            Visible = false,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            OffsetLeft = -300,
            OffsetRight = 300,
            OffsetTop = 300,
            HorizontalAlignment = HorizontalAlignment.Center,
            Modulate = Colors.Orange,
        };
        refusalLine.AddThemeFontSizeOverride("font_size", 24);
        hud.AddChild(refusalLine);
        inBackpackLine = GearLine(hud, -192, -156);
        handsLine = GearLine(hud, -228, -192);
        wornLine = GearLine(hud, -264, -228);
        // The two abilities of the tool in hand, bottom right: below the steps panel, clear of the work line, the
        // channels panel and the bottom-left lines; shown only while a tool is in the tool hand (Ruling 11).
        abilityBar = new Label
        {
            Visible = false,
            HorizontalAlignment = HorizontalAlignment.Right,
            AnchorLeft = 1,
            AnchorRight = 1,
            AnchorTop = 1,
            AnchorBottom = 1,
            OffsetLeft = -760,
            OffsetRight = -16,
            OffsetTop = -44,
            OffsetBottom = -16,
            GrowHorizontal = Control.GrowDirection.Begin,
        };
        abilityBar.AddThemeFontSizeOverride("font_size", 20);
        hud.AddChild(abilityBar);
        // The disturbance of the step being worked, just above the ability bar and below the steps panel; shown only
        // near the silo and while it has words.
        disturbanceLine = new Label
        {
            Visible = false,
            HorizontalAlignment = HorizontalAlignment.Right,
            AnchorLeft = 1,
            AnchorRight = 1,
            AnchorTop = 1,
            AnchorBottom = 1,
            OffsetLeft = -760,
            OffsetRight = -16,
            OffsetTop = -80,
            OffsetBottom = -48,
            GrowHorizontal = Control.GrowDirection.Begin,
            Modulate = Colors.Orange,
        };
        disturbanceLine.AddThemeFontSizeOverride("font_size", 20);
        hud.AddChild(disturbanceLine);
        movingLine = new Label
        {
            Visible = false,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            OffsetLeft = -300,
            OffsetRight = 300,
            OffsetTop = 156,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        movingLine.AddThemeFontSizeOverride("font_size", 24);
        hud.AddChild(movingLine);
        stepsPanel = new Label
        {
            Visible = false,
            HorizontalAlignment = HorizontalAlignment.Right,
            AnchorLeft = 1,
            AnchorRight = 1,
            AnchorTop = 0.5f,
            AnchorBottom = 0.5f,
            // Wide enough for the longest step line at 1280 x 720, and still clear of the channels panel's text on
            // the left; a line wider than the box grows it leftwards, never past the right edge.
            OffsetLeft = -820,
            OffsetRight = -16,
            OffsetTop = -130,
            OffsetBottom = 200,
            GrowHorizontal = Control.GrowDirection.Begin,
        };
        stepsPanel.AddThemeFontSizeOverride("font_size", 18);
        hud.AddChild(stepsPanel);
        workLine = new Label
        {
            Visible = false,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            OffsetLeft = -300,
            OffsetRight = 300,
            OffsetTop = 192,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        workLine.AddThemeFontSizeOverride("font_size", 24);
        hud.AddChild(workLine);
        // Below the work line: this window holds the work key for the player who went to the other one.
        holdsOnLine = new Label
        {
            Text = WorkHold.Words,
            Visible = false,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            OffsetLeft = -300,
            OffsetRight = 300,
            OffsetTop = 228,
            HorizontalAlignment = HorizontalAlignment.Center,
            Modulate = Colors.Orange,
        };
        holdsOnLine.AddThemeFontSizeOverride("font_size", 24);
        hud.AddChild(holdsOnLine);
        comrade = new ComradeHud { Name = "Comrade" };
        AddChild(comrade);
        channelsPanel = new Label
        {
            Visible = false,
            HorizontalAlignment = HorizontalAlignment.Left,
            AnchorTop = 0.5f,
            AnchorBottom = 0.5f,
            OffsetLeft = 16,
            OffsetRight = 516,
            OffsetTop = -100,
            OffsetBottom = 100,
        };
        channelsPanel.AddThemeFontSizeOverride("font_size", 20);
        hud.AddChild(channelsPanel);
        hitLine = new Label
        {
            Visible = false,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            AnchorTop = 0.5f,
            AnchorBottom = 0.5f,
            OffsetLeft = -300,
            OffsetRight = 300,
            OffsetTop = -80,
            OffsetBottom = -40,
            HorizontalAlignment = HorizontalAlignment.Center,
            Modulate = Colors.Red,
        };
        hitLine.AddThemeFontSizeOverride("font_size", 32);
        hud.AddChild(hitLine);
        lockRing = BuildLockRing();
        AddChild(lockRing);
        childStartedAtMs = Time.GetTicksMsec();
        WatchChild();

        AddSound();
        connection = new Connection(address, smoke ? [] : PersonKey.Of(slot));
        connection.Connected += OnConnected;
        connection.Refused += OnRefused;
        connection.Lost += OnLost;
        connection.Received += OnReceived;
        connection.Connect();
        startedAtMs = Time.GetTicksMsec();
        status.Text = $"Connecting to {address}…";

        if (smoke)
        {
            return;
        }

        hitchEverySeconds = HitchAsked(OS.GetCmdlineUserArgs());
        var asked = ClientOptions.Parse(OS.GetCmdlineUserArgs());
        cheatSpeed = asked.CheatSpeed;
        cheatClimb = asked.CheatClimb;
        if (cheatSpeed || cheatClimb)
        {
            predictGround = false;
            GD.Print($"match: CHEATING for the test (speed {cheatSpeed}, climb {cheatClimb}); the server should put this window back");
        }

        if (GroundView.Loads)
        {
            _ = Bake();
        }
        else
        {
            GD.PrintErr("match: the Terrain3D class is not registered, the extension did not load");
            start?.GiveUp();
            SayFault("Terrain3D did not load: the ground cannot be drawn.");
            QuitTimeline("Terrain3D did not load");
        }

        if (slot is { } s)
        {
            if (!WasIn)
            {
                TestMatch.PlaceWindow(s);
            }

            try
            {
                handoff = new ControlHandoff(s, HandoffPort);
                if (OS.HasEnvironment(DrawBothVariable))
                {
                    GD.Print($"match: {DrawBothVariable} is set, and both windows draw as always");
                }
                else if (timeline is null && !OS.HasFeature("movie"))
                {
                    // A film and a run of frames are given each picture its time, and nobody is in front of them.
                    AddChild(new WindowBehind(handoff, () => land is { IsShown: true, IsReady: true, IsCovered: false } && start?.IsSeen != false));
                }
            }
            catch (SocketException)
            {
                handoffLine.Text = $"F1 hand-over unavailable: port {HandoffPorts.Of(s, HandoffPort)} is in use (is another test match running?)";
                handoffLine.Visible = true;
                says.Trouble();
            }
        }

        // In a test match the controls follow focus and nothing else; a single window, or one played by a
        // timeline (a movie run has no focus to follow), always has them.
        SetControls(timeline is not null || slot is null || DisplayServer.WindowIsFocused());
    }

    public override void _ExitTree()
    {
        MouseIsLetGo();
        connection?.Dispose();
        connection = null;
        handoff?.Dispose();
        handoff = null;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMWindowFocusOut)
        {
            // Also in the only window, which keeps the controls: the button may come up in another.
            MouseIsLetGo(putBack: false);
        }

        if (what == NotificationWMWindowFocusIn)
        {
            mouseHand.Focused((long)Time.GetTicksMsec());
        }

        if (what == NotificationWMMouseExit)
        {
            pointerAt = null;
        }

        if (what == NotificationWMCloseRequest)
        {
            // Before anything is taken down: the engine can fail at that, and the body's seconds count from the goodbye.
            connection?.Dispose();
            connection = null;
        }

        if (smoke || slot is null || timeline is not null)
        {
            return;
        }

        if (what == NotificationWMWindowFocusIn)
        {
            SetControls(true);
        }
        else if (what == NotificationApplicationFocusOut)
        {
            // On Windows this comes with every key let go, a frame before the window says that it lost the focus: a click
            // in the other window is a hand-over as F1 is.
            workHold.HandOver((long)Time.GetTicksMsec());
        }
        else if (what == NotificationWMWindowFocusOut)
        {
            SetControls(false);
        }
    }

    private void SetControls(bool value)
    {
        hasControls = value;
        bagHand.LetGo();
        stackHand.LetGo();

        // Where it has gone meanwhile was not heard here.
        pointerAt = null;
        askingUntilMs = 0;
        gamepadPlays = false;
        controlsLine.Visible = !value;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        if (heardWindow.Keys(value) is { } other)
        {
            handoff?.SayHears(other);
        }
    }

    /// <summary>
    /// Asks the other window to take the controls, until it has. Once is not always enough: Windows takes back the leave to
    /// come to the front at the next key, and that may be F1 itself going up.
    /// </summary>
    private void AskOtherToTake(ulong now)
    {
        if (handoff is null || now >= askingUntilMs || now < askNextAtMs)
        {
            return;
        }

        TestMatch.AllowOtherToTakeFront();
        handoff.SendTake();
        askNextAtMs = now + 100;
    }

    public override void _Process(double delta)
    {
        taps.NextFrame();

        // A drawn timeline asks from its second step on. Whether the Welcome is there in the first is up to the clock, and since the
        // first steps are not even, the figures would stand a part of a frame further into their movements.
        if (timeline is null || Engine.GetProcessFrames() > 0)
        {
            connection?.Poll();
        }

        if (handoff?.PollTake() == true)
        {
            DisplayServer.WindowMoveToForeground();
        }

        LookAtHeard();
        AskOtherToTake(Time.GetTicksMsec());
        WatchChild();
        keys.Look(land?.IsCovered == true || stackHand.Asks is not null);
        if (finished)
        {
            return;
        }

        ShowDayLight();
        if (dayClock.HasTime)
        {
            land?.Tell(dayClock.Now((long)Time.GetTicksMsec()), weather, delta);
        }

        var now = Time.GetTicksMsec();
        if (smoke)
        {
            SmokeClock(now);
        }

        if (perceptionLine.Visible && now - perceptionLineAtMs >= (ulong)PerceptionShown.ForgetAfterMs)
        {
            ShowPerception("");
        }

        if (refusalLine.Visible && now - refusalAtMs >= RefusalShownMs)
        {
            refusalLine.Visible = false;
        }

        ShowMoving(now);
        if (hitShown.Goes((long)now, isSeen: start?.IsSeen != false))
        {
            hitLine.Visible = false;
            GD.Print("match: no hit line");
        }

        LookAtLeaving((long)now);
        LookAtScreen(now);
        if (welcome is null || own is null)
        {
            return;
        }

        LookAtWork(now);

        // Q, or on the pad the run stick pressed while work is held, changes the way of the next step (Ruling 6).
        var wayPressed = Tapped("way");
        if (Plays
            && !(job?.Safely ?? false)
            && JobText.ChangesWay(wayPressed, workHeld, padRunPressed)
            && JobText.Shows(welcome.Silo, (int)Math.Round(x * 100f), (int)Math.Round(z * 100f)))
        {
            wayWanted = WorkWays.Next(wayWanted);
            GD.Print($"match: way {WorkWays.Name(wayWanted)}");
        }

        padRunPressed = false;

        // K asks to do it all safely, or to stop. Doing it all safely is always the safe way, so the way wanted follows it.
        var safelyPressed = Tapped("safely");
        if (Plays
            && JobText.AsksSafely(safelyPressed, workHeld)
            && JobText.Shows(welcome.Silo, (int)Math.Round(x * 100f), (int)Math.Round(z * 100f)))
        {
            var on = !(job?.Safely ?? false);
            if (on)
            {
                wayWanted = WorkWay.Safe;
                says.AskedSafely((long)now);
            }

            connection?.SendReliable(new DoSafely(on));
            GD.Print(on ? "match: asks to do it all safely" : "match: asks to stop doing it all safely");
        }

        NumberKeys(now);
        LookAtFight((long)now);
        if (usedSlot != 0 && now >= usedAtMs + (ulong)AbilityText.UsedMs)
        {
            usedSlot = 0;
            ShowAbilities();
        }

        if (pace.Look(new(Plays, Tapped("stroll"), keys.IsDown("creep"), keys.IsDown("run"), downed, WayAsked(), OnlyWalks), (long)now))
        {
            screenAtMs = 0;
            GD.Print(pace.Shown.Walks ? "match: walks" : "match: jogs");
        }

        LookAtMouse(delta);

        // A downed player reads no movement: the server holds its place, and no stale input is left to send.
        wish = Plays && !downed && standing && !workHeld && !HasLoggedOut ? Wish() : Vector2.Zero;
        var along = ComeAlong(delta);
        wish += OnlyWalks ? along.LimitLength(CarriedLoad.SpeedCmPerSecond(FootSpeeds.StrollCmPerSecond, carriedG) / 100f) : along;
        if (!BodyInPlay && glide.At((long)now) is { } back)
        {
            x = (float)(back.XCm / 100.0);
            z = (float)(back.ZCm / 100.0);
        }

        if (Plays)
        {
            if (Tapped("mark"))
            {
                PressMark((long)now);
            }

            if (outpost.RowKeys(taps) is { } moved)
            {
                connection?.SendReliable(moved);
            }

            if (Tapped("channels"))
            {
                channelsPanel.Visible = !channelsPanel.Visible;
                GD.Print(channelsPanel.Visible ? "match: channels open" : "match: channels closed");
                if (channelsPanel.Visible)
                {
                    ShowChannels();
                }
            }

            BackpackKeys();
        }

        ShowLock((long)now);
        ShowJob(now);

        var stickLooks = Plays && Playing && StickLooks;
        if (stickLooks != stickLooked)
        {
            // A line where the stick starts and stops looking, so a run's log shows what it turned.
            GD.Print(string.Create(
                CultureInfo.InvariantCulture,
                $"match: the right stick {(stickLooks ? "looks" : "rests")} at heading {headingDegrees:0.0}°, pitch {cameraPitch:0.0}°"));
            stickLooked = stickLooks;
        }

        if (stickLooks)
        {
            // The right stick, read each frame with the actions' dead zone. A stick resting inside it is not pressed,
            // and leaves the heading and the camera exactly as they were.
            var turn = Gamepad.StickDegrees(Axis("look_left", "look_right"), CameraSettings.StickDegreesPerSecond, delta);
            Look(turn, Gamepad.StickDegrees(Axis("look_up", "look_down"), CameraSettings.StickDegreesPerSecond, delta));
            StickTurned(turn, delta);
        }

        own.Place(OwnFeet(), headingDegrees);
        ownShownSpeed = Gait.OwnShownSpeed(ownShownSpeed, OwnSpeed(), glide.Target is not null);
        own.ShownSpeed = ownShownSpeed;
        ownShownBearing = glide.Target is null && BodyInPlay && body.GetRealVelocity() is var goes && new Vector2(goes.X, goes.Z).Length() >= Gait.IdleBelow ? Gait.Bearing(goes.X, goes.Z) : ownShownBearing;
        own.ShownWay = ownShownBearing - headingDegrees;
        if (padsOffset != 0 && !keys.IsDown("free_look"))
        {
            var left = CameraRig.ReturnTowardZero(padsOffset, CameraSettings.FreeLookReturnDegreesPerSecond, delta);
            (cameraYawOffset, padsOffset) = (Wrap(cameraYawOffset - padsOffset + left), left);
        }

        // A tap can be shorter than a frame: then it was pressed in this one and is up already.
        var shoulderDown = taps.IsDown("shoulder", keys.IsDown("shoulder")) || padShoulder;
        padShoulder &= Input.IsActionPressed(actionNames["wear"]);
        shoulder.Look(Plays && stackHand.Asks is null ? shoulderDown : null, delta);
        PlaceCamera();
        buoys.Refresh(camera.GlobalPosition, OnGround);
        coarse.Refresh(OwnFeet());
        LookAtDistress();
        workSites.Place(OnGround);
        silo.Place(OnGround);
        if (groundReady && car is not null)
        {
            car.Place(OnGround);
        }

        outpost.Refresh(OnGround, groundReady, (int)Math.Round(x * 100f), (int)Math.Round(z * 100f));

        Hitch(delta);

        foreach (var (node, interpolator, gait) in others.Values)
        {
            if (interpolator.Sample((long)now) is { } state)
            {
                node.Place(OnGround(state.XCm, state.ZCm), state.HeadingCentiDegrees / 100.0);
                // Every frame: a position held still is how the tracker sees a stop (GaitTracker.StallMs).
                gait.Observe((long)now, node.Position.X, node.Position.Z, state.HeadingCentiDegrees / 100.0);
            }

            node.ShownSpeed = gait.Shown((long)now);
            node.ShownWay = gait.Way;
        }

        ShowDeeds();
        land?.Follow([own, .. others.Values.Select(o => o.Node)], delta);
        ShowShots((long)now);
        FollowTarget();
        LookAtPointed((long)now);

        // The squares and the pointer stand now as this picture has them.
        bagHand.Shows(Input.MouseMode == Input.MouseModeEnum.Visible ? SlotUnderPointer : null);
        if (land?.Drawn(delta, DisplayServer.WindowIsFocused()) == true)
        {
            says.Say(new Word(WordKind.Plainer), (long)Time.GetTicksMsec());
        }
    }

    /// <summary>The way the own player walks for the other window's, when it was asked to come along (<see cref="ComradeTalk"/>).</summary>
    private Vector2 ComeAlong(double delta)
    {
        if (handoff is null)
        {
            return Vector2.Zero;
        }

        var seen = new ComradeSeen(
            x, z, Gametest.Logic.Paces.FromSpeed((int)Math.Round(wish.Length() * 100)), carriedG,
            Controls: hasControls,
            Ready: standing && (connection?.IsUp ?? false),
            Works: workHeld || (job?.Safely ?? false),
            Downed: downed,
            Distress: distress.State);
        return comrade.Look(handoff, seen, Tapped("come_along"), ref headingDegrees, delta);
    }

    /// <summary>
    /// What each player is drawn doing in the highland's look: this window says what it knows, and <see cref="PersonDeeds"/> what that means. A mark is held on to here, for the eyes and the weapon to follow.
    /// </summary>
    private void ShowDeeds()
    {
        if (land is null)
        {
            return;
        }

        var now = (long)Time.GetTicksMsec();
        var target = markHeld.Holds(now) ? markHeld.Target : null;
        var marked = target is not null && others.TryGetValue(target.PlayerId, out var one) ? one.Node : null;
        var known = new OwnKnown
        {
            Job = job,
            IsConnected = connection?.IsUp ?? false,
            HasSilo = welcome!.Silo,
            HoldsWork = workHeld && leaving.MayShoot(serverTurn),
            IsDowned = downed,
            XCm = (int)Math.Round(x * 100f),
            ZCm = (int)Math.Round(z * 100f),
            Way = wayWanted,
            SinceToldMs = now - (long)jobAtMs,
            Speed = ownShownSpeed,
            Creeps = Plays && keys.IsDown("creep"),
            Strolls = pace.Strolls,
            CarriedG = carriedG,
            Hand = toolKind switch { ThingKind.Torch => InHand.Torch, ThingKind.Tool => InHand.Tool, _ => InHand.Weapon },
            HandsBusy = HandsAreBusy,
            Marks = marked is not null,
            Locks = target?.YourLock > 0,
            TakesAim = fight?.Aim is not null || shots.FiresLongAt(OwnId, now) is not null,
            IsLampLit = lampWanted && lampThingId != 0 && lampCarried.Any(c => c.Id == lampThingId),
            Charge = PersonDeeds.ChargeLeft([.. lampCarried.Select(c => c.Recipe)], lampCharges),
        };
        own!.Marks = marked;
        own.Seen = PersonDeeds.OfOwn(known);
        own.IsDown(downed, lastSent, Solids);

        var nodes = others.Select(o => (o.Value.Node, Told: othersTold.GetValueOrDefault(o.Key))).ToArray();
        var seen = PersonDeeds.OfOthers(known, [.. nodes.Select(o => OtherKnownNow(o.Told, o.Node.ShownSpeed, now))]);
        for (var i = 0; i < nodes.Length; i++)
        {
            (nodes[i].Node.Seen, nodes[i].Node.Marks) = (seen[i], seen[i].MarksYou ? own : null);
            nodes[i].Node.IsDown(seen[i].Deed == Deed.Lies, nodes[i].Told?.State ?? default, Solids);
        }
    }

    /// <summary>
    /// Whether work is held, asked every frame. Held, it stands the player still (Ruling 6), facing the work: the view can be turned
    /// meanwhile, and only the camera goes round. It holds only where the steps are shown, beside the silo: elsewhere it neither stops the player
    /// nor works. A window of a test match left with the key held goes on holding it, and says so (<see cref="WorkHold"/>).
    /// </summary>
    private void LookAtWork(ulong now)
    {
        workHold.Look(
            new WorkSeen(
                Partner: slot is not null,
                Controls: Plays,
                KeyDown: WorkKeyDown,
                Beside: JobText.Shows(welcome!.Silo, (int)Math.Round(x * 100f), (int)Math.Round(z * 100f)),
                Downed: downed,
                Connected: connection?.IsUp ?? false,
                Job: job)
            {
                FingerDown = keys.IsDown("work") || (Items is not null && taps.IsDown("pick_up", keys.IsDown("pick_up"))),
            },
            (long)now);
        if (workHold.Held != workHeld)
        {
            workHeld = workHold.Held;
            GD.Print(workHeld ? "match: work held" : "match: work let go");
        }

        says.LookAtHands(HandsAreBusy, (long)now);

        if (workHold.HoldsOn != holdsOnLine.Visible)
        {
            holdsOnLine.Visible = workHold.HoldsOn;
            GD.Print(workHold.HoldsOn ? $"match: {WorkHold.Words}" : "match: no longer holding F for you");
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (BodyInPlay)
        {
            MoveBody(delta);
        }

        SendTick();
    }

    /// <summary>
    /// One physics tick of the turn counter: a state goes out every fourth tick (15 a second at 60 ticks), with the turn
    /// the ticks have counted, so a hitch that runs many ticks in one frame credits its step with the time it took.
    /// Nothing is sent, and the turns are held, before the own player stands on the ground and while it glides back.
    /// </summary>
    private void SendTick()
    {
        if (welcome is null || clientTurns is null || finished)
        {
            return;
        }

        var heldNow = !(smoke || standing) || glide.Target is not null;
        if (clientTurns.Tick(heldNow) is { } at)
        {
            lastSent = OwnState();
            var busy = HandsAreBusy;
            connection?.Send(pace.Tell(at, lastSent, lampWanted, workHeld, (byte)wayWanted, workHold.Presses), shotWaits.MustArrive(busy));
            fight?.Hands(busy);

            // A shot that waited for free hands goes now: the state that says so went the same way as it, so the server has it first.
            var now = (long)Time.GetTicksMsec();
            if (shotWaits.Told(busy, now))
            {
                SendShot(now);
            }
        }
    }

    /// <summary>One physics tick of the own body: a glide back, the hold, or a step by the keys that the ground allows.</summary>
    private void MoveBody(double delta)
    {
        if (glide.At((long)Time.GetTicksMsec()) is { } back)
        {
            Glide(back);
            return;
        }

        if (held)
        {
            Hold();
            return;
        }

        var velocity = body.Velocity;
        if (!body.IsOnFloor())
        {
            velocity += body.GetGravity() * (float)delta;
        }

        velocity.X = wish.X;
        velocity.Z = wish.Y;
        body.Velocity = velocity;
        var before = body.GlobalPosition;
        body.MoveAndSlide();
        KeepOnAllowedGround(before, velocity.Y);
        x = body.GlobalPosition.X + ground.DrawShift;
        z = body.GlobalPosition.Z + ground.DrawShift;
        CatchFall();
        if (!standing && !held && body.IsOnFloor())
        {
            Stand();
        }
    }

    /// <summary>
    /// The client's prediction of the server's step check: a step whose line from the last state sent crosses or ends on
    /// ground the server would refuse (water, a slope over 45°, a solid thing) is undone, and the body only falls where it stood. An
    /// honest player so stops at the water's edge and at a cliff instead of being put back.
    /// </summary>
    private void KeepOnAllowedGround(Vector3 before, float fall)
    {
        if (!predictGround)
        {
            return;
        }

        KeepBesideSolids(before);
        var toXCm = ground.WorldCm(body.GlobalPosition.X);
        var toZCm = ground.WorldCm(body.GlobalPosition.Z);
        // WorldCm keeps a place inside the world, so a body past its end is looked for here: nothing carries it there.
        var pastTheEnd = Math.Abs(body.GlobalPosition.X + ground.DrawShift) > GroundView.InsideCm / 100f
            || Math.Abs(body.GlobalPosition.Z + ground.DrawShift) > GroundView.InsideCm / 100f;
        if (!pastTheEnd && StepGuard.Allows(Ground.SmallWorld, lastSent.XCm, lastSent.ZCm, toXCm, toZCm, Solids))
        {
            stoppedAtEdge = false;
            return;
        }

        body.GlobalPosition = before;
        body.Velocity = new Vector3(0, fall, 0);
        body.MoveAndSlide();
        if (!stoppedAtEdge)
        {
            stoppedAtEdge = true;
            GD.Print(string.Create(
                CultureInfo.InvariantCulture,
                $"match: stopped at ({toXCm / 100f:0.00}, {toZCm / 100f:0.00}) m, ground the server would refuse"));
        }
    }

    /// <summary>The seconds between test hitches asked by <c>--hitch-every=&lt;s&gt;</c>; 0 when none is asked.</summary>
    private static double HitchAsked(IReadOnlyList<string> args) =>
        args.LastOrDefault(a => a.StartsWith(HitchOption, StringComparison.Ordinal)) is { } given
        && double.TryParse(given.AsSpan(HitchOption.Length), NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds)
        && seconds > 0
            ? seconds
            : 0;

    /// <summary>Test only: with <c>--hitch-every=&lt;s&gt;</c>, stalls the main thread for 300 ms every s seconds once standing.</summary>
    private void Hitch(double delta)
    {
        if (hitchEverySeconds <= 0 || !standing)
        {
            return;
        }

        sinceHitch += delta;
        if (sinceHitch < hitchEverySeconds)
        {
            return;
        }

        sinceHitch = 0;
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: hitch of {HitchMs} ms at ({x:0.00}, {z:0.00}) m, turn {clientTurns?.Next}"));
        System.Threading.Thread.Sleep(HitchMs);
    }

    /// <summary>The game cannot go on: the old screen says why, and the quiet one that it is so.</summary>
    private void SayFault(string why)
    {
        status.Text = why;
        status.Modulate = Colors.Red;
        faulty = true;
    }

    /// <summary>In a frames run (a timeline), the ground failing means no frame can be drawn: say why and quit with 1.</summary>
    private void QuitTimeline(string why)
    {
        if (timeline is null)
        {
            return;
        }

        GD.PrintErr($"frames: {why}, so the frames cannot be drawn");
        finished = true;
        GetTree().Quit(1);
    }

    /// <summary>The own body moves by physics once the ground is drawn, the Welcome has placed it, and it is not smoke.</summary>
    private bool BodyInPlay => !smoke && groundReady && bodyPlaced;

    /// <summary>
    /// Bakes the ground at 2.3 m off the main thread, hands it to Terrain3D, and puts the body on its place if the
    /// Welcome has come. Prints how long each took and how the drawn ground compares with the ground's own heights.
    /// </summary>
    private async Task Bake()
    {
        status.Text = "Baking the ground…";
        try
        {
            var clock = Stopwatch.StartNew();
            var bytes = await Task.Run(() => GroundView.HeightBytes(GroundView.MatchSpacingCm)).ConfigureAwait(true);
            var bakedMs = clock.ElapsedMilliseconds;
            if (start is not null)
            {
                await start.IsRead;
            }

            if (!IsInstanceValid(this) || !IsInsideTree())
            {
                return;
            }

            var importClock = Stopwatch.StartNew();
            ground.Import(bytes, GroundView.MatchSpacingCm, body, vertexGrid: false, start is { IsDressed: true } ? land!.Dress : null);
            GD.Print($"match: the ground at {GroundView.MatchSpacingCm} cm, baked in {bakedMs} ms, imported by Terrain3D in {importClock.ElapsedMilliseconds} ms");
            if (ground.CompareDrawn() is { } compared)
            {
                GD.Print($"match: {compared}");
            }

            groundReady = true;
            _ = land?.GroundIsThere(bytes);
            status.Text = faulty ? status.Text : welcome is null ? letInSoon ?? $"Connecting to {address}…" : $"Player {welcome.PlayerId}";
            ShowBorders();
            if (welcome is not null)
            {
                PlaceBody();
            }
        }
        catch (Exception e)
        {
            GD.PrintErr($"match: the ground could not be made: {e}");
            if (IsInstanceValid(this))
            {
                start?.GiveUp();
                SayFault($"The ground could not be made: {e.Message}");
                QuitTimeline("the ground could not be made");
            }
        }
    }

    /// <summary>Puts the body still, 0.5 m over the drawn ground at the own place, held until collision is under it.</summary>
    private void PlaceBody()
    {
        var xCm = (int)Math.Round(x * 100f);
        var zCm = (int)Math.Round(z * 100f);
        body.Velocity = Vector3.Zero;
        body.GlobalPosition = ground.Drawn(x, ground.DrawnHeight(xCm, zCm) + LiftMetres + capsuleHalf, z);
        bodyPlaced = true;
        held = true;
        heldSinceMs = Time.GetTicksMsec();
    }

    /// <summary>Holds the body still until a ray straight down from it meets the ground's collision, or 2 s pass.</summary>
    private void Hold()
    {
        var from = body.GlobalPosition;
        var query = PhysicsRayQueryParameters3D.Create(from, from + (Vector3.Down * 50f), uint.MaxValue, [body.GetRid()]);
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
        if (hit.Count > 0 || Time.GetTicksMsec() - heldSinceMs >= CollisionWaitMs)
        {
            held = false;
            if (hit.Count == 0)
            {
                GD.Print("match: no collision under the body after 2 s; released anyway");
            }
        }
    }

    /// <summary>
    /// The own player stands on the ground for the first time: from now on its states are sent, and a timeline
    /// starts pressing. Prints where the feet are, beside the ground's own height and the drawn one.
    /// </summary>
    private void Stand()
    {
        standing = true;
        var (xCm, zCm) = ((int)Math.Round(x * 100f), (int)Math.Round(z * 100f));
        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"match: standing at ({x:0.00}, {z:0.00}) m, feet at {body.GlobalPosition.Y - capsuleHalf:0.00} m; the ground there is at {Ground.SmallWorld.HeightCm(xCm, zCm) / 100f:0.00} m, drawn at {ground.DrawnHeight(xCm, zCm):0.00} m"));
        if (timeline is not null)
        {
            AddChild(TimelinePlayer.For(timeline));
        }
    }

    /// <summary>
    /// A body more than 5 m under the drawn ground has fallen through it: it is put back over the ground and held. The
    /// third time, the status line says the ground did not hold the body, and the log says so once.
    /// </summary>
    private void CatchFall()
    {
        var (xCm, zCm) = ((int)Math.Round(x * 100f), (int)Math.Round(z * 100f));
        if (body.GlobalPosition.Y - capsuleHalf >= ground.DrawnHeight(xCm, zCm) - FallLimitMetres)
        {
            return;
        }

        GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: the body fell through the ground at ({x:0.0}, {z:0.0}) m; put back over it"));
        PlaceBody();
        if (++falls == FallsBeforeWarning)
        {
            GD.PrintErr($"match: the ground did not hold the body: it fell through {FallsBeforeWarning} times");
            SayFault("The ground did not hold the body.");
        }
    }

    /// <summary>One physics step of a glide back: the body is set on the glide's place, just over the drawn ground.</summary>
    private void Glide(GlidePlace back)
    {
        x = (float)(back.XCm / 100.0);
        z = (float)(back.ZCm / 100.0);
        var (xCm, zCm) = ((int)Math.Round(back.XCm), (int)Math.Round(back.ZCm));
        body.Velocity = Vector3.Zero;
        body.GlobalPosition = ground.Drawn(x, ground.DrawnHeight(xCm, zCm) + capsuleHalf + 0.02f, z);
        if (back.Done)
        {
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: glided back to ({x:0.00}, {z:0.00}) m"));
            SetDownIfFetched();
        }
    }

    /// <summary>Takes a put-back: the newest by turn starts a glide back from where the own player is now.</summary>
    private void TakePutBack(PutBack back)
    {
        var now = (long)Time.GetTicksMsec();
        if (glide.IsOld(back, now))
        {
            GD.Print($"match: put-back of turn {back.Turn} ignored, it is old");
            return;
        }

        var isNewPlace = StandsUpBy(back, now);
        glide.Take(back, x * 100.0, z * 100.0, now, isNewPlace, clientTurns?.Next ?? 0);
        fetched |= isNewPlace || IsFar(back.State);

        // The server's last good state is the put-back state: the next steps are judged, and predicted, from there.
        lastSent = back.State;
        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"match: put back to turn {back.Turn} at ({back.State.XCm / 100f:0.00}, {back.State.ZCm / 100f:0.00}) m from ({x:0.00}, {z:0.00}) m"));
    }

    /// <summary>
    /// The drawn point on the ground under a world point in centimetres: on the drawn ground, the one the own body
    /// stands on, once it is there, else at the ground's own height. Height is not in <see cref="State"/>, so both sides
    /// take it from the ground (concept 16.6).
    /// </summary>
    private Vector3 OnGround(int xCm, int zCm) =>
        ground.Drawn(xCm / 100f, groundReady ? ground.DrawnHeight(xCm, zCm) : Ground.SmallWorld.HeightCm(xCm, zCm) / 100f, zCm / 100f);

    /// <summary>
    /// The own body's horizontal speed in metres per second, for its movement: 0 before it is in play. During a glide
    /// back <see cref="Gait.OwnShownSpeed"/> keeps the speed shown before it.
    /// </summary>
    private double OwnSpeed()
    {
        if (!BodyInPlay)
        {
            return 0;
        }

        var velocity = body.GetRealVelocity();
        return new Vector2(velocity.X, velocity.Z).Length();
    }

    /// <summary>Where the own player's feet are drawn: on the body once it is placed, else on the ground's own height.</summary>
    private Vector3 OwnFeet() =>
        BodyInPlay
            ? body.GlobalPosition - new Vector3(0, capsuleHalf, 0)
            : OnGround((int)Math.Round(x * 100f), (int)Math.Round(z * 100f));

    public override void _UnhandledInput(InputEvent @event)
    {
        if (smoke)
        {
            return;
        }

        if (!hasControls)
        {
            // A window without the controls ignores input; a click gives it the focus, and the focus the controls.
            return;
        }

        // A gamepad button, or a stick beyond the dead zone, takes the controls. Only the focused
        // window hears the gamepad (project.godot), and only the window holding the controls gets this far.
        var fromGamepad = GamepadTakes(@event);
        if (land?.IsCovered != true && stackHand.Asks is null)
        {
            TakeTaps(@event);
        }

        LeavingPress(@event);

        switch (@event)
        {
            case not null when handoff is not null && @event.IsActionPressed(actionNames["hand_over"]):
                MouseIsLetGo();
                var pressedAt = Time.GetTicksMsec();
                if (WorkKeyDown)
                {
                    workHold.HandOver((long)pressedAt);
                }

                (askingUntilMs, askNextAtMs) = (pressedAt + 1_000, pressedAt);
                AskOtherToTake(pressedAt);
                break;
            case InputEventKey { PhysicalKeycode: Key.N, Pressed: true, Echo: false, CtrlPressed: false, AltPressed: false } when handoff is not null:
                // The window without the keys is the one that is heard, or no more. No key is this one's while a number is typed.
                if (stackHand.Asks is null)
                {
                    handoff.SayHears(heardWindow.Press());
                }

                break;
            case not null when @event.IsActionPressed(actionNames["release_mouse"]):
                Escape();
                break;
            case not null when !Plays:
                // Nobody sees yet what it would do.
                break;
            case not null when TypesNumber(@event):
                break;
            case not null when Mouse(@event):
                break;
            case InputEventMouseButton when @event.IsActionPressed(actionNames["zoom_in"]) || @event.IsActionPressed(actionNames["zoom_out"]):
                if (!WheelChooses(@event.IsActionPressed(actionNames["zoom_in"])))
                {
                    Zoom(@event.IsActionPressed(actionNames["zoom_in"]));
                }

                break;
            case InputEventJoypadButton when fromGamepad && (@event.IsActionPressed(actionNames["zoom_in"]) || @event.IsActionPressed(actionNames["zoom_out"])):
                // The d-pad zooms, and takes the controls as any other gamepad button does.
                gamepadPlays = true;
                Zoom(@event.IsActionPressed(actionNames["zoom_in"]));
                break;
            case InputEventJoypadButton when fromGamepad && @event.IsActionPressed(actionNames["run"]):
                // The run stick pressed: with work held it changes the way, read and cleared in _Process.
                gamepadPlays = true;
                padRunPressed = true;
                break;
            case InputEventJoypadButton when fromGamepad && @event.IsActionPressed(actionNames["wear"]) && keys.IsDown("free_look"):
                // The look stick pressed while one looks round is the key of the other camera, and puts nothing on.
                gamepadPlays = true;
                padShoulder = true;
                break;
            case InputEventJoypadButton when fromGamepad && (@event.IsActionPressed(actionNames["pad_ability_1"]) || @event.IsActionPressed(actionNames["give"])):
                // The D-pad left and right: with work held they press the two abilities, read and cleared in _Process;
                // without, the right one gives in BackpackKeys, and the left one does nothing.
                gamepadPlays = true;
                padAbility1Pressed |= @event.IsActionPressed(actionNames["pad_ability_1"]);
                padAbility2Pressed |= @event.IsActionPressed(actionNames["give"]);
                break;
            case InputEventJoypadButton or InputEventJoypadMotion when fromGamepad:
                gamepadPlays = true;
                break;
        }
    }

    // Each press is taken from its event, so that a touch between two long frames counts. A held key repeats, and that is no press.
    private void TakeTaps(InputEvent @event)
    {
        if (@event is not (InputEventKey or InputEventJoypadButton or InputEventMouseButton))
        {
            return;
        }

        foreach (var action in TapActions)
        {
            if (@event.IsActionPressed(actionNames[action]))
            {
                taps.WentDown(action);
            }
        }

        if (@event is InputEventKey { Pressed: true, Echo: false } key)
        {
            taps.WentDown(OutpostHud.RowKeyName(key.PhysicalKeycode));
        }
    }

    // Whether an action's key was pressed since the last frame. A timeline's press comes from a child, processed after this
    // node, so the engine's own just-pressed would already be over when this node next looks. A key that waits for an answer is spent all the same.
    private bool Tapped(string action) => taps.Pressed(action, keys.IsDown(action)) && bagHand.Hears(action);

    private void PressMark(long now)
    {
        shotWaits.MarkChanges();
        connection?.SendReliable(markHeld.Press(now));
    }

    /// <summary>Whether what is pressed in this window does anything: not without the controls, and not before anything of the match is seen. Escape and F1 are read all the same.</summary>
    private bool Plays => !smoke && hasControls && land?.IsCovered != true;

    /// <summary>Whether this window is being played: by a timeline, or by the one who has its controls, in a world that is still there.</summary>
    private bool Playing => timeline is not null || ((hasControls || gamepadPlays) && lostBecause is null);

    /// <summary>How far one goes from the first action toward the second, from -1 to 1.</summary>
    private float Axis(string less, string more) => (keys.IsDown(more) ? Input.GetActionStrength(actionNames[more]) : 0) - (keys.IsDown(less) ? Input.GetActionStrength(actionNames[less]) : 0);

    /// <summary>
    /// Whether the right stick is pushed beyond the dead zone (or a timeline presses a <c>look_*</c> action). While work is held it
    /// turns the camera alone (<see cref="StaysPut"/>).
    /// </summary>
    private bool StickLooks =>
        keys.IsDown("look_left") || keys.IsDown("look_right")
        || keys.IsDown("look_up") || keys.IsDown("look_down");

    /// <summary>Whether a gamepad event takes the controls: a pressed button, or an axis beyond the dead zone.</summary>
    private bool GamepadTakes(InputEvent? @event) => @event switch
    {
        InputEventJoypadButton button => Gamepad.ButtonTakes(button.Pressed),
        InputEventJoypadMotion motion => stickGuard.Takes(motion.Device, (int)motion.Axis, motion.AxisValue, Gamepad.DeadZone),
        _ => false,
    };

    /// <summary>One step of <c>zoom_in</c> (nearer) or <c>zoom_out</c> (farther), held between the limits.</summary>
    private void Zoom(bool zoomIn)
    {
        if (shoulder.IsOn)
        {
            shoulder.Zoom(zoomIn);
            return;
        }

        var step = zoomIn ? -CameraSettings.ZoomStepMetres : CameraSettings.ZoomStepMetres;
        cameraDistance = CameraRig.Clamp(cameraDistance + step, CameraSettings.MinDistanceMetres, CameraSettings.MaxDistanceMetres);
    }

    /// <summary>
    /// A turn and a tilt, in degrees, from the mouse or the right stick: they turn the camera round the character, who comes round
    /// after it by the right button and by the stick (<see cref="ComeRound"/>). A positive tilt raises the camera to look down; the mouse pushed away
    /// or the stick pushed up gives a negative tilt, which looks up.
    /// </summary>
    private void Look(double turn, double tilt)
    {
        (headingDegrees, cameraYawOffset) = TurnAbout.Looks(new Facing(headingDegrees, cameraYawOffset), turn);
        cameraPitch = CameraRig.Clamp(
            cameraPitch + tilt,
            CameraSettings.MinPitchDegrees,
            CameraSettings.MaxPitchDegrees);
    }

    private static double Wrap(double degrees)
    {
        var d = degrees % 360.0;
        if (d > 180.0)
        {
            d -= 360.0;
        }
        else if (d <= -180.0)
        {
            d += 360.0;
        }

        return d;
    }

    /// <summary>A flat orange ring, 0.8 m across, laid on the ground; hidden until a mark is held.</summary>
    private static MeshInstance3D BuildLockRing() => new()
    {
        Name = "LockRing",
        Visible = false,
        Mesh = new TorusMesh
        {
            InnerRadius = 0.7f,
            OuterRadius = 0.8f,
            Material = new StandardMaterial3D
            {
                AlbedoColor = Colors.Orange,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            },
        },
    };

    /// <summary>
    /// The lock line and the ring, from the mark held at <paramref name="nowMs"/>: shown while a marked other is in
    /// the newest world state; a pending mark, whose target is not known yet, shows nothing.
    /// </summary>
    private void ShowLock(long nowMs)
    {
        var target = markHeld.Holds(nowMs) ? markHeld.Target : null;
        var text = target is null ? "" : PerceptionText.LockLine(target.YourLock, target.Place, target.Suit);
        if (target is not null && others.TryGetValue(target.PlayerId, out var entry))
        {
            lockRing.Position = entry.Node.Position + new Vector3(0, 0.05f, 0);
            lockRing.Visible = oldScreen;
        }
        else
        {
            lockRing.Visible = false;
        }

        if (text == lockLine.Text && lockLine.Visible == (text.Length > 0))
        {
            return;
        }

        lockLine.Text = text;
        lockLine.Visible = text.Length > 0;
        GD.Print(text.Length > 0 ? $"match: {text}" : "match: no lock line");
    }

    /// <summary>
    /// What the keys of the movement ask for, to the right and ahead of where the player faces, wherever the camera looks. They do nothing in a window without the controls, nor in a world that is gone; a timeline presses without either.
    /// </summary>
    private Vector2 Asked() => Playing ? new Vector2(Axis("move_left", "move_right"), Axis("move_back", "move_forward")) : Vector2.Zero;

    /// <summary>The same as a way, in degrees to the right; null for none.</summary>
    private double? WayAsked() => Asked() is var asked && asked == Vector2.Zero ? null : Mathf.RadToDeg(Math.Atan2(asked.X, asked.Y));

    /// <summary>The velocity the keys ask for on the ground, x and z in metres a second; zero without input.</summary>
    private Vector2 Wish()
    {
        if (cheatClimb)
        {
            // Straight ahead at run speed, with no keys; heading h faces (sin h, -cos h) on the ground.
            var facing = Mathf.DegToRad(headingDegrees);
            return new Vector2((float)Math.Sin(facing), (float)-Math.Cos(facing)) * (FootSpeeds.RunCmPerSecond / 100f) * (cheatSpeed ? CheatSpeedFactor : 1f);
        }

        var input = Asked();
        if (input == Vector2.Zero)
        {
            return Vector2.Zero;
        }

        var speed = CarriedLoad.SpeedCmPerSecond(FootSpeeds.Of(pace.Now), carriedG) / 100f;
        input = input.Normalized() * speed * (cheatSpeed ? CheatSpeedFactor : 1f);
        // Heading h faces (sin h, -cos h) on the ground; its right is (cos h, sin h).
        var h = Mathf.DegToRad(headingDegrees);
        var (sin, cos) = ((float)Math.Sin(h), (float)Math.Cos(h));
        return new Vector2((input.Y * sin) + (input.X * cos), (input.Y * -cos) + (input.X * sin));
    }

    /// <summary>
    /// Places the camera by the rig, or over the shoulder when that is chosen (<see cref="ShoulderCamera"/>): behind the feet by the heading and the yaw offset, at the pitch and distance, and
    /// at least <see cref="CameraSettings.GroundClearanceMetres"/> over the drawn ground under it.
    /// </summary>
    private void PlaceCamera()
    {
        var at = OwnFeet();
        var pose = CameraRig.Pose(
            at.X, at.Y, at.Z, headingDegrees, CameraYawDegrees, cameraPitch, cameraDistance,
            CameraGroundAt, CameraSettings.GroundClearanceMetres);
        pose = shoulder.Pose(pose, (side, place) => Shoulder.Pose(
            at.X, at.Y, at.Z, headingDegrees, CameraYawDegrees, cameraPitch, cameraDistance, side, place, CameraGroundAt, CameraSettings.GroundClearanceMetres));
        var (sight, delta) = (CameraPlace.Sight(land), GetProcessDeltaTime());
        // In the old look nobody lies.
        (pose, var head) = cameraOverFallen.Of(pose, CameraPlace.Head(at), land?.IsShown == true ? own!.Lies : null, sight, delta);
        // The one place for walls and roofs, whichever camera it is and over whichever shoulder.
        camera.StandAt(cameraAtWalls.Of(pose, head, sight, CameraPlace.IsIn(land), own!.Seen.Works, delta, cameraPitch));
    }

    /// <summary>
    /// The ground's height under a drawn point in metres: the drawn ground once it is there, as the feet stand on it,
    /// else the ground's own height (as <see cref="OnGround"/>); minus infinity where neither is known.
    /// </summary>
    private double CameraGroundAt(double drawnX, double drawnZ)
    {
        var xCm = ground.WorldCm((float)drawnX);
        var zCm = ground.WorldCm((float)drawnZ);
        var height = groundReady ? ground.DrawnHeight(xCm, zCm) : Ground.SmallWorld.HeightCm(xCm, zCm) / 100.0;
        // Without a drawn height (NaN), nothing lifts the camera.
        return double.IsNaN(height) ? double.NegativeInfinity : height;
    }

    private State OwnState() => new(
        GroundView.KeptInside((int)Math.Round(x * 100f)),
        GroundView.KeptInside((int)Math.Round(z * 100f)),
        Heading.Normalise((int)Math.Round(headingDegrees * 100.0)));

    /// <summary>
    /// The HUD line about the second window. Whether it has joined is told from the others shown since this window's
    /// Welcome (<see cref="SecondWindowJoin"/>); the process is watched until it ends, so a later exit is still shown.
    /// </summary>
    private void WatchChild()
    {
        if (childPid is not { } pid)
        {
            return;
        }

        var running = OS.IsProcessRunning(pid);
        var exitCode = running ? -1 : OS.GetProcessExitCode(pid);
        var elapsedMs = (long)(Time.GetTicksMsec() - childStartedAtMs);
        if (!childJoined && secondJoin?.Look(others.Keys, (long)Time.GetTicksMsec()) == true)
        {
            childJoined = true;
            GD.Print($"test match: the second window (process {pid}) has joined");
        }

        var line = SecondWindow.Watch(pid, childLog, childJoined, running, exitCode, elapsedMs);
        if (!running)
        {
            childPid = null;
        }

        childLine.Visible = line is not null;
        if (line is null)
        {
            return;
        }

        if (line.Text == childShown)
        {
            return;
        }

        childShown = line.Text;
        childLine.Text = line.Text;
        childLine.Modulate = line.IsProblem ? Colors.Red : Colors.White;
        if (line.IsProblem && !running)
        {
            // One that has only not been seen yet may be too far away to be.
            says.Trouble();
        }

        GD.Print($"test match: {line.Text}");
    }

    private void OnConnected()
    {
        status.Text = $"Connected to {address}; waiting for the cell…";
        if (smoke)
        {
            GD.Print("smoke: connected");
        }
    }

    private void OnRefused(string reason)
    {
        if (smoke)
        {
            GD.Print($"smoke: refused: {reason}");
            Finish(1);
            return;
        }

        MouseIsLetGo();
        finished = true;
        StartMenu.Return(this, reason);
    }

    private void OnLost(string reason)
    {
        if (smoke)
        {
            if (welcome is not null)
            {
                GD.Print($"smoke: connection lost: {reason}");
                Finish(1);
                return;
            }

            // Not there yet (the cluster may still be starting): try again until the limit.
            connection?.Connect();
            return;
        }

        lostBecause = reason;
        bagOpen = false;
        start?.GiveUp();
        status.Text = $"Connection lost: {reason}";
        status.Modulate = Colors.Red;
        MouseIsLetGo();
    }

    private void OnReceived(IMessage message)
    {
        switch (message)
        {
            case Welcome w when welcome is null:
                serverTurn = w.Turn;
                if (TakesFight(w.Fight))
                {
                    OnWelcome(w);
                }

                break;
            case LetInSoon soon when welcome is null:
                status.Text = letInSoon = AgainText.Waiting(soon.Ms);
                GD.Print($"match: {status.Text}");
                break;
            case Positions or Rarely or Effect or OutOfRange or PlayerLeft when roster is not null && view is not null:
                if (message is Positions positions)
                {
                    // Every chunk carries the turn's time of day, so a lost one costs nothing; pinned stays pinned.
                    dayClock.Sample(positions.DayMs, welcome!.DayFixed, (long)Time.GetTicksMsec());
                    lastWorldAtMs = Time.GetTicksMsec();
                    serverTurn = positions.Turn;
                    weather = positions.Weather;
                }

                if (message is PlayerLeft left)
                {
                    roster.Leave(left.PlayerId);
                    RemoveOther(left.PlayerId);
                }

                if (view.Take(message) is { } taken)
                {
                    ShowWorld(taken.Snapshot, taken.Moved);
                }

                break;
            case TracesNear near when welcome is not null:
                traces.ShowMarks(near, OnGround);
                break;
            case ThingsNear things when welcome is not null:
                crates.ShowThings(things, OnGround);
                break;
            case BackpackNow now when welcome is not null:
                if (crossing.Take(now) is { } from)
                {
                    bagSlots.OreGoesFrom(from, now.Ore);
                }

                ShowBackpack(now);
                break;
            case BesideNow told when welcome is not null:
                besideOpen.Take(told, (long)Time.GetTicksMsec());
                screenAtMs = 0;
                break;
            case DistressNow or BackpackNear or Emptied when welcome is not null:
                if (message is Emptied came)
                {
                    crossing.Take(came);
                }

                says.Take(message, distress, (long)Time.GetTicksMsec());
                break;
            case LeavingNow told when welcome is not null:
                TakeLeaving(told);
                break;
            case Heard heard when welcome is not null:
                OnHeard(heard);
                break;
            case CoarseMarks marks when welcome is not null:
                coarse.ShowMarks(marks);
                break;
            case Clothes clothes when welcome is not null:
                PersonDress.Wear(clothes.Worn);
                break;
            case TestInfo info:
                ShowTestInfo(info);
                break;
            case TrialNow told:
                TakeTrial(told);
                break;
            case PutBack back when welcome is not null:
                TakePutBack(back);
                break;
            case JobNow jobNow when welcome is not null:
                if (jobNow.StepsDone != (job?.StepsDone ?? 0))
                {
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: steps {jobNow.StepsDone} done"));
                }

                if (jobNow.Job == 1 && (job?.Job ?? 0) != 1)
                {
                    GD.Print("match: the lock's repair opens");
                }

                if (jobNow.LockNow is { } lockTold && (job is null || job.LockNow != lockTold || job.LockMax != jobNow.LockMax))
                {
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: the lock {lockTold} of at most {jobNow.LockMax}"));
                }

                var stepNow = JobText.StepOf(jobNow);
                if (stepNow != (job is null ? 0 : JobText.StepOf(job)) && stepNow < (jobNow.Job == 1 ? LockRepair.Steps.Count : Silo.Steps.Count))
                {
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: on step {stepNow + 1}"));
                }

                says.Told(jobNow, (long)Time.GetTicksMsec());
                job = jobNow;
                land?.ShowSilo(SiloState.Of(jobNow.Job == 1 ? AllStepsDone : JobText.DoneOf(jobNow), jobNow.LockNow));
                jobAtMs = Time.GetTicksMsec();
                break;
            case PressAnswer answer:
                fight?.Answer(answer, (long)Time.GetTicksMsec());
                break;
            case ShotsTold told when welcome is not null:
                shots.Take(told, OwnId, (long)Time.GetTicksMsec());
                TakeOwnBurst(told);
                break;
            case AbilityUsed used when welcome is not null:
                ShowAbilityUsed(used);
                break;
            case Told or OutpostNow or OrderNow or LockerNow or BuoyCalls when welcome is not null:
                outpost.Take(message);
                says.Take(message, OwnId, PlaceOf, (long)Time.GetTicksMsec());
                if (message is Told { What: (byte)ToldWhat.Sold })
                {
                    land?.Weigh();
                }

                if (message is BuoyCalls call)
                {
                    buoys.Call(call.SensorId);
                }

                break;
            case ServerFigures:
                // The cell server's load figures are for the bots' measurement 1; the game has no use for them.
                break;
        }
    }

    /// <summary>
    /// Shows a snapshot the view put together. Only an other the snapshot moved (or one just shown) gets an interpolator
    /// sample, and only those count for the steadied perception, so a turn that comes in several chunks counts once.
    /// </summary>
    private void ShowWorld(WorldState world, IReadOnlySet<int> moved)
    {
        var now = (long)Time.GetTicksMsec();
        var change = roster!.Apply(world);
        foreach (var id in change.Remove)
        {
            RemoveOther(id);
        }

        foreach (var other in change.Show)
        {
            othersTold[other.PlayerId] = other;
            TakeAim(other, now);
            placesTold.Take(other.PlayerId, other.Place);
            var shownNow = false;
            if (!others.TryGetValue(other.PlayerId, out var entry))
            {
                var node = playerScene.Instantiate<Player>();
                AddChild(node);
                node.ShowId(other.PlayerId);
                node.Ground = ground;
                land?.Clothe(node);
                entry = (node, new Interpolator(), new GaitTracker());
                others[other.PlayerId] = entry;
                shownNow = true;
            }

            // In the highland's look the people are drawn doing it, and nothing has to be said over them.
            entry.Node.ShowDoing(land?.IsShown ?? false ? "" : DoingText.Of(other));
            StandsAnew(other, moved.Contains(other.PlayerId), now);
            if (shownNow || moved.Contains(other.PlayerId))
            {
                entry.Interpolator.Add(now, other.State);
            }
        }

        // A world state that is not newer (the same None) is not news for the line either.
        if (!ReferenceEquals(change, RosterChange.None))
        {
            // An other still shown is still there, even when it is sent only once a second.
            perceptionShown.Keep(change.Show.Select(o => o.PlayerId), now);
            perceptionShown.Take(world with { Others = [.. world.Others.Where(o => moved.Contains(o.PlayerId))] }, now);
            var shown = new Dictionary<int, Gametest.Logic.Perception>();
            foreach (var other in change.Show)
            {
                if (perceptionShown.Of(other.PlayerId) is { } perception)
                {
                    shown[other.PlayerId] = perception;
                }
            }

            ShowPerception(PerceptionText.Line(shown, change.Show));
            markHeld.Take(change.Show, now);
            seenOthers = change.Show;
            ShowWarning(PerceptionText.Warning(welcome!.Helmet, OwnState(), change.Show));
            if (world.You is { } you)
            {
                ShowYou(you);
            }
        }
    }

    /// <summary>A preset that asks for it shows which cell server owns this player and where the border is.</summary>
    private void ShowTestInfo(TestInfo info)
    {
        cellServerLine.Text = $"cell server {info.CellServer}";
        cellServerLine.Visible = true;
        borders = info.Borders;
        ShowBorders();
        GD.Print($"match: cell server {info.CellServer}, {info.Borders.Length} border segments");
    }

    /// <summary>The borders laid on the drawn ground once it is there, flat at 0 before (and in a smoke run).</summary>
    private void ShowBorders()
    {
        if (groundReady)
        {
            border.Replace(borders, BorderHalfMetres, (xMetres, zMetres) =>
            {
                var (xCm, zCm) = ((int)Math.Round(xMetres * 100f), (int)Math.Round(zMetres * 100f));
                return ground.Drawn(xMetres, ground.DrawnHeight(xCm, zCm) + BorderLiftMetres, zMetres);
            });
        }
        else
        {
            border.Replace(borders, BorderHalfMetres);
        }
    }

    /// <summary>
    /// The line at the top of the screen; an empty text hides it. A line not renewed by a world state for
    /// <see cref="PerceptionShown.ForgetAfterMs"/> is hidden.
    /// </summary>
    private void ShowPerception(string text)
    {
        if (text.Length > 0)
        {
            perceptionLineAtMs = Time.GetTicksMsec();
        }

        if (text == perceptionLine.Text && perceptionLine.Visible == (text.Length > 0))
        {
            return;
        }

        perceptionLine.Text = text;
        perceptionLine.Visible = text.Length > 0;
        GD.Print(text.Length > 0 ? $"match: {text}" : "match: no perception line");
    }

    /// <summary>
    /// The helmet's warning, in orange under the lock line, from the newest world state; an empty text hides it.
    /// </summary>
    private void ShowWarning(string text)
    {
        if (text == warningLine.Text && warningLine.Visible == (text.Length > 0))
        {
            return;
        }

        warningLine.Text = text;
        warningLine.Visible = text.Length > 0;
        GD.Print(text.Length > 0 ? $"match: {text}" : "match: no warning line");
    }

    /// <summary>
    /// Whether the nearest relevant buoy notices the player, under the warning line: orange while it notices, white
    /// while it does not; an empty text hides it.
    /// </summary>
    private void ShowSensorLine(You you)
    {
        var own = OwnState();
        var text = SensorText.Line(you.Sensors, own.XCm, own.ZCm, buoys.Sensors);
        var notices = SensorText.Notices(you.Sensors, own.XCm, own.ZCm, buoys.Sensors);
        var visible = text.Length > 0;
        if (text == sensorLine.Text && sensorLine.Visible == visible && sensorNotices == notices)
        {
            return;
        }

        var changed = text != sensorLine.Text;
        sensorLine.Text = text;
        sensorLine.Visible = visible;
        sensorLine.Modulate = notices ? Colors.Orange : Colors.White;
        sensorNotices = notices;
        if (changed)
        {
            GD.Print(visible ? $"match: {text}" : "match: no sensor line");
        }
    }

    /// <summary>
    /// The own condition from the newest world state: the suit line at the bottom left, the red hit flash for
    /// <see cref="HitShownMs"/> when a hit landed in that turn, and whether the player is downed.
    /// </summary>
    private void ShowYou(You you)
    {
        downed = trial.Lies(you.Body == (byte)Gametest.Logic.BodyState.Downed);
        lastYou = you;
        ownSuit.Take(new SuitNow(you.Suit, (BodyState)you.Body), (long)Time.GetTicksMsec());
        if (channelsPanel.Visible)
        {
            ShowChannels();
        }

        buoys.Show(you);
        outpost.TakeYou(you, OwnState(), dayClock.Now((long)Time.GetTicksMsec()));
        ShowSensorLine(you);
        var text = PerceptionText.SuitLine(you.Suit, you.Body);
        if (text != suitLine.Text || !suitLine.Visible)
        {
            suitLine.Text = text;
            suitLine.Visible = true;
            GD.Print($"match: {text}");
        }

        if (PerceptionText.HitLine(you.HitDamage, fight is not null) is { Length: > 0 } hit)
        {
            hitLine.Text = hit;
            hitLine.Visible = true;
            hitLineAtMs = Time.GetTicksMsec();
            own?.Does(PersonAct.Flinch);
            says.TakeHit(you.HitDamage, fight is not null, (long)hitLineAtMs);
            GD.Print($"match: {hit}");
        }

        if (hitShown.Strikes(you.HitDamage, downed, (long)Time.GetTicksMsec()))
        {
            start?.Strike();
            screenAtMs = 0;
        }
    }

    /// <summary>
    /// The press edges of E, R, L, H and U: pick up the nearest crate the client sees within reach (0 when it sees none, the
    /// server may know better), give the first carried crate to the nearest player within reach; H takes the next tool after the
    /// one last held (Ruling 8). Nothing is put on the ground: what leaves the bag goes to what is open beside it, or is gone.
    /// </summary>
    private void BackpackKeys()
    {
        // With the quiet screen E does what the card says (LookAtScreen).
        if (Tapped("pick_up") && oldScreen)
        {
            PickUpNearest();
        }

        // While work is held the D-pad right is an ability, and gives nothing (Ruling 7), nor while one lies there in a trial; the key is still
        // followed, so letting go of work does not fire a press made while working.
        var givePressed = Tapped("give");
        if (AbilityText.BackpackKeysAct(workHeld) && !LiesInTrial && givePressed)
        {
            Give();
        }

        if (Tapped("lamp"))
        {
            lampWanted = !lampWanted;
            GD.Print(lampWanted ? "match: lamp on" : "match: lamp off");
            ShowLamp();
        }

        if (Tapped("hand") && !LiesInTrial)
        {
            var (thingId, place) = ThingPick.ForHand([.. carried.Select(c => c.Id)], [.. carried.Select(c => c.Recipe.ToRecipe())], places, lastHeld);
            connection?.SendReliable(new PlaceThing(thingId, place));
            GD.Print("match: hand");
        }

        if (Tapped("wear") && !padShoulder && !LiesInTrial)
        {
            var (thingId, place) = ThingPick.ForWear([.. carried.Select(c => c.Id)], places);
            connection?.SendReliable(new PlaceThing(thingId, place));
            GD.Print("match: wear");
        }
    }

    /// <summary>Sets the lamp line from the wish and the newest backpack, and prints it when the cell named or the state changes.</summary>
    private void ShowLamp()
    {
        var text = BackpackText.Lamp(lampWanted, lampThingId, lampCarried, lampCharges);
        lampLine.Text = text;
        lampLine.Visible = text.Length > 0;
        var key = string.Join(',', text.Split(',').Take(2));
        if (key != lampKey)
        {
            lampKey = key;
            if (text.Length > 0)
            {
                GD.Print($"match: {text}");
            }
        }
    }

    private void Give()
    {
        var ownX = (int)Math.Round(x * 100f);
        var ownZ = (int)Math.Round(z * 100f);
        // A drawn node lies in the drawn frame, DrawShift off the world; WorldCm puts it back beside the own place.
        var players = others.Select(o => (o.Key, ground.WorldCm(o.Value.Node.Position.X), ground.WorldCm(o.Value.Node.Position.Z)));
        var to = ThingPick.NearestPlayer(players, ownX, ownZ);
        if (to == 0)
        {
            // Not even a player drawn: say so here, nothing is sent.
            ShowRefusal((byte)ThingRefusal.NoOneToGive);
            return;
        }

        connection?.SendReliable(new GiveThing(carried.Length > 0 ? carried[0].Id : 0, to));
        GD.Print($"match: give to {to}");
    }

    private void ShowBackpack(BackpackNow now)
    {
        carried = now.Carried ?? [];
        if (stoops.Carries(carried.Select(c => c.Id), (long)Time.GetTicksMsec()))
        {
            own?.Does(PersonAct.Stoop);
        }

        CarryOnScreen(now);
        places = now.Places;
        var inHandId = 0;
        ThingKind? inHandKind = null;
        var measures = new List<CrateMeasures>();
        var loose = new List<CrateRecipe>();
        var recipes = new List<CrateRecipe>();
        var recipePlaces = new List<byte>();
        var charges = new List<int>();
        var lampList = new List<(int Id, CrateRecipe Recipe)>();
        var lampWhs = new List<int>();
        var kinds = new List<(ThingKind Kind, GearPlace Place)>();
        for (var i = 0; i < carried.Length; i++)
        {
            try
            {
                var recipe = carried[i].Recipe.ToRecipe();
                var place = now.Places is { } p && i < p.Length ? p[i] : (byte)0;
                measures.Add(CrateMeasures.Of(recipe));
                if (place == 0)
                {
                    loose.Add(recipe);
                }

                recipes.Add(recipe);
                recipePlaces.Add(place);
                kinds.Add((CellThings.KindOf(recipe), (GearPlace)place));
                if (place == (byte)GearPlace.Tool && inHandId == 0)
                {
                    inHandId = carried[i].Id;
                    inHandKind = CellThings.KindOf(recipe);
                }

                lampList.Add((carried[i].Id, recipe));
                lampWhs.Add(now.ChargesWh is { } w && i < w.Length ? w[i] : 0);
                charges.Add(now.ChargesWh is { } whs && i < whs.Length ? whs[i] : 0);
            }
            catch (ArgumentOutOfRangeException)
            {
                // A recipe out of range is not drawn or counted.
            }
        }

        // The speed counts everything carried, as the server's CarriedG does; the backpack line only what is in it.
        carriedG = Backpack.WeightG(measures) + Gametest.Logic.Outposts.Ore.WeightG(now.Ore);
        outpost.TakeBackpack(now);
        var text = BackpackText.Line(loose, now.Ore);
        backpackLine.Text = text;
        backpackLine.Visible = text.Length > 0;
        var chargeText = BackpackText.Charges(recipes, now.ChargesWh is null ? null : charges);
        chargeLine.Text = chargeText;
        chargeLine.Visible = chargeText.Length > 0;
        if (chargeText.Length > 0)
        {
            GD.Print($"match: {chargeText}");
        }

        lampCarried = lampList;
        lampCharges = now.ChargesWh is null ? null : [.. lampWhs];
        lampThingId = now.LampThingId;
        ShowLamp();
        ShowGear(inBackpackLine, GearText.InBackpack(recipes, recipePlaces));
        ShowGear(handsLine, GearText.Hands(recipes, recipePlaces));
        ShowGear(wornLine, GearText.Worn(recipes, recipePlaces));
        if (inHandId != toolInHand)
        {
            inHandChangedAtMs = (long)Time.GetTicksMsec();
            usedSlot = 0;
        }

        toolInHand = inHandId;
        toolKind = inHandKind;
        if (inHandId != 0)
        {
            lastHeld = inHandId;
        }

        ShowAbilities();
        var movingIndex = Array.FindIndex(carried, c => c.Id == now.MovingThingId);
        movingThingId = now.MovingThingId;
        movingTo = now.MovingTo;
        movingTurnsLeft = now.MovingTurnsLeft;
        movingAtMs = Time.GetTicksMsec();
        movingRecipe = null;
        movingFrom = 0;
        movingOutRecipe = null;
        carriedKinds = kinds;
        if (movingThingId != 0 && movingIndex >= 0)
        {
            try
            {
                movingRecipe = carried[movingIndex].Recipe.ToRecipe();
                movingFrom = now.Places is { } mp && movingIndex < mp.Length ? mp[movingIndex] : (byte)0;
                // A move into a hand that another thing still holds is a swap: that thing goes to the backpack.
                var outIndex = now.Places is { } op && GearPlaces.IsPlace(movingTo)
                    && GearPlaces.GroupOf((GearPlace)movingTo) == GearGroup.Hands
                    ? Array.FindIndex(op, 0, Math.Min(op.Length, carried.Length), q => q == movingTo)
                    : -1;
                if (outIndex >= 0 && outIndex != movingIndex)
                {
                    movingOutRecipe = carried[outIndex].Recipe.ToRecipe();
                }
            }
            catch (ArgumentOutOfRangeException)
            {
                // A recipe out of range has no words.
            }
        }

        ShowMoving(movingAtMs);
        GD.Print($"match: backpack carries {carried.Length}: {text}");
        if (now.Refusal != 0)
        {
            ShowRefusal(now.Refusal);
        }
    }

    /// <summary>Sends a press of the ability in a slot (1 or 2) of the tool in hand.</summary>
    private void PressAbility(byte slot)
    {
        connection?.SendReliable(new UseAbility(toolInHand, slot));
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: ability {slot}"));
    }

    /// <summary>Marks the button of an answered press "used" for a while; an answer for a thing no longer in hand is ignored.</summary>
    private void ShowAbilityUsed(AbilityUsed used)
    {
        if (toolInHand == 0 || used.ThingId != toolInHand || toolKind is not { } kind)
        {
            return;
        }

        var ability = ToolAbilities.InSlot(kind, used.Slot);
        if (ability == ToolAbility.None)
        {
            return;
        }

        usedSlot = used.Slot;
        usedAtMs = Time.GetTicksMsec();
        GD.Print($"match: {AbilityText.Name(ability)} used");
        own?.Does(PersonAct.Press);
        ShowAbilities();
    }

    /// <summary>Sets the bar of the tool in hand, hidden while empty, and prints it when it changes.</summary>
    private void ShowAbilities()
    {
        var text = AbilityText.Bar(toolKind, usedSlot);
        var changed = text != abilityBar.Text;
        abilityBar.Text = text;
        abilityBar.Visible = text.Length > 0;
        if (changed)
        {
            GD.Print(text.Length > 0 ? $"match: abilities {text}" : "match: abilities none");
        }
    }

    /// <summary>Sets one of the hands, worn and backpack lines, hidden while empty, and prints it when it changes.</summary>
    private static void ShowGear(Label line, string text)
    {
        var changed = text != line.Text;
        line.Text = text;
        line.Visible = text.Length > 0;
        if (changed && text.Length > 0)
        {
            GD.Print($"match: {text}");
        }
    }

    /// <summary>
    /// Sets the line of a move under way, its seconds counted down from the newest backpack's turns and never below 1; prints the move's
    /// words without the seconds once when it starts.
    /// </summary>
    private void ShowMoving(ulong now)
    {
        if (movingThingId == 0 || movingRecipe is null || !KnownPlace(movingFrom) || !KnownPlace(movingTo))
        {
            movingLine.Visible = false;
            movingKey = "";
            return;
        }

        // At least 1 s while the line shows: the countdown can reach 0 a moment before the move's last backpack comes.
        var seconds = Math.Max(1, GearText.SecondsLeft(movingTurnsLeft, (long)(now - Math.Min(now, movingAtMs))));
        var text = movingOutRecipe is { } outgoing
            ? GearText.Swapping(outgoing, movingRecipe, seconds)
            : GearText.Moving(movingRecipe, (GearPlace)movingFrom, (GearPlace)movingTo, seconds);
        movingLine.Text = text;
        movingLine.Visible = true;
        var words = text[..text.LastIndexOf(": ", StringComparison.Ordinal)];
        var key = string.Create(CultureInfo.InvariantCulture, $"{movingThingId} {movingTo} {words}");
        if (key != movingKey)
        {
            movingKey = key;
            GD.Print($"match: {words}");
        }
    }

    /// <summary>
    /// Sets the silo's steps and the work line, shown only within <see cref="JobText.ShowWithinCm"/> of a silo, the seconds
    /// counted on from the newest job while it works; prints the work line without its seconds when it changes.
    /// </summary>
    private void ShowJob(ulong now)
    {
        var xCm = (int)Math.Round(x * 100f);
        var zCm = (int)Math.Round(z * 100f);
        if (!JobText.Shows(welcome!.Silo, xCm, zCm))
        {
            stepsPanel.Visible = false;
            workLine.Visible = false;
            workKey = "";
            disturbanceLine.Visible = false;
            disturbanceKey = "";
            return;
        }

        var step = job is null ? 0 : JobText.StepOf(job);
        var turns = job?.TurnsIntoStep ?? 0;
        var working = job?.Working ?? false;
        var pause = (JobPause)(job?.Pause ?? 0);
        // The panel shows the way asked for; the seconds and the work line the way the server counts in (Ruling 8).
        var serverWay = job is not null && WorkWays.IsWay(job.Way) ? (WorkWay)job.Way : wayWanted;
        var repair = job?.Job == 1;
        var jobSteps = repair ? LockRepair.Steps : Silo.Steps;
        var stepSeconds = step < jobSteps.Count ? jobSteps[step].In(serverWay).Seconds : 0;
        var seconds = JobText.SecondsDone(turns, working, (long)(now - Math.Min(now, jobAtMs)), stepSeconds);
        // The ore the server told (none from an older sender counts as the silo's full ore).
        var ore = job is { Ore: >= 0 } ? job.Ore : Silo.Ore;
        if (ore != oreTold)
        {
            oreTold = ore;
            GD.Print($"match: ore {ore}");
        }

        // A step whose disturbance is settled says so instead of promising it ahead.
        // A disturbance elsewhere is another step's: the vessel's own step has only its outlook.
        IReadOnlyList<string> ahead;
        string text;
        var lockNow = LockOf(job);
        if (repair)
        {
            // The repair is one hand and in order: every member is shown the one step being worked, so DisturbanceElsewhere (always false here) is not read.
            ahead = DisturbanceText.RepairAhead(
                step, wayWanted, (DisturbanceKind)(job?.Disturbance ?? 0), (DisturbancePhase)(job?.DisturbancePhase ?? 0));
            stepsPanel.Text = string.Join('\n', JobText.RepairSteps(step, JobText.DoneOf(job!), job!.OthersOn, working, wayWanted, lockNow, job.LockLowered, job.Carried).Concat(ahead));
            text = JobText.RepairWork(step, seconds, working, pause, workHeld, serverWay, lockNow, job.OtherHand,
                job.Safely, Enum.IsDefined((SafelyReason)job.SafelyWhy) ? (SafelyReason)job.SafelyWhy : SafelyReason.None);
        }
        else
        {
            ahead = job?.DisturbanceElsewhere ?? false
                ? DisturbanceText.Ahead(step, wayWanted)
                : DisturbanceText.Ahead(
                    step, wayWanted, (DisturbanceKind)(job?.Disturbance ?? 0), (DisturbancePhase)(job?.DisturbancePhase ?? 0));
            stepsPanel.Text = string.Join('\n', JobText.Steps(step, job is null ? 0 : JobText.DoneOf(job), job?.OthersOn ?? 0, working, wayWanted, ore, job?.LockNow is not null).Concat(ahead));
            text = JobText.Work(step, seconds, working, pause, workHeld, serverWay, ore, job?.OtherHand ?? false,
                job?.Safely ?? false, Enum.IsDefined((SafelyReason)(job?.SafelyWhy ?? 0)) ? (SafelyReason)(job?.SafelyWhy ?? 0) : SafelyReason.None,
                job?.Carried);
        }

        stepsPanel.Visible = true;
        ShowDisturbance(step, serverWay, stepSeconds, turns, working, (long)(now - Math.Min(now, jobAtMs)));
        workLine.Text = text;
        workLine.Visible = true;
        var secondsPart = string.Create(CultureInfo.InvariantCulture, $" {seconds} of {stepSeconds} s");
        var words = text.EndsWith(secondsPart, StringComparison.Ordinal) ? text[..^secondsPart.Length].TrimEnd(',') : text;
        if (words != workKey)
        {
            workKey = words;
            GD.Print($"match: {words}");
        }
    }

    /// <summary>
    /// Sets the line of the step's disturbance from the newest job, its seconds counted down while it counts; prints it
    /// without the seconds when that changes.
    /// </summary>
    private void ShowDisturbance(int step, WorkWay serverWay, int stepSeconds, int turns, bool working, long msSince)
    {
        var kind = (DisturbanceKind)(job?.Disturbance ?? 0);
        var phase = (DisturbancePhase)(job?.DisturbancePhase ?? 0);
        var alarm = job?.Alarm ?? false;
        // A kind this client has no words for counts as none: only the alarm can then be shown.
        if (kind is not (DisturbanceKind.LockCountdown or DisturbanceKind.CasingBinds)
            && phase is DisturbancePhase.Counting or DisturbancePhase.Answered or DisturbancePhase.WentOff)
        {
            kind = DisturbanceKind.None;
            phase = DisturbancePhase.Ahead;
        }

        int? left = null;
        if (job is { DisturbanceElsewhere: false } current && phase == DisturbancePhase.Counting && stepSeconds > 0
            && (current.Job == 1 ? Disturbances.ForLockRepair(step, serverWay) : Disturbances.ForSilo(step, serverWay))?.EndTurn(stepSeconds, 10) is { } end)
        {
            left = DisturbanceText.SecondsLeft(end, turns, working, msSince);
        }

        // Where the answering tool is: in hand, coming to it, in the backpack or not packed; it changes only a counting line.
        var where = ToolWhere.InHand;
        if (phase == DisturbancePhase.Counting)
        {
            var tool = ToolAbilities.ToolOf(DisturbanceText.Answer(kind, Silo.Numbers));
            var coming = movingRecipe is { } incoming && movingTo == (byte)GearPlace.Tool ? CellThings.KindOf(incoming) : (ThingKind?)null;
            where = ToolPacking.Where(tool, carriedKinds, coming);
        }

        var text = DisturbanceText.Line(kind, phase, left, alarm, where);
        disturbanceLine.Text = text;
        disturbanceLine.Visible = text.Length > 0;
        var key = DisturbanceText.Line(kind, phase, null, alarm, where);
        if (key != disturbanceKey)
        {
            disturbanceKey = key;
            GD.Print(key.Length > 0 ? $"match: disturbance {key}" : "match: disturbance none");
        }
    }

    // The lock as the job tells it; whole when the sender told none, and kept inside what a durability allows.
    private static Durability LockOf(JobNow? job)
    {
        var max = Math.Clamp(job?.LockMax ?? 0, 1, 100);
        return new Durability(Math.Clamp(job?.LockNow ?? max, 0, max), max);
    }

    private static bool KnownPlace(byte place) => place == 0 || GearPlaces.IsPlace(place);

    /// <summary>A line of the bottom-left stack, hidden until it has words.</summary>
    private static Label GearLine(Node hud, int top, int bottom)
    {
        var line = new Label
        {
            Visible = false,
            AnchorTop = 1,
            AnchorBottom = 1,
            OffsetLeft = 16,
            OffsetRight = 516,
            OffsetTop = top,
            OffsetBottom = bottom,
        };
        line.AddThemeFontSizeOverride("font_size", 24);
        hud.AddChild(line);
        return line;
    }

    private void ShowRefusal(byte refusal)
    {
        var words = BackpackText.Refusal(refusal);
        if (words.Length == 0)
        {
            return;
        }

        refusalLine.Text = words;
        refusalLine.Visible = true;
        refusalAtMs = Time.GetTicksMsec();
        says.Say(new Word(WordKind.Refused, refusal), (long)refusalAtMs);
        GD.Print($"match: refused: {words}");
    }

    private void ShowChannels()
    {
        var lines = ChannelPanel.Lines(lastYou ?? new You(0, 0, 0));
        var text = string.Join("\n", lines);
        if (text != channelsPanel.Text)
        {
            var firstLine = channelsPanel.Text.Split('\n')[0];
            channelsPanel.Text = text;
            if (lines[0] != firstLine)
            {
                GD.Print($"match: {lines[0]}");
            }
        }
    }

    private void RemoveOther(int playerId)
    {
        othersTold.Remove(playerId);
        othersAim.Remove(playerId);
        risen.Forget(playerId);
        if (others.Remove(playerId, out var gone))
        {
            gone.Node.QueueFree();
        }
    }

    private void OnWelcome(Welcome w)
    {
        welcome = w;
        carried = [];
        carriedG = 0;
        backpackLine.Visible = false;
        chargeLine.Visible = false;
        lampLine.Visible = false;
        lampWanted = w.Lamp;
        wayWanted = WorkWay.Safe;
        lampThingId = 0;
        lampCarried = [];
        lampCharges = null;
        lampKey = "";
        toolInHand = 0;
        toolKind = null;
        lastHeld = 0;
        usedSlot = 0;
        usedAtMs = 0;
        refusalLine.Visible = false;
        places = null;
        movingThingId = 0;
        movingTo = 0;
        movingTurnsLeft = 0;
        movingRecipe = null;
        movingFrom = 0;
        movingOutRecipe = null;
        carriedKinds = [];
        movingKey = "";
        job = null;
        says.ForgetJob();
        jobAtMs = 0;
        workHold = new WorkHold();
        workKey = "";
        disturbanceKey = "";
        foreach (var line in new[] { inBackpackLine, handsLine, wornLine, abilityBar, disturbanceLine, movingLine, stepsPanel, workLine })
        {
            line.Text = "";
            line.Visible = false;
        }
        workSites.Visible = w.WorkSites;
        silo.Visible = w.Silo;
        outpost.OnWelcome(w);
        land?.Know(w.Outpost ? outpost.View : null, w.Car);
        if (w.Car && car is null)
        {
            car = new CarView { Name = "Car", Standing = boxes => land?.StandAmong(boxes) };
            AddChild(car);
        }

        buoys.Raise(w.BuoyLine);
        dayClock.Sample(w.DayMs, w.DayFixed, (long)Time.GetTicksMsec());
        weather = w.Weather;
        roster = new Roster(w.PlayerId);
        view = new View(w.PlayerId);
        secondJoin = new SecondWindowJoin(w.PlayerId);
        welcomedAtMs = Time.GetTicksMsec();
        lastWorldAtMs = welcomedAtMs;
        clientTurns = new ClientTurns(w.Turn, ClientTurns.TicksPerTurnAt(Engine.PhysicsTicksPerSecond, Protocol.ClientTurnsPerSecond));
        lastSent = w.Place;
        x = w.Place.XCm / 100f;
        z = w.Place.ZCm / 100f;
        headingDegrees = w.Place.HeadingCentiDegrees / 100.0;
        StandsBehind();
        own = playerScene.Instantiate<Player>();
        AddChild(own);
        own.ShowId(w.PlayerId);
        own.Ground = ground;
        land?.Clothe(own);
        if (groundReady)
        {
            PlaceBody();
        }

        own.Place(OwnFeet(), headingDegrees);
        PlaceCamera();
        status.Text = $"Player {w.PlayerId}";
        if (smoke)
        {
            GD.Print($"smoke: welcome as player {w.PlayerId}");
        }
        else
        {
            DisplayServer.WindowSetTitle($"Gametest — player {w.PlayerId}");
        }
    }

    /// <summary>
    /// Sets the Sun's angle, colour, energy and shadow and the Environment's sky energy, ambient light and fog from the world's
    /// time of day. Before the first Welcome nothing is set, so the scene's own light shows. At <see cref="DayLight.T0Ms"/> the
    /// numbers are exactly the scene's, so a preset pinned there draws as before.
    /// </summary>
    private void ShowDayLight()
    {
        ShowWeather();
        if (!dayClock.HasTime)
        {
            return;
        }

        var light = DayLight.At(dayClock.Now((long)Time.GetTicksMsec()));
        var r = DayLight.SunTurn(light.ElevationDegrees, light.AzimuthDegrees);
        var turn = new Basis(
            new Vector3((float)r[0], (float)r[3], (float)r[6]),
            new Vector3((float)r[1], (float)r[4], (float)r[7]),
            new Vector3((float)r[2], (float)r[5], (float)r[8]));
        sun.Basis = turn * sceneSun;
        sun.LightColor = new Color(light.Sun.Red, light.Sun.Green, light.Sun.Blue);
        var lightScale = WeatherLook.Of(weather).LightScale;
        sun.LightEnergy = light.SunEnergy * lightScale;
        sky.AmbientLightEnergy = light.AmbientEnergy;
        sky.BackgroundEnergyMultiplier = light.BackgroundEnergy * lightScale;
        sky.AmbientLightSkyContribution = light.SkyShare;
        sky.AmbientLightColor = new Color(DayLight.AmbientColour.Red, DayLight.AmbientColour.Green, DayLight.AmbientColour.Blue);
        sky.FogLightEnergy = light.FogEnergy;

        // A sun under the horizon with no light casts no shadow; otherwise the scene's own setting.
        sun.ShadowEnabled = light.SunShines && sceneSunShadow;
    }

    /// <summary>
    /// Sets the fog density and shows or hides the rain when the weather changes (and once at the start), and keeps the
    /// rain over the camera. A clear weather is the scene's own fog, so a clear frame is as it was.
    /// </summary>
    private void ShowWeather()
    {
        if (shownWeather != weather)
        {
            shownWeather = weather;
            var look = WeatherLook.Of(weather);
            sky.FogDensity = look.FogDensity;
            rain.Emitting = look.Rain;
        }

        rain.Visible = rain.Emitting && land?.IsShown != true;

        rain.GlobalPosition = camera.GlobalPosition + new Vector3(0f, RainHeight, 0f);
    }

    private const float RainHeight = 9f;

    // The lock is mended when all four of the silo's own steps are done, a bit for each.
    private const int AllStepsDone = 0b1111;

    /// <summary>Plain rain: thin grey streaks falling from a box over the camera. The AI's first look.</summary>
    private static CpuParticles3D MakeRain() => new()
    {
        Name = "Rain",
        Emitting = false,
        Visible = false,
        Amount = 1200,
        Lifetime = 0.9,
        LocalCoords = false,
        EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
        EmissionBoxExtents = new Vector3(14f, 0.1f, 14f),
        Direction = Vector3.Down,
        Spread = 0f,
        Gravity = Vector3.Zero,
        InitialVelocityMin = 20f,
        InitialVelocityMax = 20f,
        Mesh = new QuadMesh
        {
            Size = new Vector2(0.02f, 0.5f),
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
                AlbedoColor = new Color(0.7f, 0.72f, 0.78f, 0.55f),
            },
        },
    };

    private void SmokeClock(ulong now)
    {
        if (welcome is null && now - startedAtMs >= SmokeWelcomeLimitMs)
        {
            GD.Print("smoke: no welcome within 15 seconds");
            Finish(1);
        }
        else if (welcome is not null && now - welcomedAtMs >= smokeSendingMs)
        {
            GD.Print("smoke: done");
            Finish(0);
        }
    }

    private void Finish(int exitCode)
    {
        finished = true;
        connection?.Dispose();
        connection = null;
        GetTree().Quit(exitCode);
    }
}
