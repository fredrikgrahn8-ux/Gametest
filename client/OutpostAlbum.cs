using System.Globalization;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Pictures and times of the outpost without anybody at the bench: <c>--bench=outpost --outpost-album=&lt;folder&gt;</c>. A line makes a picture: <c>name air time place</c>, where the place is one of
/// <see cref="OutpostVisit.Spots"/> or <c>way:&lt;0 to 1&gt;</c>. After that can come: <c>look=x,height,z,round,up,metres</c>, from where the camera looks, the height over the ground; <c>size=1920x1080</c>; <c>alone</c>, without the
/// figure; <c>rain</c>; <c>spreads</c>, where what is bright spreads as it does in the match; <c>hide=name</c>, which takes away all nodes whose names begin so, to see what they cost; and <c>measure</c>, which prints what a frame takes and the memory. <c>--outpost-list=&lt;file&gt;</c> gives other lines.
/// </summary>
internal static class OutpostAlbum
{
    // The sky's light is worked out over the first few frames.
    private const int FramesToSettle = 16;
    private const int AveragesHeld = 4;
    private static readonly Vector2I Size = new(1920, 1080);

    private static readonly string[] Lines =
    [
        "gate-dusk middle 17:50 at-the-gate measure",
        "yard-day middle 15:30 in-the-yard measure",
        "counter-dusk middle 17:50 at-the-counter measure",
        "home-dusk middle 17:50 from-the-silo measure",
    ];

    /// <summary>Draws them all and quits: with 0, or with 1 and a line that says why.</summary>
    public static async Task Draw(OutpostPage page, string folder, string? list, SceneTree tree)
    {
        try
        {
            Directory.CreateDirectory(folder);
            foreach (var words in (list is null ? Lines : await File.ReadAllLinesAsync(list)).Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Where(w => w.Length > 0 && w[0][0] != '#'))
            {
                await Draw(page, tree, words, Path.Combine(folder, words[0] + ".png"));
            }

            EngineExit.Quit(tree, 0, "bench");
        }
        catch (Exception e)
        {
            GD.PrintErr($"bench: the outpost's pictures stopped: {e.GetType().Name}: {e.Message}");
            EngineExit.Quit(tree, 1, "bench");
        }
    }

    private static async Task Draw(OutpostPage page, SceneTree tree, string[] words, string path)
    {
        page.PictureOf(Size);
        page.Light.IsStill = true;
        page.ShowAir(PlaceAir.All.First(a => a.Word == words[1]));
        page.ShowRain(words.Contains("rain"));
        page.ShowSpread(words.Contains("spreads"));
        page.ShowTime(words[2]);
        if (words[3].StartsWith("way:", StringComparison.Ordinal))
        {
            page.Visit.Go(OutpostVisit.Spots[0]);
            page.Figure.StandOnPath(Number(words[3][4..]), HoldPose.AtRest);
        }
        else
        {
            page.Visit.Go(OutpostVisit.Spots.FirstOrDefault(s => s.Word == words[3]) ?? throw new FormatException($"'{words[3]}' is no place at the outpost"));
        }

        page.Figure.Node.Visible = !words.Contains("alone");
        var hidden = new List<Node3D>();
        foreach (var word in words.Skip(4).Where(w => w.Contains('=', StringComparison.Ordinal)))
        {
            var (name, value) = (word[..word.IndexOf('=', StringComparison.Ordinal)], word[(word.IndexOf('=', StringComparison.Ordinal) + 1)..]);
            if (name == "hide")
            {
                hidden.AddRange(Hide(page, value));
                continue;
            }

            var n = value.Split(name == "size" ? 'x' : ',').Select(Number).ToArray();
            if (name == "look")
            {
                page.Visit.LookFrom(page.Ground.OnGround(new Vector3(n[0], 0, n[2])) + new Vector3(0, n[1], 0), n[3], n[4], n[5]);
            }
            else if (name == "size")
            {
                page.PictureOf(new Vector2I((int)n[0], (int)n[1]));
            }
        }

        for (var i = 0; i < FramesToSettle; i++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        page.Save(path);
        GD.Print($"bench: picture {path}");
        if (words.Contains("measure"))
        {
            await Time(page.FrameTime, tree, words[0]);
        }

        hidden.ForEach(h => h.Visible = true);
    }

    /// <summary>Hides what is shown of the nodes whose names begin so.</summary>
    private static List<Node3D> Hide(OutpostPage page, string name)
    {
        List<Node3D> found = [.. page.Camera.GetViewport().FindChildren(name + "*", nameof(Node3D), true, false).OfType<Node3D>().Where(n => n.Visible)];
        found.ForEach(n => n.Visible = false);
        return found;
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
