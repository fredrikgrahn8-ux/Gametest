using System.Globalization;
using Gametest.Generators;
using Gametest.Logic.Fights;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules;
using Gametest.Rules.Bodies;
using Gametest.Rules.Camera;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Pictures and times of the match's highland without a match: <c>--land-album=&lt;folder&gt; --land-list=&lt;file&gt;</c>, and <c>--land-weapon=precise</c> for another weapon in all hands. A line makes a picture: <c>name look time weather x,z heading</c>, the place in metres as the
/// rules have it, and the heading in degrees from north towards east, as a compass has it. After that can come <c>pitch=</c>, <c>distance=</c> and <c>aside=</c> for the match's own camera behind the player, and <c>shoulder=right</c> or <c>left</c> for the one over it, and <c>walls</c> to keep it from what is solid, as the match does;
/// <c>person=metres,metres</c> for another so far ahead and to the right, and <c>low</c>, when no more than a metre of that one is over the ground; <c>silo=closed</c> or another state; <c>size=1920x1080</c>; <c>nobody</c>; <c>unnamed</c>, without the names over people; <c>quiet</c>, with the silo's name as the quiet screen has it; <c>lit</c>, when the buoys have noticed someone; <c>since=0,4.5</c>, where the weather was another so many seconds ago, as the rules number it; and <c>measure</c>, which prints what a frame takes.
/// What the people do is said with <c>does=Cuts,0.4,1</c> (what, how much of it is done, and whether it goes on), <c>other=</c> the same for the other, <c>act=Stoop</c>, <c>speed=</c> and <c>then=</c> for the speed when the picture is taken, <c>turn=</c> in degrees a second, <c>load=</c>, <c>tool=Torch</c>, <c>creeps</c>, <c>strolls</c> (both), <c>ready</c>
/// and <c>aims</c>; <c>crowd=12</c> stands so many round the place; <c>view=round,metres,height,at</c> looks at the own player from so many degrees round its front, so far off and so high up, at a point so high, with so wide a lens if a fifth number says it, at what is so far before the player if there is a sixth, and at the other with <c>other</c>; <c>late</c> lets one more come beside the own player in the very moment that the picture is taken; and <c>strip=seconds</c> makes eight
/// pictures of so long a time, after <c>wait=</c> seconds. <c>shot=Graze,150</c> is a shot of a fight from the own player at the other, so many milliseconds after the press, with what came of it, or <c>None</c>; with <c>spent</c> the other's suit is gone, and with <c>unseen</c> it is not seen who fired.
/// <c>still</c> is for a picture that is to be the same each time, also where there is no graphics card (<see cref="DrawStill"/>): nothing is drawn before all has come, and the land's own ground, what grows on it and what lies beyond it are left out.
/// </summary>
internal sealed partial class LandAlbum : Node3D
{
    private const string FolderOption = "--land-album=";
    private const string ListOption = "--land-list=";
    private const string WeaponOption = "--land-weapon=";
    private const string MatchScene = "res://Match.tscn";
    private const int FramesToSettle = 24;
    private const int AveragesHeld = 4;

    // A still picture: so many frames are drawn, and so long is each; and what has come is put in its place in so many steps more.
    private const string StillWord = "still";
    private const int StillFrames = 4;
    private const double StillFrameSeconds = 1 / 30.0;
    private const int StepsToPlace = 2;

    // No figure crouches yet: one that stands so deep in the ground is as low as one who does.
    private const float LowMetres = 0.78f;

    private static readonly NodePath nameOverHead = "Id";

    // What takes a minute a frame without a graphics card, by its names in the land.
    private static readonly string[] leftOutOfStill = ["Plants", "Fjord", "Beyond"];

    private readonly GroundView ground = new() { Name = "Ground" };
    private readonly Camera3D camera = new() { Name = "Camera", Current = true, Fov = 75 };
    private readonly SiloView silo = new() { Name = "Silo" };
    private readonly CrateView crates = new() { Name = "Crates" };
    private readonly BuoyView buoys = new() { Name = "Buoys" };
    private readonly TraceView traces = new() { Name = "Traces" };
    private readonly BorderView border = new() { Name = "Border" };
    private readonly OutpostView outpost = new() { Name = "Outpost" };
    private readonly ShotView shotView = new() { Name = "Shots" };
    private readonly LandView land;
    private readonly List<Player> people = [];
    private readonly Dictionary<Player, Vector3> walks = [];
    private float[]? view;
    private Func<double, CameraPose>? wanted;
    private double pitch = CameraRig.DefaultPitchDegrees;
    private CameraAtWalls atWalls = new();
    private CameraOverFallen overFallen = new();
    private int sees;
    private float turns;
    private OwnKnown known;
    private bool othersLie;
    private bool othersLock;
    private int? othersStep;
    private (FightHeft Heft, long AgeMs, bool IsSpent, bool IsUnseen)? shot;
    private long shotsDrawn;
    private bool othersStepGoes;
    private WorldEnvironment world = null!;
    private DirectionalLight3D sun = null!;
    private MatchLight light = null!;
    private (uint Day, byte Weather) now;
    private uint turn;

    // For a picture of a weather on its way: so many seconds go in the next frame, and none after it.
    private double? step;

    // Whether somebody else says what is to be shown (Show), and not the command line; and whether twelve stand close round the own player.
    private readonly bool isShownByOther;
    private bool standsClose;
    private bool hasGround;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public LandAlbum() => land = new LandView(LandLook.Rich);

    /// <summary>For a page that says what is to be shown (<see cref="Show"/>), in this look from the first.</summary>
    internal LandAlbum(LandLook look) => (land, isShownByOther) = (new LandView(look), true);

    /// <summary>All who have stood in it, the own player first; whoever is not in the picture is not visible.</summary>
    internal IReadOnlyList<Player> People => people;

    /// <summary>The look that is seen: not the one that was asked for, if the land could not be drawn in it.</summary>
    internal LandLook Look => land.IsShown ? land.Look : LandLook.Old;

    /// <summary>The camera, for whoever measures what it sees.</summary>
    internal Camera3D Camera => camera;

    /// <summary>Whether the command line asks for them.</summary>
    public static bool Asked(IReadOnlyList<string> args) => args.Any(a => a.StartsWith(FolderOption, StringComparison.Ordinal));

    public override void _Ready()
    {
        light = new MatchLight(this);
        (world, sun) = (light.Air, light.Sun);
        AddChild(ground);
        AddChild(camera);
        AddChild(land);
        AddChild(silo);
        AddChild(crates);
        AddChild(buoys);
        buoys.Raise(withLine: false);
        land.Meet(ground, camera, world, sun, silo, crates, buoys);
        AddChild(traces);
        AddChild(border);
        land.Meet(traces, border);
        AddChild(outpost);
        AddChild(shotView);
        land.Know(outpost);
        if (!isShownByOther)
        {
            _ = Draw();
        }
    }

    public override void _ExitTree() => light.Dispose();

    public override void _Process(double delta)
    {
        light.ShowTime(now.Day);
        world.Environment.FogDensity = WeatherLook.Of(now.Weather).FogDensity;
        land.Tell(now.Day, now.Weather, step ?? delta);
        step = step is null ? null : 0;
        if (ground.HasGround)
        {
            silo.Place(OnGround);
            outpost.Place(OnGround, groundReady: true);
            buoys.Refresh(camera.GlobalPosition, OnGround);
        }

        foreach (var (player, way) in walks)
        {
            var at = player.Position + ((float)delta * way);
            player.Position = at with { Y = ground.DrawnSurface(at.X, at.Z).Height };
            player.RotateY(turns * (float)delta);
        }

        if (people.Count > 0)
        {
            TellDeeds();
            land.Follow(people, delta);
            KeepFromWalls(delta);
            LookAtOwn();
            ShowShot();
        }
    }

    /// <summary>The moment of a shot that is asked for, for as long as the picture is. It is another shot in every frame, so that it goes from where they stand by then.</summary>
    private void ShowShot()
    {
        if (shot is not { } one)
        {
            shotView.Show([], 0, new ShotStage(_ => null, _ => null, (_, _, _) => 1, _ => false), 1);
            return;
        }

        var (from, to) = (people[0], people[1]);
        FightHeft? heft = one.Heft == FightHeft.None ? null : one.Heft;
        shotView.Show(
            [new ShotSeenNow(one.IsUnseen ? 0 : 1, 2, 0, !one.IsUnseen, heft, ++shotsDrawn)], one.AgeMs,
            new ShotStage(id => id == 1 ? from.MuzzleNow : null, id => id == 1 ? from.ChestNow : to.ChestNow, (_, muzzle, chest) => heft is null ? ShotWay.Share(Stops(), Cm(from.Position), Cm(to.Position), Cm(muzzle), Cm(chest)) : 1, _ => one.IsSpent) { Barrel = id => id == 1 ? from.BarrelNow : null }, 1);

        double? Stops() => SolidWorld.Of(silo: true, outpost: true).StopsAt(Gametest.Logic.Ground.SmallWorld, Cm(from.Position).X, Cm(from.Position).Z, Cm(to.Position).X, Cm(to.Position).Z);
        (int X, int Z) Cm(Vector3 at) => (ground.WorldCm(at.X), ground.WorldCm(at.Z));
    }

    private static double Number(string words) => double.Parse(words, CultureInfo.InvariantCulture);

    private static string? Given(string[] words, string name) => words.LastOrDefault(w => w.StartsWith(name + "=", StringComparison.Ordinal))?[(name.Length + 1)..];

    private async Task Draw()
    {
        var tree = GetTree();
        try
        {
            var args = OS.GetCmdlineUserArgs();
            var folder = args.Last(a => a.StartsWith(FolderOption, StringComparison.Ordinal))[FolderOption.Length..];
            var list = args.Last(a => a.StartsWith(ListOption, StringComparison.Ordinal))[ListOption.Length..];
            Directory.CreateDirectory(folder);
            PersonArmoury.All = args.LastOrDefault(a => a.StartsWith(WeaponOption, StringComparison.Ordinal))?[WeaponOption.Length..];
            var lines = (await File.ReadAllLinesAsync(list)).Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Where(w => w.Length > 5 && w[0][0] != '#').ToArray();
            // From before the ground is there: one frame of the land alone would take a minute.
            RenderingServer.RenderLoopEnabled = !lines.Any(w => w.Contains(StillWord));
            await MakeGround();
            foreach (var words in lines)
            {
                await Draw(tree, words, Path.Combine(folder, words[0] + ".png"));
            }

            EngineExit.Quit(tree, land.Bare > 0 ? 1 : 0, "land");
        }
        catch (Exception e)
        {
            GD.PrintErr($"land: the pictures stopped: {e.GetType().Name}: {e.Message}");
            EngineExit.Quit(tree, 1, "land");
        }
    }

    private async Task MakeGround()
    {
        var heights = await Task.Run(() => GroundView.HeightBytes(GroundView.MatchSpacingCm));
        ObjectDisposedException.ThrowIf(!IsInstanceValid(this), this);
        ground.Import(heights, GroundView.MatchSpacingCm, camera, vertexGrid: false);
        await land.GroundIsThere(heights);
        hasGround = true;
    }

    /// <summary>What a line of words says, on the screen for as long as nothing else is said; done when all of it is there. No picture is taken. It ends with an <see cref="ObjectDisposedException"/> if this goes meanwhile.</summary>
    /// <param name="words">As on a line of the list: a name first, which is not used.</param>
    internal async Task Show(string[] words)
    {
        standsClose = false;
        if (!hasGround)
        {
            await MakeGround();
        }

        await Arrange(GetTree(), words);
    }

    /// <summary>
    /// Twelve people close by, as near as the first level of detail is seen, each on its way and going nowhere: the own player with his back to the camera, five as near as he and six behind them in the gaps, whose faces are seen. Half of them aim.
    /// They stand round where the own player stood, and the camera where it sees all of them.
    /// </summary>
    internal void StandClose()
    {
        const int many = 12;
        const float own = 3.5f;
        const float near = 3.2f;
        const float behind = 4.9f;
        const float eye = 1.9f;
        const int ownAt = 6;
        var (ahead, from) = (-people[0].GlobalBasis.Z, people[0].Position);
        var eyes = from - (own * ahead);
        eyes.Y = ground.DrawnSurface(eyes.X, eyes.Z).Height + eye;
        camera.LookAtFromPosition(eyes, eyes + ahead + (0.14f * Vector3.Down), Vector3.Up);
        for (var i = 0; i < many; i++)
        {
            var at = i == 0 ? ownAt : i <= ownAt ? i - 1 : i;
            var way = ahead.Rotated(Vector3.Up, Mathf.DegToRad(42 - (at * 84f / (many - 1))));
            var away = i == 0 ? own : at % 2 == 0 ? near : behind;
            // That far to the middle of the room that a person is in, which is where his level of detail is reckoned from.
            var flat = away;
            for (var turn = 0; turn < 4; turn++)
            {
                var middle = ground.DrawnSurface(eyes.X + (flat * way.X), eyes.Z + (flat * way.Z)).Height + (float)PersonLevels.MiddleHeight;
                flat = Mathf.Sqrt((away * away) - ((eyes.Y - middle) * (eyes.Y - middle)));
            }

            var feet = eyes + (flat * way);
            var turned = i == 0 ? ahead : (-way).Rotated(Vector3.Up, Mathf.DegToRad((i % 3 * 25) - 25));
            Put(i, ground.WorldCm(feet.X) / 100.0, ground.WorldCm(feet.Z) / 100.0, 180 - Mathf.RadToDeg(Mathf.Atan2(-turned.X, -turned.Z)), true);
        }

        people.ForEach(p => p.GetNode<Label3D>(nameOverHead).Visible = false);
        walks.Clear();
        (view, wanted, standsClose) = (null, null, true);
    }

    private async Task Draw(SceneTree tree, string[] words, string path)
    {
        var isStill = words.Contains(StillWord);
        RenderingServer.RenderLoopEnabled = !isStill;
        await Arrange(tree, words);

        if (Given(words, "act") is { } act)
        {
            people[0].Does(Enum.Parse<PersonAct>(act));
        }

        await Wait(Number(Given(words, "wait") ?? "0"));
        if (Given(words, "then") is { } then)
        {
            Go(Number(then));
        }

        if (words.Contains("late"))
        {
            var by = people[0].ToGlobal(new Vector3(1.5f, 0, -1.6f));
            Put(people.Count, ground.WorldCm(by.X) / 100.0, ground.WorldCm(by.Z) / 100.0, 180, true);
        }

        if (isStill)
        {
            for (var i = 0; i < StepsToPlace; i++)
            {
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            DrawStill(words[0], path);
            return;
        }

        var pictures = Given(words, "strip") is { } seconds ? (Count: 8, Each: Number(seconds) / 7) : (Count: 1, Each: 0);
        for (var i = 0; i < pictures.Count; i++)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServerInstance.SignalName.FramePostDraw);
            using var picture = GetViewport().GetTexture().GetImage();
            picture.SavePng(pictures.Count > 1 ? path.Replace(".png", $"-{i}.png", StringComparison.Ordinal) : path);
            await Wait(pictures.Each);
        }

        async Task Wait(double seconds)
        {
            for (var gone = 0.0; gone < seconds; gone += GetProcessDeltaTime())
            {
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
        }

        GD.Print($"land: saved {words[0]}");
        if (words.Contains("measure"))
        {
            await Measure(tree, words[0]);
        }
    }

    /// <summary>All that the words say is put there, and waited for until it is.</summary>
    private async Task Arrange(SceneTree tree, string[] words)
    {
        var face = words[2].Split(':');
        now = ((uint)(((Number(face[0]) * 60) + Number(face[1])) * DayClock.DayLengthMs / 1440), words[3] switch { "fog" => 1, "rain" => 2, _ => 0 });
        var look = LandLooks.Of(words[1]) ?? throw new FormatException($"'{words[1]}' is no look");
        if (look != land.Look)
        {
            land.Show(look);
        }

        Stand(words);
        var state = Given(words, "silo");
        silo.Visible = state != "none";
        land.ShowSilo(SiloState.Named.FirstOrDefault(s => s.Name == state).State ?? SiloState.Closed);
        traces.ShowMarks(new TracesNear(turn, words.Contains("prints") ? Prints(words) : []), OnGround);
        border.Replace(words.Contains("border") ? [Line(words)] : [], 1990, (x, z) => ground.Drawn(x, ground.DrawnHeight((int)(x * 100), (int)(z * 100)) + 0.04f, z));
        crates.ShowThings(new ThingsNear(++turn, Given(words, "things") == "none" ? [] : Things(words)), OnGround);
        buoys.Show(new You(100, 0, 0, words.Contains("lit") ? [.. Enumerable.Range(0, byte.MaxValue).Select(id => new SensorNotice((byte)id, 1))] : null));
        land.Hurry(now.Day, now.Weather);
        Do(words);
        silo.ShowName(words.Contains("quiet"), true, camera);
        if (Given(words, "since")?.Split(',') is { } since)
        {
            // First the other weather, all there; then so many seconds of this one.
            var to = now;
            while (!land.IsReady)
            {
                await NextFrame(tree);
            }

            now.Weather = (byte)Number(since[0]);
            land.Hurry(now.Day, now.Weather);
            await NextFrame(tree);
            await NextFrame(tree);
            (now, step) = (to, Number(since[1]));
        }
        else
        {
            step = null;
        }

        for (var frame = 0; frame < FramesToSettle || !land.IsReady; frame++)
        {
            await NextFrame(tree);
        }
    }

    // Whoever goes back to the menu meanwhile takes all of this away, and then there is nothing to wait for.
    private async Task NextFrame(SceneTree tree)
    {
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        ObjectDisposedException.ThrowIf(!IsInstanceValid(this) || !IsInsideTree(), this);
    }

    /// <summary>
    /// One picture, of exactly so many frames of a set length, for the clouds go with the time that has been drawn. It is taken in one go: no step of the game comes between. The ground is as the old look has it, and no words stand over anything.
    /// That the silo is there is said only when it is, in its own form and surfaces, and all that was to lie there in theirs.
    /// </summary>
    private void DrawStill(string name, string path)
    {
        var leftOut = leftOutOfStill.Select(n => land.FindChild(n, owned: false) as Node3D ?? throw new InvalidOperationException($"there is no {n} in the land"))
            .Concat(FindChildren("*", nameof(Label3D), owned: false).Cast<Node3D>()).Where(n => n.Visible).ToArray();
        ground.Dress(null);
        SetSeen(false);
        for (var i = 0; i < StillFrames; i++)
        {
            RenderingServer.ForceDraw(false, StillFrameSeconds);
        }

        using (var picture = GetViewport().GetTexture().GetImage())
        {
            picture.SavePng(path);
        }

        var there = !land.HasSilo ? "without the silo" : land.Unformed > 0 ? $"without the form of {land.Unformed} of its things" : "silo there";
        GD.Print($"land: still {name} drawn, {StillFrames} frames, {there}");
        // For the next line, which may be without the word.
        SetSeen(true);
        land.Surface!.Show(true);

        void SetSeen(bool isSeen)
        {
            foreach (var one in leftOut)
            {
                one.Visible = isSeen;
            }
        }
    }

    /// <summary>What the own player and the other do, by the words. It is told as the server would tell it, and <see cref="PersonDeeds"/> makes of it what it makes of it in a match: from too far off nobody works.</summary>
    private void Do(string[] words)
    {
        sees = words.Contains("other") ? 1 : 0;
        view = Given(words, "view")?.Split(',').Select(n => (float)Number(n)).ToArray();
        camera.Fov = view?.Length > 4 ? view[4] : 75;
        turns = Mathf.DegToRad((float)Number(Given(words, "turn") ?? "0"));
        var (own, other) = (Told("does"), Told("other"));
        var step = Step(own.Deed) ?? Step(other.Deed);
        var told = step == Step(own.Deed) ? own : other;
        var isUp = words.Contains("ready") || words.Contains("aims");
        known = new OwnKnown
        {
            Job = step is not { } on ? null : new JobNow((byte)on, (int)(told.Share * Silo.Steps[on].In(WorkWay.Safe).Seconds * 1000 / TurnClock.TurnMilliseconds), told.GoesOn, 0, Step: (byte)on),
            IsConnected = true, HasSilo = true, HoldsWork = Step(own.Deed) is not null, IsDowned = own.Deed == Deed.Lies, Creeps = words.Contains("creeps"), Strolls = words.Contains("strolls"),
            CarriedG = (int)(Number(Given(words, "load") ?? "0") * PersonBearing.MostKilograms * 1000), Hand = Given(words, "tool") is { } tool ? Enum.Parse<InHand>(tool) : InHand.Weapon,
            Marks = isUp, Locks = words.Contains("aims"),
        };
        (othersLie, othersLock) = (other.Deed == Deed.Lies, isUp);
        (othersStep, othersStepGoes) = (Step(other.Deed), other.GoesOn);
        shot = Given(words, "shot")?.Split(',') is { } fired ? (Enum.Parse<FightHeft>(fired[0]), (long)Number(fired[1]), words.Contains("spent"), words.Contains("unseen")) : null;
        Go(Number(Given(words, "speed") ?? "0"));
        TellDeeds();
        if (people[0].Seen.Deed != own.Deed || (people.Count > 1 && people[1].Visible && people[1].Seen.Deed != other.Deed))
        {
            GD.PrintErr($"land: {words[0]}: nobody could be drawn at that in a match: {people[0].Seen.Deed}, {people.ElementAtOrDefault(1)?.Seen.Deed}");
        }

        (Deed Deed, double Share, bool GoesOn) Told(string name) => Given(words, name)?.Split(',') is { } does ? (Enum.Parse<Deed>(does[0]), Number(does[1]), does[2] == "1") : default;

        static int? Step(Deed deed) => deed switch { Deed.Cuts => 0, Deed.Unlocks => 1, Deed.Kneels => 2, Deed.Lifts => 3, _ => null };
    }

    /// <summary>What each is drawn doing, as in a match.</summary>
    private void TellDeeds()
    {
        if (standsClose)
        {
            for (var i = 0; i < people.Count; i++)
            {
                // As one who creeps toward another with a lock on him, or as one who strolls.
                var aims = i % 4 >= 2;
                people[i].ShownSpeed = 1.5;
                people[i].Seen = PersonDeeds.OfOwn(new OwnKnown { Speed = people[i].ShownSpeed, Strolls = !aims, Marks = aims, Locks = aims });
            }

            return;
        }

        var own = people[0];
        known = known with { XCm = ground.WorldCm(own.Position.X), ZCm = ground.WorldCm(own.Position.Z), Speed = own.ShownSpeed };
        own.Seen = PersonDeeds.OfOwn(known);
        LieDown(own);
        var others = people.Skip(1).Where(p => p.Visible).ToArray();
        own.Marks = known.Marks ? others.FirstOrDefault() : null;
        var seen = PersonDeeds.OfOthers(known, [.. others.Select(p => new OtherKnown
        {
            Speed = p.ShownSpeed, Strolls = known.Strolls, IsDowned = othersLie && p == people[1], LocksOnYou = othersLock, Step = p == people[1] ? othersStep : null, StepGoes = othersStepGoes,
        })]);
        for (var i = 0; i < others.Length; i++)
        {
            (others[i].Seen, others[i].Marks) = (seen[i], seen[i].MarksYou ? own : null);
            LieDown(others[i]);
        }

        // As the server has them.
        void LieDown(Player one) => one.IsDown(
            one.Seen.Deed == Deed.Lies,
            new State(ground.WorldCm(one.Position.X), ground.WorldCm(one.Position.Z), Heading.Normalise((int)Math.Round(-one.RotationDegrees.Y * 100.0))),
            SolidWorld.Of(silo: true, outpost: true).Obstacles);
    }

    /// <summary>All walk ahead at this speed from now on.</summary>
    private void Go(double speed)
    {
        walks.Clear();
        foreach (var one in people)
        {
            one.ShownSpeed = speed;
            if (speed > 0 || turns != 0)
            {
                walks[one] = -(float)speed * one.GlobalBasis.Z;
            }
        }
    }

    /// <summary>The camera before the own player or the other, where <c>view=</c> has it.</summary>
    private void LookAtOwn()
    {
        if (view is null)
        {
            return;
        }

        var one = people[Math.Min(sees, people.Count - 1)];
        var (sin, cos) = MathF.SinCos(Mathf.DegToRad(view[0]));
        var at = one.GlobalPosition;
        var round = one.GlobalBasis * new Vector3(-sin, 0, -cos);
        if (view.Length > 5)
        {
            at -= view[5] * one.GlobalBasis.Z;
        }

        camera.LookAtFromPosition(at + (view[1] * round) + (view[2] * Vector3.Up), at + (view[3] * Vector3.Up), Vector3.Up);
    }

    /// <summary>The own player at a place and the match's camera behind it, and another where that is asked for.</summary>
    private void Stand(string[] words)
    {
        var at = words[4].Split(',');
        var heading = Number(words[5]);
        var isEmpty = words.Contains("nobody");
        var feet = Put(0, Number(at[0]), Number(at[1]), heading, !isEmpty);
        var other = Given(words, "person")?.Split(',');
        var (sin, cos) = Math.SinCos(heading * Math.PI / 180);
        if (other is not null)
        {
            var (ahead, aside) = (Number(other[0]), Number(other[1]));
            Put(1, Number(at[0]) + (ahead * sin) + (aside * cos), Number(at[1]) + (ahead * cos) - (aside * sin), heading + 180 + (other.Length > 2 ? Number(other[2]) : 0), true, words.Contains("low") ? LowMetres : 0);
        }

        var crowd = int.Parse(Given(words, "crowd") ?? "0", CultureInfo.InvariantCulture);
        for (var i = 2; i < crowd; i++)
        {
            // In an arc before the player, each looking somewhere.
            var (out_, round) = (3.5 + (i % 4 * 2.6), (i - ((crowd + 1) / 2.0)) * 0.13);
            Put(i, Number(at[0]) + (out_ * Math.Sin((heading * Math.PI / 180) + round)), Number(at[1]) + (out_ * Math.Cos((heading * Math.PI / 180) + round)), heading + (i * 67), true);
        }

        for (var i = other is null && crowd < 2 ? 1 : Math.Max(crowd, 2); i < people.Count; i++)
        {
            people[i].Visible = false;
        }

        people.ForEach(p => p.GetNode<Label3D>("Id").Visible = !words.Contains("unnamed"));
        // The rules' heading is from the drawn north that is the other way round: a compass is easier to write.
        pitch = Given(words, "pitch") is { } steep ? Number(steep) : CameraRig.DefaultPitchDegrees;
        var (tilt, turned, far, side) = (pitch, Number(Given(words, "aside") ?? "0"), Given(words, "distance") is { } distance ? Number(distance) : CameraRig.DefaultDistanceMetres, Given(words, "shoulder"));
        double Height(double x, double z) => ground.DrawnSurface((float)x, (float)z).Height;
        CameraPose Pose(double round) => side is null
            ? CameraRig.Pose(feet.X, feet.Y, feet.Z, 180 - heading, turned + round, tilt, far, Height, CameraSettings.GroundClearanceMetres)
            : Shoulder.Pose(feet.X, feet.Y, feet.Z, 180 - heading, turned + round, tilt, CameraRig.DefaultDistanceMetres, side == "left" ? -1 : 1, Shoulder.AtFirst, Height, CameraSettings.GroundClearanceMetres);

        camera.StandAt(Pose(0));
        wanted = words.Contains("walls") ? Pose : null;
        atWalls = new CameraAtWalls();
        overFallen = new CameraOverFallen();
    }

    /// <summary>The camera as the match has it beside what is solid, where <c>walls</c> asks for it; what is solid may come later than the player.</summary>
    private void KeepFromWalls(double delta)
    {
        if (wanted is { } from)
        {
            var (sight, own) = (CameraPlace.Sight(land), people[0]);
            var (pose, head) = overFallen.Of(from(overFallen.RoundDegreesNow), CameraPlace.Head(own.Position), own.Lies, sight, delta);
            camera.StandAt(atWalls.Of(pose, head, sight, CameraPlace.IsIn(land), own.Seen.Works, delta, pitch));
        }
    }

    private Vector3 OnGround(int xCm, int zCm) => ground.Drawn(xCm / 100f, ground.DrawnHeight(xCm, zCm), zCm / 100f);

    /// <summary>A trail ahead of the player, for a look at prints in grass.</summary>
    private static TraceMark[] Prints(string[] words)
    {
        var (heading, at) = (Number(words[5]) * Math.PI / 180, words[4].Split(',').Select(Number).ToArray());
        var (sin, cos) = Math.SinCos(heading);
        // Each foot to its own side of a line a little beside the player's own.
        return [.. Enumerable.Range(-3, 40).Select(i => (Ahead: 0.75 * i, Aside: 1.1 + (i % 2 == 0 ? 0.1 : -0.1), Fresh: (byte)(94 - (2 * i))))
            .Select(p => new TraceMark(
                (int)(100 * (at[0] + (p.Ahead * sin) - (p.Aside * cos))), (int)(100 * (at[1] + (p.Ahead * cos) + (p.Aside * sin))), (short)(100 * Math.IEEERemainder(180 - Number(words[5]), 360)), p.Fresh))];
    }

    private static BorderSegment Line(string[] words)
    {
        var x = (int)(100 * (Number(words[4].Split(',')[0]) - 3));
        return new BorderSegment(x, -200_000, x, 200_000);
    }

    /// <summary>What lies before the silo in the presets, or <c>things=kind,ahead,right;...</c> before the player.</summary>
    private static ThingSeen[] Things(string[] words)
    {
        var heading = Number(words[5]) * Math.PI / 180;
        var at = words[4].Split(',').Select(Number).ToArray();
        var asked = Given(words, "things") is not { } given
            ? [("torch", -1102.0, -2.0), ("tool", -1098.0, -2.0), ("crate", -1096.4, -5.4), ("heavy", -1095.2, -4.1)]
            : given.Split(';').Select(t => t.Split(',')).Select(t => (t[0], at[0] + (Number(t[1]) * Math.Sin(heading)) - (Number(t[2]) * Math.Cos(heading)), at[1] + (Number(t[1]) * Math.Cos(heading)) + (Number(t[2]) * Math.Sin(heading)))).ToArray();
        return [.. asked.Select((t, i) => new ThingSeen(i + 1, (int)(t.Item2 * 100), (int)(t.Item3 * 100), WireRecipe(t.Item1)))];

        static CrateRecipeWire WireRecipe(string kind) => CrateRecipeWire.Of(kind switch
        {
            "torch" => GearThings.CuttingTorch, "tool" => GearThings.TestTool, "pack" => CellThings.Pack, "cassette" => CellThings.Cassette, "suit" => GearThings.TestSuit,
            "heavy" => CrateRecipe.Heavy, _ => CrateRecipe.First,
        });
    }

    private Vector3 Put(int which, double x, double z, double heading, bool isSeen, float sunk = 0)
    {
        while (people.Count <= which)
        {
            var one = GD.Load<PackedScene>("res://Player.tscn").Instantiate<Player>();
            AddChild(one);
            one.ShowId(people.Count + 1);
            one.Ground = ground;
            people.Add(one);
        }

        var (xCm, zCm) = ((int)Math.Round(x * 100), (int)Math.Round(z * 100));
        var feet = ground.Drawn((float)x, ground.DrawnHeight(xCm, zCm), (float)z);
        people[which].Place(feet with { Y = feet.Y - sunk }, 180 - heading);
        people[which].Visible = isSeen;
        people[which].IsDown(false, default, []);
        return feet;
    }

    private async Task Measure(SceneTree tree, string name)
    {
        var view = GetViewport().GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(view, true);
        var (card, drawing, frames, used) = (new List<double>(), new List<double>(), 0, System.Environment.CpuUsage.TotalTime);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (clock.Elapsed.TotalSeconds < AveragesHeld)
        {
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            card.Add(RenderingServer.ViewportGetMeasuredRenderTimeGpu(view));
            drawing.Add(RenderingServer.GetFrameSetupTimeCpu() + RenderingServer.ViewportGetMeasuredRenderTimeCpu(view));
            frames++;
        }

        // All that the program took of the processor, on all its threads; the engine's own time for the game's work has the waiting for the card in it.
        var own = (System.Environment.CpuUsage.TotalTime - used).TotalMilliseconds / Math.Max(frames, 1);
        var megabytes = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1e6;
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"land: time {name} the card {Middle(card):0.0} ms, the processor's drawing {Middle(drawing):0.0} ms, the whole program {own:0.0} ms of the processor for each frame, {megabytes:0} MB on the card"));
        RenderingServer.ViewportSetMeasureRenderTime(view, false);
    }

    /// <summary>The middle one, once the first few are over: one slow frame is not what a frame takes.</summary>
    private static double Middle(IEnumerable<double> times)
    {
        var sorted = times.Skip(3).Order().ToArray();
        return sorted.Length == 0 ? 0 : sorted[sorted.Length / 2];
    }
}
