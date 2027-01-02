using System.Net;
using Gametest.Client.Net;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The start menu: the client's build, the cluster found by LAN discovery and its build, the button to the test
/// match, the two renderer-measurement buttons, the measure of twelve people, the carbine's test bench and "Walk the ground". Also the entry point
/// that reads the command line and goes straight to the match, the renderer measurement, the test bench or "Walk the
/// ground" when told to.
/// </summary>
public partial class StartMenu : Control
{
    private const ulong AskIntervalMs = 1_000;
    private const ulong DiscoveryLimitMs = 5_000;

    private Discovery? discovery;
    private string? askAddress;
    private ulong askStartedAtMs;
    private ulong lastAskAtMs;
    private bool searching;
    private IPAddress? found;
    private string? refusal;
    private bool backFromBench;
    private bool backFromWalk;
    private bool backFromPeople;

    private Label cluster = null!;
    private Label mismatch = null!;
    private Label refused = null!;
    private Control manual = null!;
    private LineEdit addressField = null!;
    private Button start = null!;
    private Button measureForward = null!;
    private Button measureMobile = null!;
    private Control? autoFocused;
    private int measurePid;
    private int handoffPort = HandoffPorts.First;

    /// <summary>Goes back to the menu from <paramref name="from"/>, showing the gateway's reason for refusing.</summary>
    public static void Return(Node from, string reason)
    {
        ArgumentNullException.ThrowIfNull(from);
        var menu = GD.Load<PackedScene>("res://StartMenu.tscn").Instantiate<StartMenu>();
        menu.refusal = reason;
        Swap(from, menu);
    }

    /// <summary>Goes back to the menu from the test bench; the command line's <c>--bench</c> is not followed again.</summary>
    public static void ReturnFromBench(Node from)
    {
        ArgumentNullException.ThrowIfNull(from);
        var menu = GD.Load<PackedScene>("res://StartMenu.tscn").Instantiate<StartMenu>();
        menu.backFromBench = true;
        Swap(from, menu);
    }

    /// <summary>Goes back to the menu from "Walk the ground"; the command line's <c>--walk-ground</c> is not followed again.</summary>
    public static void ReturnFromWalk(Node from)
    {
        ArgumentNullException.ThrowIfNull(from);
        var menu = GD.Load<PackedScene>("res://StartMenu.tscn").Instantiate<StartMenu>();
        menu.backFromWalk = true;
        Swap(from, menu);
    }

    /// <summary>Goes back to the menu from the measure of twelve people; the command line's <c>--people-test</c> is not followed again.</summary>
    internal static void ReturnFromPeople(PeopleTest from)
    {
        var menu = GD.Load<PackedScene>("res://StartMenu.tscn").Instantiate<StartMenu>();
        menu.backFromPeople = true;
        Swap(from, menu, oldFirst: true);
    }

    /// <summary>
    /// Goes in again from a match that has no connection any more: a new one with the same address, window and key. The old one has
    /// closed its connection and its way to the other window. The first window's watch of the second goes on.
    /// </summary>
    /// <param name="from">The match that is over.</param>
    /// <param name="address">Its cluster.</param>
    /// <param name="slot">Its window of a test match, or null.</param>
    /// <param name="second">The second window's process, its log and whether it has joined, while it runs and this one watches it.</param>
    public static void ComeBack(Match from, IPAddress address, int? slot, (int Pid, string Log, bool Joined)? second)
    {
        ArgumentNullException.ThrowIfNull(from);
        var match = NewMatch(address, smokeRun: false, slot, from.HandoffPort, ClientOptions.DefaultSmokeSeconds);
        match.WasIn = true;
        if (second is { } watched)
        {
            match.WatchSecondWindow(watched.Pid, watched.Log, watched.Joined);
        }

        Swap(from, match, oldFirst: true);
    }

    public override void _Ready()
    {
        cluster = GetNode<Label>("%Cluster");
        mismatch = GetNode<Label>("%Mismatch");
        refused = GetNode<Label>("%Refused");
        manual = GetNode<Control>("%Manual");
        addressField = GetNode<LineEdit>("%Address");
        start = GetNode<Button>("%Start");
        GetNode<Label>("%Client").Text = $"Client  {ClientStamp.Display}";
        GetNode<Button>("%Connect").Pressed += OnConnectPressed;
        start.Pressed += OnStartPressed;
        measureForward = GetNode<Button>("%MeasureForward");
        measureMobile = GetNode<Button>("%MeasureMobile");
        measureForward.Pressed += () => OnMeasurePressed("forward_plus");
        measureMobile.Pressed += () => OnMeasurePressed("mobile");
        GetNode<Button>("%Bench").Pressed += () => Swap(this, new Bench());
        GetNode<Button>("%Walk").Pressed += () => Swap(this, NewWalk(null, null));
        GetNode<Button>("%MeasurePeople").Pressed += () => Swap(this, new PeopleTest());
        start.Disabled = true;
        manual.Visible = false;
        mismatch.Visible = false;

        if (SheetDrawer.Asked(OS.GetCmdlineUserArgs()) && refusal is null)
        {
            Swap(this, GD.Load<PackedScene>("res://SheetDrawer.tscn").Instantiate());
            return;
        }

        if (Terrain3DCheck.Asked(OS.GetCmdlineUserArgs()))
        {
            Swap(this, new Terrain3DCheck());
            return;
        }

        if (LandAlbum.Asked(OS.GetCmdlineUserArgs()))
        {
            Swap(this, new LandAlbum());
            return;
        }

        if (LandFilm.Asked(OS.GetCmdlineUserArgs()))
        {
            Swap(this, new LandFilm());
            return;
        }

        if (BodyCheck.Asked(OS.GetCmdlineUserArgs()))
        {
            Swap(this, new BodyCheck());
            return;
        }

        if (StockCheck.Asked(OS.GetCmdlineUserArgs()))
        {
            Swap(this, new StockCheck());
            return;
        }

        if (TurnCheck.Asked(OS.GetCmdlineUserArgs()))
        {
            Swap(this, new TurnCheck());
            return;
        }

        if (PeopleTest.Asked(OS.GetCmdlineUserArgs()) && refusal is null && !backFromPeople)
        {
            Swap(this, new PeopleTest());
            return;
        }

        if (Bench.Asked(OS.GetCmdlineUserArgs()) && refusal is null && !backFromBench)
        {
            Swap(this, new Bench());
            return;
        }

        if (WalkGround.Asked(OS.GetCmdlineUserArgs()) && refusal is null && !backFromWalk)
        {
            var args = OS.GetCmdlineUserArgs();
            if (WalkGround.SpacingAsked(args) is not { } spacing)
            {
                GD.PrintErr("walk-ground: the spacing must be 100, 150 or 230 (--walk-ground[=100|150|230])");
                GetTree().Quit(1);
                return;
            }

            Swap(this, NewWalk(spacing, WalkGround.ShotAsked(args)));
            return;
        }

        var options = ClientOptions.Parse(OS.GetCmdlineUserArgs());
        handoffPort = options.HandoffPort;
        if (options.MeasureRenderer && refusal is null)
        {
            Swap(this, GD.Load<PackedScene>("res://RendererTest.tscn").Instantiate());
            return;
        }

        var address = options.Address is { } text && IPAddress.TryParse(text, out var ip) ? ip : null;
        if (refusal is not null)
        {
            refused.Text = refusal;
            refused.Visible = true;
        }
        else
        {
            refused.Visible = false;
            if (options.TestMatchSlot is { } told)
            {
                TellLog(told, options.Address, address);
            }

            if (options.Smoke)
            {
                if (address is null)
                {
                    GD.Print("smoke: no address given (--address=<ip>)");
                    GetTree().Quit(1);
                    return;
                }

                Swap(this, NewMatch(address, smokeRun: true, slot: null, options.SmokeSeconds));
                return;
            }

            if (options.Timeline is { } path)
            {
                PlayTimeline(path, address);
                return;
            }

            if (options.TestMatchSlot is { } slot && address is not null)
            {
                EnterMatch(address, smokeRun: false, slot);
                return;
            }
        }

        FocusFirstButton();
        discovery = new Discovery();
        Search(options.Address);
    }

    public override void _ExitTree()
    {
        discovery?.Dispose();
        discovery = null;
    }

    public override void _Process(double delta)
    {
        UpdateMeasureButtons();
        if (discovery is null)
        {
            // The menu is not shown: it is on its way to the match, the bench or a measurement.
            return;
        }

        FocusFirstButton();

        discovery.Poll();
        var now = Time.GetTicksMsec();
        if (found is null && discovery.Found is { } answer)
        {
            searching = false;
            Show(answer.Reply, answer.Address);
            return;
        }

        if (!searching)
        {
            return;
        }

        if (now - askStartedAtMs >= DiscoveryLimitMs)
        {
            searching = false;
            cluster.Text = "No cluster found on the network. Address shown by cluster.sh:";
            manual.Visible = true;
        }
        else if (now - lastAskAtMs >= AskIntervalMs)
        {
            Ask(now);
        }
    }

    private static BuildStamp ClientStamp => BuildInfo.Read(typeof(StartMenu).Assembly);

    /// <summary>A test-match window's first lines in its log: what it was started with and where it will go.</summary>
    private static void TellLog(int slot, string? given, IPAddress? address)
    {
        GD.Print($"test match slot {slot}: engine arguments [{string.Join(", ", OS.GetCmdlineArgs())}]");
        GD.Print($"test match slot {slot}: own arguments [{string.Join(", ", OS.GetCmdlineUserArgs())}]");
        GD.Print(address is not null
            ? $"test match slot {slot}: connecting to {address}"
            : $"test match slot {slot}: no usable address (given: {given ?? "none"}); showing the start menu");
    }

    // One match after another: the old one goes out first, since its land gives the engine's settings back when it does (LightSettings),
    // and the new one says what it wants of them as soon as it is in.
    private static void Swap(Node from, Node to, bool oldFirst = false) => Callable.From(() =>
    {
        var tree = from.GetTree();
        if (oldFirst)
        {
            tree.Root.RemoveChild(from);
        }

        tree.Root.AddChild(to);
        tree.CurrentScene = to;
        from.QueueFree();
    }).CallDeferred();

    /// <summary>Asks for a cluster every second for five seconds: at one address if given, else by broadcast.</summary>
    private void Search(string? address)
    {
        askAddress = address;
        askStartedAtMs = Time.GetTicksMsec();
        searching = true;
        cluster.Text = "Looking for a cluster on the network…";
        Ask(askStartedAtMs);
    }

    private void Ask(ulong now)
    {
        lastAskAtMs = now;
        if (askAddress is null)
        {
            discovery?.Broadcast();
        }
        else
        {
            discovery?.Ask(askAddress);
        }
    }

    private void Show(DiscoveryReply reply, IPAddress address)
    {
        found = address;
        var clusterStamp = new BuildStamp(reply.Commit, reply.PullRequest);
        cluster.Text = $"Cluster {clusterStamp.Display}   found at {address}";
        mismatch.Visible = clusterStamp.Commit != ClientStamp.Commit;
        manual.Visible = false;
        start.Disabled = false;
    }

    private void OnConnectPressed()
    {
        var text = addressField.Text.Trim();
        if (found is not null || searching)
        {
            return;
        }

        if (!IPAddress.TryParse(text, out _))
        {
            refused.Text = $"Not an IP address: {text}";
            refused.Visible = true;
            return;
        }

        refused.Visible = false;
        manual.Visible = false;
        Search(text);
    }

    private void OnStartPressed()
    {
        if (found is null)
        {
            return;
        }

        // Another test match on this machine keeps the pair it has.
        handoffPort = HandoffPorts.Choose(ControlHandoff.IsFree);
        var pid = TestMatch.StartSecondWindow(found, handoffPort);
        if (pid <= 0)
        {
            refused.Text = "The second window could not be started.";
            refused.Visible = true;
            return;
        }

        var match = NewMatch(found, smokeRun: false, slot: 1);
        match.WatchSecondWindow(pid, TestMatch.SecondWindowLog);
        Swap(this, match);
    }

    private void OnMeasurePressed(string renderingMethod)
    {
        if (measurePid != 0)
        {
            return;
        }

        measurePid = Measure.Start(renderingMethod);
        if (measurePid == 0)
        {
            refused.Text = "The measurement window could not be started.";
            refused.Visible = true;
        }

        UpdateMeasureButtons();
    }

    /// <summary>
    /// Gives the focus to Start once it is enabled (the cluster found), so a gamepad can press it with <c>ui_accept</c>
    /// and move from it with <c>ui_up</c>, <c>ui_down</c>, <c>ui_left</c> and <c>ui_right</c>. Before that it goes to
    /// the manual address field if that is shown, else nowhere; it never lands on a button that starts something other
    /// than the match. It is left alone once the player has moved it elsewhere.
    /// </summary>
    private void FocusFirstButton()
    {
        var owner = GetViewport().GuiGetFocusOwner();
        if (owner is not null && owner != autoFocused && owner is not BaseButton { Disabled: true })
        {
            return;
        }

        // Only the match is focused by itself: never a button that starts a measurement, the bench or the walk.
        Control? first = start.IsVisibleInTree() && !start.Disabled
            ? start
            : addressField.IsVisibleInTree() ? addressField : null;
        if (first is null || first == owner)
        {
            return;
        }

        first.GrabFocus();
        autoFocused = first;
    }

    /// <summary>One measurement at a time: both buttons are off while the started window is still running.</summary>
    private void UpdateMeasureButtons()
    {
        if (measurePid != 0 && !OS.IsProcessRunning(measurePid))
        {
            measurePid = 0;
        }

        measureForward.Disabled = measurePid != 0;
        measureMobile.Disabled = measurePid != 0;
    }

    private void EnterMatch(IPAddress address, bool smokeRun, int? slot = null) =>
        Swap(this, NewMatch(address, smokeRun, slot));

    /// <summary>Goes straight to a match played by the timeline at <paramref name="path"/>, or quits with 1 saying why not.</summary>
    private void PlayTimeline(string path, IPAddress? address)
    {
        if (address is null)
        {
            GD.Print("frames: no address given (--address=<ip>)");
            GetTree().Quit(1);
            return;
        }

        if (TimelinePlayer.Load(path) is not { } timeline)
        {
            GetTree().Quit(1);
            return;
        }

        var match = NewMatch(address, smokeRun: false, slot: null);
        match.PlayTimeline(timeline);
        Swap(this, match);
    }

    /// <summary>"Walk the ground"; from the command line when <paramref name="spacing"/> is given.</summary>
    private static WalkGround NewWalk(int? spacing, string? shot)
    {
        var walk = GD.Load<PackedScene>("res://WalkGround.tscn").Instantiate<WalkGround>();
        if (spacing is { } cm)
        {
            walk.FromCommandLine(cm, shot);
        }

        return walk;
    }

    private Match NewMatch(IPAddress address, bool smokeRun, int? slot, int smokeSeconds = ClientOptions.DefaultSmokeSeconds) =>
        NewMatch(address, smokeRun, slot, handoffPort, smokeSeconds);

    private static Match NewMatch(IPAddress address, bool smokeRun, int? slot, int handoffPort, int smokeSeconds)
    {
        var match = GD.Load<PackedScene>("res://Match.tscn").Instantiate<Match>();
        match.Setup(address, smokeRun, slot, smokeSeconds);
        match.HandoffPort = handoffPort;
        return match;
    }
}
