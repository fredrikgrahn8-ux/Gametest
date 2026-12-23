using System.Globalization;
using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Pictures and times of the bench's things without anybody at it: <c>--bench=things --things-album=&lt;folder&gt;</c>. A line makes a picture:
/// <c>name thing state condition seed hour ground</c> and then where from: <c>stand</c>, a distance in metres at a player's eyes, or
/// <c>round,up,x,y,z,metres</c> as <see cref="ThingsView.Look"/> takes them. <c>--things-list=&lt;file&gt;</c> gives other lines, and with
/// <c>--things-measure</c> each view is held for some seconds, and the time that a frame takes is printed.
/// </summary>
internal static class ThingsAlbum
{
    private const string ListOption = "--things-list=";
    private const string MeasureOption = "--things-measure";

    // The sky's light is worked out over the first few frames.
    private const int FramesToSettle = 14;

    // The first of the averages is of a second in which something was built.
    private const int AveragesHeld = 4;
    private static readonly Vector2I Size = new(1920, 1080);

    // Close at hand: for each thing one place to look from.
    private static readonly (string Thing, string From)[] Near =
        [("crate", "140,32,0,0.17,0,0.6"), ("stack", "305,22,-0.1,0.3,0,0.8"), ("heavy", "140,30,0,0.1,0,0.75"), ("silo", "250,8,-1.2,1.6,-0.1,1.5")];

    private static readonly (string Word, string Condition)[] Conditions = [("new", "0"), ("worn", "0.65"), ("hard", "1")];
    private static readonly string[] Hours = ["day", "low"];

    /// <summary>
    /// What is drawn without a list: each thing new, worn and hard used, near, where one stands and at 10 and 30 metres, by day and in low
    /// sun; the silo's states at 10 metres; what is looked at closest; and today's boxes.
    /// </summary>
    private static IEnumerable<string> Lines =>
    [
        .. from near in Near
           from condition in Conditions
           from hour in Enumerable.Range(0, Hours.Length)
           from at in new[] { ("near", near.From), ("stand", "stand"), ("10m", "10"), ("30m", "30") }
           select $"{near.Thing}-{condition.Word}-{at.Item1}-{Hours[hour]} {near.Thing} closed {condition.Condition} 1 {hour} 0 {at.Item2}",
        .. from state in SiloState.Named.Select((s, i) => (s.Name, Number: i + 1))
           from hour in Enumerable.Range(0, Hours.Length)
           select $"state-{state.Number}-{state.Name}-10m-{Hours[hour]} silo {state.Name} 0.65 1 {hour} 0 10",
        "crates-grass-30m stack closed 0.65 1 0 1 30",
        "silo-grass-30m silo closed 0.65 1 0 1 30",
        // The same millimetres on a crate and on a silo: both are seen from as far, so that a pixel is as big.
        "scale-crate crate closed 1 1 0 0 192,12,-0.09,0.245,-0.17,0.24",
        "scale-silo silo closed 1 1 0 0 262,2,-1.27,2.05,-0.28,0.24",
        "silo-open-near silo casing-open 0.65 1 0 0 258,6,-1.3,1.6,0.1,1.9",
        "silo-broken-near silo lock-broken 1 1 0 0 235,8,-1.3,1.5,0,1.5",
        "silo-cut-near silo casing-open 0.35 1 0 0 262,4,-1.3,2.0,-0.2,0.45",
        "silo-coupling silo vessel-gone 0.65 1 0 0 300,14,0.33,4.2,-1,1.3",
        "silo-lugs silo vessel-free 0.65 1 0 0 240,30,0,5.4,0,1.8",
        "silo-feet silo closed 1 1 0 0 225,25,-1.35,0.2,-1.35,1.1",
        "silo-ladder silo closed 1 1 1 0 330,5,0,1.6,1.47,1.2",
        "today-stand today closed 0 1 0 0 stand",
        "today-30m today closed 0 1 0 0 30",
    ];

    /// <summary>Draws them all and quits: with 0, or with 1 and a line that says why.</summary>
    public static async Task Draw(ThingsView view, string folder, SceneTree tree)
    {
        try
        {
            var args = OS.GetCmdlineUserArgs();
            var list = args.LastOrDefault(a => a.StartsWith(ListOption, StringComparison.Ordinal))?[ListOption.Length..];
            var measures = args.Contains(MeasureOption);
            Directory.CreateDirectory(folder);
            view.PictureOf(Size);
            foreach (var words in (list is null ? [.. Lines] : await File.ReadAllLinesAsync(list)).Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Where(w => w.Length > 0 && w[0][0] != '#'))
            {
                var (thing, state) = (ThingsView.ThingOf(words[1]), ThingsView.StateOf(words[2]));
                view.Use(new Wear(Number(words[3]), int.Parse(words[4], CultureInfo.InvariantCulture)));
                if (await view.Show(thing, state) is { } why)
                {
                    // Else the picture would be of the thing before, under this one's name.
                    throw new InvalidOperationException(why);
                }

                view.ShowHour(int.Parse(words[5], CultureInfo.InvariantCulture));
                view.ShowGround(int.Parse(words[6], CultureInfo.InvariantCulture));
                switch (words[7].Split(','))
                {
                    case ["stand"]:
                        view.LookAsOneStands();
                        break;
                    case [var metres]:
                        view.LookAsOneStands(Number(metres));
                        break;
                    case [var round, var up, var x, var y, var z, var metres]:
                        view.Look(Number(round), Number(up), new Vector3(Number(x), Number(y), Number(z)), Number(metres));
                        break;
                    default:
                        throw new FormatException($"'{words[7]}' is no place to look from");
                }

                for (var i = 0; i < FramesToSettle; i++)
                {
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                }

                var path = Path.Combine(folder, words[0] + ".png");
                view.Save(path);
                GD.Print($"bench: picture {path}: {view.Figures}");
                if (measures)
                {
                    await Time(view, tree, words[0]);
                }
            }

            EngineExit.Quit(tree, 0, "bench");
        }
        catch (Exception e)
        {
            GD.PrintErr($"bench: the things' pictures stopped: {e.GetType().Name}: {e.Message}");
            EngineExit.Quit(tree, 1, "bench");
        }

        static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);
    }

    private static async Task Time(ThingsView view, SceneTree tree, string name)
    {
        var averages = new List<(double Average, double Shortest)>();
        while (averages.Count < AveragesHeld)
        {
            await tree.ToSignal(tree.CreateTimer(1.05), SceneTreeTimer.SignalName.Timeout);
            averages.Add(view.FrameMilliseconds);
        }

        var held = averages.Skip(1).ToArray();
        GD.Print(string.Create(
            CultureInfo.InvariantCulture, $"bench: time {name}: {held.Average(a => a.Average):F1} ms on average, {held.Min(a => a.Shortest):F1} ms at the least"));
    }
}
