using System.Globalization;
using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// A round through the view of the carbine in hands that nobody has to sit at: a picture of each pose, by day and at dusk,
/// from the player's place, from in front and close on both hands; how well the carbine is held in each pose, also with
/// the recipes at the ends of the sliders. The figures are printed, one line each:
/// <c>hands: &lt;recipe&gt; &lt;pose&gt;: right &lt;n&gt; mm from its point, ...</c>. Or how long a frame takes.
/// </summary>
internal static class HandsAlbum
{
    /// <summary>Frames to draw before a picture is taken: the sky's light is worked out over the first few, and the ground comes.</summary>
    public const int FramesToSettle = 40;

    // Between two pictures, in the same place.
    private const int FramesToChange = 6;

    private const double MeasureSeconds = 3.5;
    private const double WalkSeconds = 2.3;

    // From where, in degrees round from behind the figure, degrees up and metres.
    private static readonly (string Name, double Round, double Up, double Distance)[] Views =
    [
        ("player", 0, double.NaN, double.NaN),
        ("front", 150, 8, 2.1),
        ("right", -90, 8, 1.9),
        ("left", 85, 8, 1.9),
        ("right-hand", -75, 5, 0.55),
        ("left-hand", 105, -5, 0.6),
    ];

    /// <summary>Draws the pictures and prints how well the carbine is held.</summary>
    public static async Task Draw(HandsView view, string folder)
    {
        Directory.CreateDirectory(folder);
        view.Hands.Watched = true;
        var tree = view.GetTree();
        async Task Wait(int frames)
        {
            for (var i = 0; i < frames; i++)
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
        }

        async Task WaitSeconds(double seconds) => await tree.ToSignal(tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

        await Wait(FramesToSettle);
        foreach (var (hour, named) in new[] { ("14:00", "day"), ("17:05", "dusk") })
        {
            view.ShowTime(hour);
            foreach (var pose in Enum.GetValues<HoldPose>())
            {
                view.Hold(pose, atOnce: true);
                foreach (var (name, round, up, distance) in Views)
                {
                    view.Camera.AsPlayer();
                    if (!double.IsNaN(up))
                    {
                        view.Camera.Look(round, up, distance);
                    }

                    await Wait(FramesToChange);
                    view.Save(Path.Combine(folder, $"{pose.ToString().ToLowerInvariant()}-{named}-{name}.png"));
                }
            }
        }

        view.Camera.AsPlayer();
        view.ShowTime("14:00");
        view.Walk(true);
        foreach (var pose in Enum.GetValues<HoldPose>())
        {
            view.Hold(pose, atOnce: true);
            await WaitSeconds(WalkSeconds);
            view.Save(Path.Combine(folder, $"{pose.ToString().ToLowerInvariant()}-walk-player.png"));
            view.Camera.Look(110, 8, 2.6);
            await Wait(3);
            view.Save(Path.Combine(folder, $"{pose.ToString().ToLowerInvariant()}-walk-side.png"));
            Print("walking", pose, view);
            view.Camera.AsPlayer();
        }

        view.Walk(false);
        await WaitSeconds(1);
        foreach (var (name, recipe) in Recipes())
        {
            view.ShowCarbine(recipe);
            foreach (var pose in Enum.GetValues<HoldPose>())
            {
                view.Hold(pose, atOnce: true);
                await Wait(2);
                Print(name, pose, view);
            }
        }
    }

    /// <summary>Prints how long a frame takes by day and at dusk, standing and walking, as a player sees it and close.</summary>
    public static async Task Measure(HandsView view)
    {
        var tree = view.GetTree();
        foreach (var (what, hour, walks, distance) in new[]
                 {
                     ("day, standing", "14:00", false, double.NaN), ("day, walking", "14:00", true, double.NaN),
                     ("dusk, standing", "17:05", false, double.NaN), ("day, close", "14:00", false, 0.55),
                 })
        {
            view.Camera.AsPlayer();
            if (!double.IsNaN(distance))
            {
                view.Camera.Look(-75, 5, distance);
            }

            view.ShowTime(hour);
            view.Walk(walks);
            await tree.ToSignal(tree.CreateTimer(MeasureSeconds), SceneTreeTimer.SignalName.Timeout);
            GD.Print(string.Create(
                CultureInfo.InvariantCulture, $"hands: frame {view.PictureSize.X} x {view.PictureSize.Y}, {what}: {view.FrameMilliseconds.Average:F1} ms, the shortest {view.FrameMilliseconds.Shortest:F1} ms"));
        }
    }

    private static void Print(string what, HoldPose pose, HandsView view)
    {
        var (right, left, eye, settled, tilt) = view.Hands.Held;
        static string Hand(HandHold h) => string.Create(
            CultureInfo.InvariantCulture, $"{h.FromPointMm:F0} mm from its point, arm {h.ArmUsed:P0}, wrist {h.WristDegrees:F0} degrees");
        var sight = pose == HoldPose.Aiming ? string.Create(CultureInfo.InvariantCulture, $"; eye {eye:F0} mm from the sight's line, the carbine moved {settled:F0} mm for it, head {tilt:F0} degrees over") : "";
        if (pose == HoldPose.AtRest && view.Hands.Hold is { } hold)
        {
            var (atGrip, atGuard) = hold.Fit();
            foreach (var (hand, fits) in new[] { ("right", atGrip), ("left", atGuard) })
            {
                GD.Print($"hands: {what} {hand} fingers, bent and from the form: {string.Join("; ", fits.Select(One))}");
            }
        }

        static string One(FingerFit f) => string.Create(
            CultureInfo.InvariantCulture,
            $"{f.Name} {string.Join('/', f.Bends.Select(b => $"{b:F0}"))} degrees {string.Join('/', f.FromForm.Select(m => $"{m:F0}"))} mm");
        GD.Print($"hands: {what} {pose}: right {Hand(right)}; left {Hand(left)}{sight}");
    }

    /// <summary>The middle of every slider, and the ends that a hold feels: the shortest and the longest of each measure, and all at once.</summary>
    private static IEnumerable<(string Name, CarbineRecipe Recipe)> Recipes()
    {
        var middle = CarbineBench.Middle();
        yield return ("middle", middle);
        var (shortest, longest) = (middle, middle);
        foreach (var slider in CarbineBench.Sliders)
        {
            shortest = CarbineBench.With(shortest, slider.Key, slider.Min);
            longest = CarbineBench.With(longest, slider.Key, slider.Max);
            yield return ($"{slider.Key}-least", CarbineBench.With(middle, slider.Key, slider.Min));
            yield return ($"{slider.Key}-most", CarbineBench.With(middle, slider.Key, slider.Max));
        }

        yield return ("all-least", shortest);
        yield return ("all-most", longest);
    }
}
