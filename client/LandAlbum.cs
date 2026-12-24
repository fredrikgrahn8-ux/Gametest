using System.Globalization;
using Gametest.Generators;
using Gametest.Logic.Things;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Pictures and times of the match's highland without a match: <c>--land-album=&lt;folder&gt; --land-list=&lt;file&gt;</c>. A line makes a picture: <c>name look time weather x,z heading</c>, the place in metres as the
/// rules have it, and the heading in degrees from north towards east, as a compass has it. After that can come <c>pitch=</c>, <c>distance=</c> and <c>aside=</c> for the match's own camera behind the player;
/// <c>person=metres,metres</c> for another so far ahead and to the right, and <c>low</c>, when no more than a metre of that one is over the ground; <c>silo=closed</c> or another state; <c>size=1920x1080</c>; <c>nobody</c>; <c>unnamed</c>, without the names over people; <c>lit</c>, when the buoys have noticed someone; <c>since=0,4.5</c>, where the weather was another so many seconds ago, as the rules number it; and <c>measure</c>, which prints what a frame takes.
/// </summary>
internal sealed partial class LandAlbum : Node3D
{
    private const string FolderOption = "--land-album=";
    private const string ListOption = "--land-list=";
    private const string MatchScene = "res://Match.tscn";
    private const int FramesToSettle = 24;
    private const int AveragesHeld = 4;

    // No figure crouches yet: one that stands so deep in the ground is as low as one who does.
    private const float LowMetres = 0.78f;

    private readonly GroundView ground = new() { Name = "Ground" };
    private readonly Camera3D camera = new() { Name = "Camera", Current = true, Fov = 75 };
    private readonly SiloView silo = new() { Name = "Silo" };
    private readonly CrateView crates = new() { Name = "Crates" };
    private readonly BuoyView buoys = new() { Name = "Buoys" };
    private readonly TraceView traces = new() { Name = "Traces" };
    private readonly BorderView border = new() { Name = "Border" };
    private readonly LandView land;
    private readonly List<Player> people = [];
    private WorldEnvironment world = null!;
    private DirectionalLight3D sun = null!;
    private MatchLight light = null!;
    private (uint Day, byte Weather) now;
    private uint turn;

    // For a picture of a weather on its way: so many seconds go in the next frame, and none after it.
    private double? step;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public LandAlbum() => land = new LandView(LandLook.Rich);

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
        land.Meet(ground, camera, world, sun, silo, crates, buoys);
        AddChild(traces);
        AddChild(border);
        land.Meet(traces, border);
        _ = Draw();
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
            buoys.Refresh(camera.GlobalPosition, OnGround);
        }

        if (people.Count > 0)
        {
            land.Follow(people, delta);
        }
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
            var heights = await Task.Run(() => GroundView.HeightBytes(GroundView.MatchSpacingCm));
            ground.Import(heights, GroundView.MatchSpacingCm, camera, vertexGrid: false);
            await land.GroundIsThere(heights);
            foreach (var words in (await File.ReadAllLinesAsync(list)).Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Where(w => w.Length > 5 && w[0][0] != '#'))
            {
                await Draw(tree, words, Path.Combine(folder, words[0] + ".png"));
            }

            EngineExit.Quit(tree, 0, "land");
        }
        catch (Exception e)
        {
            GD.PrintErr($"land: the pictures stopped: {e.GetType().Name}: {e.Message}");
            EngineExit.Quit(tree, 1, "land");
        }
    }

    private async Task Draw(SceneTree tree, string[] words, string path)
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
        if (Given(words, "since")?.Split(',') is { } since)
        {
            // First the other weather, all there; then so many seconds of this one.
            var to = now;
            while (!land.IsReady)
            {
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            now.Weather = (byte)Number(since[0]);
            land.Hurry(now.Day, now.Weather);
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            (now, step) = (to, Number(since[1]));
        }
        else
        {
            step = null;
        }

        for (var frame = 0; frame < FramesToSettle || !land.IsReady; frame++)
        {
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        await ToSignal(RenderingServer.Singleton, RenderingServerInstance.SignalName.FramePostDraw);
        using (var picture = GetViewport().GetTexture().GetImage())
        {
            picture.SavePng(path);
        }

        GD.Print($"land: saved {words[0]}");
        if (words.Contains("measure"))
        {
            await Measure(tree, words[0]);
        }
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
        else if (people.Count > 1)
        {
            people[1].Visible = false;
        }

        people.ForEach(p => p.GetNode<Label3D>("Id").Visible = !words.Contains("unnamed"));
        // The rules' heading is from the drawn north that is the other way round: a compass is easier to write.
        var pose = Gametest.Rules.Camera.CameraRig.Pose(
            feet.X, feet.Y, feet.Z, 180 - heading, Number(Given(words, "aside") ?? "0"), Given(words, "pitch") is { } pitch ? Number(pitch) : Gametest.Rules.Camera.CameraRig.DefaultPitchDegrees, Given(words, "distance") is { } distance ? Number(distance) : Gametest.Rules.Camera.CameraRig.DefaultDistanceMetres,
            (x, z) => ground.DrawnSurface((float)x, (float)z).Height, CameraSettings.GroundClearanceMetres);
        camera.Position = new Vector3((float)pose.X, (float)pose.Y, (float)pose.Z);
        camera.LookAt(new Vector3((float)pose.LookX, (float)pose.LookY, (float)pose.LookZ), Vector3.Up);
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
        return feet;
    }

    private async Task Measure(SceneTree tree, string name)
    {
        var view = GetViewport().GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(view, true);
        var (all, least) = (new List<double>(), double.PositiveInfinity);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (clock.Elapsed.TotalSeconds < AveragesHeld)
        {
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var took = Math.Max(RenderingServer.ViewportGetMeasuredRenderTimeGpu(view), RenderingServer.GetFrameSetupTimeCpu() + RenderingServer.ViewportGetMeasuredRenderTimeCpu(view));
            all.Add(took);
            least = Math.Min(least, took);
        }

        var megabytes = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1e6;
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"land: time {name} {all.Skip(3).DefaultIfEmpty(0).Average():0.0} ms on average, {least:0.0} ms at the least, {megabytes:0} MB on the card"));
        RenderingServer.ViewportSetMeasureRenderTime(view, false);
    }
}
