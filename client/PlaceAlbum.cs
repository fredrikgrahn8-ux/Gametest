using System.Globalization;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Pictures and times of the highland place without anybody at the bench: <c>--bench=place --place-album=&lt;folder&gt;</c>. A line makes a picture:
/// <c>name air time layers place</c>, where the layers are the numbers of those that are on, or 0, and the place is <c>rise</c>, <c>silo</c>, <c>hatch</c> or
/// <c>path:&lt;0 to 1&gt;</c>, or <c>at:x,z,degrees,pose,speed</c>, anywhere, walking or running where it stands. After that can come, in any order: <c>look=x,height,z,round,up,metres</c>, from where the camera looks, as <see cref="PlaceCamera.Look"/>
/// takes it, the height over the ground; or <c>face=round,up,metres,height</c>, at the figure from so many degrees to its left, at its face or, where there is a height, so high over
/// its feet; or <c>hand=Right,round,up,metres</c>, at one of its hands; <c>who=woman</c> and <c>weapon=standard</c>, who stands there with what, and <c>wears=coat,0.4,0,0.3</c>, in which suit, how worn, wet and muddy (see <see cref="Outfit.Of"/>), until another line says else; <c>size=1920x1080</c>; <c>measure</c>, which prints what a frame takes and the memory; and
/// <c>shadows=2,4096</c>, how smooth their edges are and how many points the map has; and <c>air.name=value</c>, <c>sun.</c>, <c>view.</c> or the beginning of
/// a node's name, such as <c>Ground.</c>, which try one of the engine's own settings until the next line. <c>--place-list=&lt;file&gt;</c> gives other lines.
/// </summary>
internal static class PlaceAlbum
{
    private const string ListOption = "--place-list=";

    // The sky's light is worked out over the first few frames.
    private const int FramesToSettle = 16;
    private const int AveragesHeld = 4;
    private static readonly Vector2I Size = new(1920, 1080);

    private static readonly string[] Lines =
    [
        "rise-day middle 16:00 1234 rise measure",
        "rise-dusk middle 17:05 1234 rise measure",
        "silo-day middle 16:00 1234 silo measure",
        "silo-dusk middle 17:05 1234 silo measure",
        "hatch-day middle 16:00 1234 hatch measure",
        "near-ground middle 16:00 1234 silo look=-3.4,0.1,-6.5,200,28,1.6 measure",
    ];

    /// <summary>Draws them all and quits: with 0, or with 1 and a line that says why.</summary>
    public static async Task Draw(PlaceView view, string folder, SceneTree tree)
    {
        try
        {
            var list = OS.GetCmdlineUserArgs().LastOrDefault(a => a.StartsWith(ListOption, StringComparison.Ordinal))?[ListOption.Length..];
            Directory.CreateDirectory(folder);
            foreach (var words in (list is null ? Lines : await File.ReadAllLinesAsync(list)).Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Where(w => w.Length > 0 && w[0][0] != '#'))
            {
                await Draw(view, tree, words, Path.Combine(folder, words[0] + ".png"));
            }

            EngineExit.Quit(tree, 0, "bench");
        }
        catch (Exception e)
        {
            GD.PrintErr($"bench: the place's pictures stopped: {e.GetType().Name}: {e.Message}");
            EngineExit.Quit(tree, 1, "bench");
        }
    }

    private static async Task Draw(PlaceView view, SceneTree tree, string[] words, string path)
    {
        view.PictureOf(Size);
        view.Light.IsStill = true;
        foreach (var layer in PlaceLayers.Each)
        {
            view.Layers.Set(layer, words[3].Contains((char)('1' + (int)layer), StringComparison.Ordinal));
        }

        view.ShowAir(PlaceAir.All.First(a => a.Word == words[1]));
        view.ShowTime(words[2]);
        string? Said(string option) => words.LastOrDefault(w => w.StartsWith(option, StringComparison.Ordinal))?[option.Length..];
        if (Said("who=") is { } who)
        {
            await view.Figure.Become(Figure.Of(who));
        }

        if (Said("wears=") is { } wears)
        {
            view.Dress(Outfit.Of(wears));
        }

        if (Said("weapon=") is { } weapon)
        {
            await view.Figure.Carry(weapon);
        }

        switch (words[4].Split(':'))
        {
            case ["rise"]:
                view.Visit.FromRise();
                break;
            case ["silo"]:
                view.Visit.AtSilo();
                break;
            case ["hatch"]:
                view.Visit.AtHatch();
                break;
            case ["path", var share]:
                view.Visit.OnPath(Number(share));
                break;
            case ["at", var numbers]:
                var at = numbers.Split(',');
                view.Visit.Put(Number(at[0]), Number(at[1]), Number(at[2]), Enum.Parse<HoldPose>(at[3], ignoreCase: true), at.Length > 4 ? Number(at[4]) : 0);
                break;
            default:
                throw new FormatException($"'{words[4]}' is no place in the highlands");
        }

        var back = new List<Action>();
        foreach (var word in words.Skip(5).Where(w => w != "measure"))
        {
            var (name, value) = (word[..word.IndexOf('=', StringComparison.Ordinal)], word[(word.IndexOf('=', StringComparison.Ordinal) + 1)..]);
            if (name == "look")
            {
                var n = value.Split(',').Select(Number).ToArray();
                view.Visit.Look(view.Ground.OnGround(new Vector3(n[0], 0, n[2])) + new Vector3(0, n[1], 0), n[3], n[4], n[5]);
            }
            else if (name is "face" or "hand")
            {
                // The head has come where the pose has it only when that has been drawn.
                for (var i = 0; i < FramesToSettle; i++)
                {
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                }

                var said = value.Split(',');
                var n = said.Skip(name == "hand" ? 1 : 0).Select(Number).ToArray();
                if (name == "hand")
                {
                    view.Visit.LookAtHand(said[0], n[0], n[1], n[2]);
                }
                else
                {
                    view.Visit.LookAtFigure(n[0], n[1], n[2], n.Length > 3 ? n[3] : 0);
                }
            }
            else if (name is "who" or "weapon" or "wears")
            {
                continue;
            }
            else if (name == "size")
            {
                var n = value.Split('x').Select(Number).ToArray();
                view.PictureOf(new Vector2I((int)n[0], (int)n[1]));
            }
            else if (name == "shadows")
            {
                var n = value.Split(',').Select(Number).ToArray();
                RenderingServer.DirectionalSoftShadowFilterSetQuality((RenderingServer.ShadowQuality)(int)n[0]);
                RenderingServer.DirectionalShadowAtlasSetSize((int)n[1], true);
            }
            else
            {
                var viewport = view.Camera.Node.GetViewport();
                var (of, setting) = (name[..name.IndexOf('.', StringComparison.Ordinal)], name[(name.IndexOf('.', StringComparison.Ordinal) + 1)..]);
                GodotObject[] tried = of switch
                {
                    "air" => [view.Light.Air],
                    "sun" => [view.Light.Sun],
                    "view" => [viewport],
                    _ => [.. viewport.GetChildren().Concat(viewport.GetNode("Growth").GetChildren()).Concat(viewport.GetNode("Rocks").GetChildren()).Where(c => c.Name.ToString().StartsWith(of, StringComparison.Ordinal))],
                };
                foreach (var one in tried)
                {
                    var before = one.Get(setting);
                    back.Add(() => one.Set(setting, before));
                    one.Set(setting, GD.StrToVar(value));
                }
            }
        }

        for (var i = 0; i < FramesToSettle; i++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        view.Save(path);
        GD.Print($"bench: picture {path}");
        if (words.Contains("measure"))
        {
            await Time(view.FrameTime, tree, words[0]);
        }

        back.ForEach(b => b());
    }

    private static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);

    private static async Task Time(FrameTime time, SceneTree tree, string name)
    {
        var averages = new List<(double Average, double Shortest)>();
        while (averages.Count < AveragesHeld)
        {
            var seen = time.Averages;
            while (time.Averages == seen)
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            averages.Add((time.Milliseconds, time.Shortest));
        }

        var held = averages.Skip(1).ToArray();
        var megabytes = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1e6;
        GD.Print(string.Create(
            CultureInfo.InvariantCulture, $"bench: time {name}: {held.Min(a => a.Average):F1} ms on average, {held.Min(a => a.Shortest):F1} ms at the least, {megabytes:F0} MB on the card"));
    }
}
