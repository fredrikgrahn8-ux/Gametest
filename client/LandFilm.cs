using System.Globalization;
using Gametest.Client.Audio;
using Gametest.Generators;
using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules;
using Gametest.Rules.Bodies;
using Gametest.Rules.Camera;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sounds;
using Godot;

namespace Gametest.Client;

/// <summary>
/// A film of the match's land with its sound and without a match: <c>--land-film=&lt;script&gt;</c>, whose lines are <see cref="FilmShot"/>'s, with the engine's own <c>--write-movie</c>, which gives each picture its exact time however
/// long it takes to draw. Between the shots the land is worked out for the next, in the dark; the log says from which picture to which each shot is, and <c>tools/film/film.py</c> cuts by that. Nobody is there who plays: it shows what the
/// game draws and sounds like, and proves nothing.
/// </summary>
internal sealed partial class LandFilm : Node3D
{
    private const string Option = "--land-film=";
    private const string LookOption = "--look=";
    private const int FramesToSettle = 24;
    private const double FadeSeconds = 0.5;

    // Two who walk together do not walk in step: the other has walked for so many pictures when a shot begins, and then falls behind and catches up again, so far and so often.
    private const int FramesAhead = 11;
    private const double StraysMetres = 0.22;
    private const double StraysRadiansASecond = 0.9;
    private const float NearBuoyMetres = SensorText.ShownWithinCm / 100f;

    private readonly GroundView ground = new() { Name = "Ground" };
    private readonly Camera3D camera = new() { Name = "Camera", Current = true, Fov = 75 };
    private readonly SiloView silo = new() { Name = "Silo" };
    private readonly CrateView crates = new() { Name = "Crates" };
    private readonly BuoyView buoys = new() { Name = "Buoys" };
    private readonly TraceView traces = new() { Name = "Traces" };
    private readonly BorderView border = new() { Name = "Border" };
    private readonly OutpostView outpost = new() { Name = "Outpost" };
    private readonly ColorRect dark = new() { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly SoundPlayer player = new() { Name = "Sound" };
    private readonly Soundscape ear = new();
    private readonly List<Player> people = [];
    private readonly LandView land;
    private MatchLight light = null!;
    private FilmShot? shot;
    private (uint Day, byte Weather) now;
    private bool isOn;
    private bool isWoman;
    private bool mateWalks;
    private double gone;
    private double seconds;
    private int shots;
    private int frame;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public LandFilm() => land = new LandView(LandLooks.Of(OS.GetCmdlineUserArgs().LastOrDefault(a => a.StartsWith(LookOption, StringComparison.Ordinal))?[LookOption.Length..]) ?? LandLook.Rich);

    /// <summary>Whether the command line asks for one.</summary>
    public static bool Asked(IReadOnlyList<string> args) => args.Any(a => a.StartsWith(Option, StringComparison.Ordinal));

    public override void _Ready()
    {
        light = new MatchLight(this);
        foreach (var node in new Node[] { ground, camera, land, silo, crates, buoys, traces, border, outpost, player })
        {
            AddChild(node);
        }

        // The evening's world has the line across the valley.
        buoys.Raise(withLine: true);
        land.Meet(ground, camera, light.Air, light.Sun, silo, crates, buoys);
        land.Meet(traces, border);
        land.Know(outpost);
        silo.Box.GetNode<Label3D>("Label").Visible = false;
        var over = new CanvasLayer { Name = "Over" };
        dark.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        over.AddChild(dark);
        AddChild(over);
        _ = Play();
    }

    public override void _ExitTree() => light.Dispose();

    public override void _Process(double delta)
    {
        frame++;
        seconds += delta;
        light.ShowTime(now.Day);
        light.Air.Environment.FogDensity = WeatherLook.Of(now.Weather).FogDensity;
        land.Tell(now.Day, now.Weather, delta);
        if (!ground.HasGround || shot is null)
        {
            return;
        }

        if (isOn)
        {
            gone += delta;
            now = (now.Day + (uint)Math.Round(delta * 1000), shot.Then is { } then && gone >= then.At ? then.Weather : shot.Weather);
        }

        Stand(shot, gone);
        buoys.Show(new You(100, 0, 0, IsHeard ? [new SensorNotice(Nearest().Id, (byte)Channels.Sound)] : []));
        silo.Place(OnGround);
        outpost.Place(OnGround, groundReady: true);
        buoys.Refresh(camera.GlobalPosition, OnGround);
        TellDeeds(shot);
        land.Follow(people, delta);
        player.FacingDegrees = shot.HeadingAt(gone) + shot.Aside.At(gone / shot.Seconds);
        player.Play(isOn ? ear.Hear(Heard(shot)) : SoundFrame.Silence);
        dark.Color = Colors.Black with { A = isOn ? Dark(shot) : 1 };
    }

    /// <summary>The buoy that is nearest to the first of the people: the one that hears them.</summary>
    private Sensor Nearest() => buoys.Sensors.MinBy(b => OnGround(b.XCm, b.ZCm).DistanceSquaredTo(people[0].Position))!;

    private bool IsHeard => shot?.HeardAt is { } from && gone >= from;

    private float Dark(FilmShot of) => (float)Math.Max(
        of.FadesIn ? 1 - (gone / FadeSeconds) : 0,
        of.FadesOut ? 1 - ((of.Seconds - gone) / FadeSeconds) : 0);

    private async Task Play()
    {
        var tree = GetTree();
        try
        {
            var script = FilmShot.ReadAll(await File.ReadAllLinesAsync(OS.GetCmdlineUserArgs().Last(a => a.StartsWith(Option, StringComparison.Ordinal))[Option.Length..]));
            var heights = await Task.Run(() => GroundView.HeightBytes(GroundView.MatchSpacingCm));
            ground.Import(heights, GroundView.MatchSpacingCm, camera, vertexGrid: false);
            await land.GroundIsThere(heights);
            isWoman = script.Count > 0 && script[0].IsWoman;
            foreach (var one in script)
            {
                await Play(tree, one);
            }

            EngineExit.Quit(tree, land.Bare > 0 ? 1 : 0, "film");
        }
        catch (Exception e)
        {
            GD.PrintErr($"film: it stopped: {e.GetType().Name}: {e.Message}");
            EngineExit.Quit(tree, 1, "film");
        }
    }

    private async Task Play(SceneTree tree, FilmShot one)
    {
        (shot, gone, now) = (one, 0, (one.DayMs, one.Weather));
        silo.Visible = true;
        land.ShowSilo(one.Silo is { } name ? SiloState.Named.First(s => s.Name == name).State : SiloState.Closed);
        Stand(one, 0);
        land.Hurry(one.DayMs, one.Weather);
        for (var i = 0; i < FramesToSettle || !land.IsReady; i++)
        {
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        mateWalks = true;
        for (var i = 0; i < FramesAhead; i++)
        {
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        isOn = true;
        var from = frame;
        while (gone < one.Seconds)
        {
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        (isOn, mateWalks) = (false, false);
        shots += one.ShotAt is null ? 0 : 1;
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"film: {one.Name} is from picture {from + 1} to {frame}"));
    }

    /// <summary>The people and the camera, so far into a shot.</summary>
    private void Stand(FilmShot of, double at)
    {
        var (sin, cos) = Math.SinCos(of.Heading * Math.PI / 180);
        var (x, z) = PlaceOf(of, at);
        Put(0, x, z, of.HeadingAt(at), of.IsSeen, isOn ? of.SpeedAt(at) : 0);
        if (of.Round is { } metres)
        {
            Put(1, of.X + (metres * sin), of.Z - (metres * cos), of.HeadingAt(at) + 180, true, 0);
            people[0].Marks = people[1];
        }
        else if (of.Mate is { } mate)
        {
            var strays = of.SpeedAt(at) > 0 ? StraysMetres : 0;
            var ahead = mate.Ahead + (strays * Math.Sin(StraysRadiansASecond * at));
            var speed = of.SpeedAt(at) + (strays * StraysRadiansASecond * Math.Cos(StraysRadiansASecond * at));
            Put(1, x + (ahead * sin) + (mate.Aside * cos), z - (ahead * cos) + (mate.Aside * sin), of.Heading + mate.Turned, true, mateWalks ? speed : 0);
        }
        else if (people.Count > 1)
        {
            people[1].Visible = false;
        }

        if (of.Round is null)
        {
            people[0].Marks = null;
        }

        var share = at / of.Seconds;
        var (stands, gazes) = (Pose(of, of.StandsAt(share)), Pose(of, of.GazesAt(share)));
        camera.Fov = (float)of.Lens.At(share);
        camera.LookAtFromPosition(new Vector3((float)stands.X, (float)stands.Y, (float)stands.Z), new Vector3((float)gazes.LookX, (float)gazes.LookY, (float)gazes.LookZ), Vector3.Up);
    }

    /// <summary>The camera behind the player as it is when so much of the shot has gone, 0 to 1.</summary>
    private CameraPose Pose(FilmShot of, double share)
    {
        var (x, z) = PlaceOf(of, share * of.Seconds);
        var feet = OnDrawnGround(x, z);
        return CameraRig.Pose(
            feet.X, feet.Y, feet.Z, of.HeadingAt(share * of.Seconds), of.Aside.At(share), of.Pitch.At(share), of.Distance.At(share), (px, pz) => ground.DrawnSurface((float)px, (float)pz).Height, CameraSettings.GroundClearanceMetres);
    }

    /// <summary>What the people are drawn doing, as the match would have it who had been told what the script says.</summary>
    private void TellDeeds(FilmShot of)
    {
        PersonSeen Seen(int which, int? step, double kilograms) => new()
        {
            Speed = people[which].ShownSpeed,
            Deed = step is { } on ? PersonBearing.OfStep(isRepair: false, on) : Deed.None,
            GoesOn = step is not null,
            Share = gone / of.Seconds,
            Creeps = PersonBearing.SeemsToCreep(people[which].ShownSpeed, of.Strolls),
            Strolls = of.Strolls,
            Ready = of.Aims && which == 0,
            Aims = of.Aims && which == 0 && PersonBearing.CanAim(people[which].ShownSpeed, of.Strolls),
            Load = PersonBearing.Load((int)(kilograms * 1000)),
        };

        people[0].Seen = Seen(0, of.Work, of.LoadKg.Own);
        if (of.Mate is not null || of.Round is not null)
        {
            people[1].Seen = Seen(1, of.MateWork, of.LoadKg.Mate);
        }
    }

    /// <summary>Where the player is, in metres, so many seconds into a shot.</summary>
    private static (double X, double Z) PlaceOf(FilmShot of, double at)
    {
        var (x, z) = of.WalkedAt(at);
        return (of.X + x, of.Z + z);
    }

    private Vector3 OnDrawnGround(double x, double z)
    {
        var drawn = ground.Drawn((float)x, 0, (float)z);
        return drawn with { Y = ground.DrawnSurface(drawn.X, drawn.Z).Height };
    }

    private void Put(int which, double x, double z, double heading, bool isSeen, double speed)
    {
        while (people.Count <= which)
        {
            var one = GD.Load<PackedScene>("res://Player.tscn").Instantiate<Player>();
            AddChild(one);
            // 1 is the man and 2 the woman.
            one.ShowId(isWoman ? 2 - people.Count : people.Count + 1);
            one.GetNode<Label3D>("Id").Visible = false;
            one.Ground = ground;
            people.Add(one);
        }

        people[which].Place(OnDrawnGround(x, z), heading);
        people[which].Visible = isSeen;
        people[which].ShownSpeed = speed;
        people[which].ShownWay = shot?.WayAt(gone) ?? 0;
    }

    private Vector3 OnGround(int xCm, int zCm) => ground.Drawn(xCm / 100f, ground.DrawnHeight(xCm, zCm), zCm / 100f);

    /// <summary>What one would hear who stood there: the same as the match gives the ear, out of the script.</summary>
    private SoundSeen Heard(FilmShot of)
    {
        var (own, xCm, zCm) = Where(0);
        SoundPlace From(int atX, int atZ) => new((atX - xCm) / 100.0, (atZ - zCm) / 100.0);
        var kind = Ground.SmallWorld.KindAt(xCm, zCm);
        return new SoundSeen
        {
            Seconds = seconds,
            Weather = (Weather)now.Weather,
            DayMs = now.Day,
            HeightMetres = own.Y,
            Terrain = Soundscape.TerrainOf((dx, dz) => Ground.SmallWorld.HeightCm(GroundView.KeptInside(xCm + (int)(dx * 100)), GroundView.KeptInside(zCm + (int)(dz * 100))) / 100.0),
            Ground = kind,
            Surface = Tread(own, kind),
            SpeedMetresPerSecond = of.IsSeen ? of.SpeedAt(gone) : 0,
            Work = new SiloHeard { Place = From(Silo.XCm, Silo.ZCm), Step = of.Work ?? 0, Working = of.Work is not null, Done = of.Work is { } step ? (1 << step) - 1 : 0 },
            Walkers = of.Mate is null || of.Round is not null ? [] : [Walker(Where(1))],
            Outpost = From(Outpost.XCm, Outpost.ZCm) is { Metres: < Match.OutpostHeardMetres } town ? town : null,
            Buoys = [.. buoys.Sensors.Where(b => From(b.XCm, b.ZCm).Metres < NearBuoyMetres).Select(b => new BuoySeen(b.Id, From(b.XCm, b.ZCm), IsHeard && b.Id == Nearest().Id))],
            Shot = Match.SoundOwnWeapon with { Id = shots + (gone >= of.ShotAt ? 1 : 0) },
        };

        (Vector3 At, int XCm, int ZCm) Where(int which) => (people[which].Position, ground.WorldCm(people[which].Position.X), ground.WorldCm(people[which].Position.Z));

        WalkerSeen Walker((Vector3 At, int XCm, int ZCm) other)
        {
            var under = Ground.SmallWorld.KindAt(other.XCm, other.ZCm);
            return new WalkerSeen(2, From(other.XCm, other.ZCm), of.SpeedAt(gone), under, Tread(other.At, under));
        }
    }

    private Underfoot Tread(Vector3 at, GroundKind kind) => LandSteps.On(land, at, kind, (Weather)now.Weather);
}
