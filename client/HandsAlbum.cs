using System.Globalization;
using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// A round through the view of the carbine in hands that nobody has to sit at. <see cref="Draw"/> saves a picture of each
/// pose, by day and at dusk, from the player's place, over the shoulder, from in front and beside, and close on both hands, and of each of the
/// library's examples. <see cref="Check"/> prints how well the carbine is held, also with the recipes at the ends of the
/// sliders, one line for each pose and one for each hand's fingers: <c>hands: &lt;what&gt; &lt;pose&gt;: right &lt;n&gt; mm from its point, ...</c>; and for each pose where the elbows are,
/// and how far that is from where the library has them (<see cref="WeaponHandling.Arms"/>), which is what a feed and a grip are kept clear of.
/// <see cref="Measure"/> prints how long a frame takes.
/// </summary>
internal static class HandsAlbum
{
    /// <summary>Frames to draw before a picture is taken: the sky's light is worked out over the first few, and the ground comes.</summary>
    public const int FramesToSettle = 40;

    // Between two pictures, in the same place; and before the figures are read off a pose.
    private const int FramesToChange = 6;
    private const int FramesToStand = 2;

    private const double MeasureSeconds = 3.5;
    private const double WalkSeconds = 2.3;

    // From where: the player's place and over the shoulder, or degrees round from behind the figure, degrees up and metres.
    private static readonly (string Name, Action<HandsCamera> Look)[] Views =
    [
        ("player", c => c.AsPlayer()),
        ("shoulder", c => c.Shoulder()),
        ("front", c => c.Front()),
        ("right", c => c.Look(-90, 8, 1.9)),
        ("left", c => c.Look(85, 8, 1.9)),
        ("right-hand", c => c.Look(-75, 5, 0.55)),
        ("left-hand", c => c.Look(105, -5, 0.6)),
    ];

    // The examples are shown so in one pose each.
    private static readonly string[] ExampleViews = ["front", "right", "right-hand", "left-hand"];

    /// <summary>Draws the pictures.</summary>
    public static async Task Draw(HandsView view, string folder)
    {
        Directory.CreateDirectory(folder);
        async Task Save(string name)
        {
            await Wait(view, FramesToChange);
            view.Save(Path.Combine(folder, name + ".png"));
        }

        await Wait(view, FramesToSettle);
        foreach (var (hour, named) in new[] { (HandsView.Day, "day"), (HandsView.Dusk, "dusk") })
        {
            view.ShowTime(hour);
            foreach (var pose in Enum.GetValues<HoldPose>())
            {
                view.Hold(pose, atOnce: true);
                foreach (var (name, look) in Views)
                {
                    look(view.Camera);
                    await Save($"{Word(pose)}-{named}-{name}");
                }
            }
        }

        view.ShowTime(HandsView.Day);
        foreach (var example in CarbineLibrary.Examples)
        {
            view.Use(CarbineMix.Of(example));
            await view.Settled;
            foreach (var pose in Enum.GetValues<HoldPose>())
            {
                view.Hold(pose, atOnce: true);
                foreach (var (name, look) in Views.Where(v => ExampleViews.Contains(v.Name)))
                {
                    look(view.Camera);
                    await Save($"example-{example.Name}-{Word(pose)}-{name}");
                }
            }
        }

        // Last, for it turns the figure from the sun.
        view.Walk(true);
        foreach (var pose in Enum.GetValues<HoldPose>())
        {
            view.Hold(pose, atOnce: true);
            view.Camera.Look(110, 8, 2.6);
            await WaitSeconds(view, WalkSeconds);
            await Save($"{Word(pose)}-walk");
        }
    }

    /// <summary>Prints how the figure holds the examples, and the shown weapon and the others in the recipes at the sliders' ends.</summary>
    public static async Task Check(HandsView view)
    {
        view.Hands.Watched = true;
        var mix = view.Left.Mix;
        await Wait(view, FramesToSettle);
        async Task All(string what)
        {
            PrintFingers(what, view.Hands.Hold!);
            foreach (var (pose, way) in Enum.GetValues<HoldPose>().SelectMany(p => Enumerable.Range(0, p == HoldPose.AtRest ? view.Hands.Hold!.Ways : 1).Select(w => (p, w))))
            {
                view.Hands.Way = way;
                view.Hold(pose, atOnce: true);
                await Wait(view, FramesToStand);
                var named = way > 0 ? string.Create(CultureInfo.InvariantCulture, $"{what}, let down in another way {way}") : what;
                Print(named, pose, view.Hands.Held);
                PrintElbows(named, pose, view.Hands.Held, view.Hands.Hold!.Arms[(int)pose]);
            }

            view.Hands.Way = 0;
        }

        foreach (var example in CarbineLibrary.Examples)
        {
            view.Use(CarbineMix.Of(example));
            await view.Settled;
            await All(example.Name);
        }

        // The shown weapon, and then every other one that there is, each in its own shortest and longest.
        foreach (var weapon in CarbineLibrary.Frames.Where(f => f != mix.Frame).Select(CarbineMix.FirstOf).Prepend(mix))
        {
            view.Use(weapon);
            await view.Settled;
            foreach (var (name, recipe) in Recipes())
            {
                var what = weapon == mix ? name : $"{weapon.Frame.Name}, {name}";
                view.ShowCarbine(recipe);
                try
                {
                    await view.Settled;
                }
                catch (CannotBeMadeException e)
                {
                    GD.Print($"hands: {what}: cannot be made: {e.Message}");
                    continue;
                }

                await All(what);
            }

            view.ShowCarbine(CarbineBench.Middle());
        }
    }

    /// <summary>Prints how long a frame takes by day and at dusk, standing and walking, as a player sees it and close.</summary>
    public static async Task Measure(HandsView view)
    {
        foreach (var (what, hour, walks, look) in new (string, string, bool, Action<HandsCamera>)[]
                 {
                     ("day, standing", HandsView.Day, false, c => c.AsPlayer()), ("day, walking", HandsView.Day, true, c => c.AsPlayer()),
                     ("dusk, standing", HandsView.Dusk, false, c => c.AsPlayer()), ("over the shoulder", HandsView.Day, false, c => c.Shoulder()),
                     ("day, two metres off", HandsView.Day, false, c => c.Look(150, 8, 2.1)), ("day, close", HandsView.Day, false, c => c.Look(-75, 5, 0.55)),
                 })
        {
            look(view.Camera);
            view.ShowTime(hour);
            view.Walk(walks);
            await WaitSeconds(view, MeasureSeconds);
            GD.Print(string.Create(
                CultureInfo.InvariantCulture, $"hands: frame {view.PictureSize.X} x {view.PictureSize.Y}, {what}: {view.FrameMilliseconds.Average:F1} ms, the shortest {view.FrameMilliseconds.Shortest:F1} ms"));
        }
    }

    private static string Word(HoldPose pose) => pose.ToString().ToLowerInvariant();

    private static async Task Wait(HandsView view, int frames)
    {
        var tree = view.GetTree();
        for (var i = 0; i < frames; i++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    private static async Task WaitSeconds(HandsView view, double seconds) =>
        await view.ToSignal(view.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private static void Print(string what, HoldPose pose, WeaponHeld held)
    {
        static string Hand(HandHold h) => string.Create(
            CultureInfo.InvariantCulture, $"{h.FromPointMm:F0} mm from its point, arm {h.ArmUsed:P0}, wrist {h.WristDegrees:F0} degrees");
        var sight = pose == HoldPose.Aiming
            ? string.Create(
                CultureInfo.InvariantCulture,
                $"; eye {held.EyeMm:F0} mm from the sight's line, the carbine moved {held.SettledMm:F0} mm for it, head {held.HeadDegrees:F0} degrees over; the eye {held.BehindSightMm:F0} mm behind the sight")
            : "";
        GD.Print($"hands: {what} {pose}: right {Hand(held.Right)}; left {Hand(held.Left)}{sight}");
    }

    private static void PrintElbows(string what, HoldPose pose, WeaponHeld held, ArmPose known)
    {
        static string One(System.Numerics.Vector3 elbow, System.Numerics.Vector3 known) => string.Create(
            CultureInfo.InvariantCulture, $"({elbow.X:F0}, {elbow.Y:F0}, {elbow.Z:F0}), {System.Numerics.Vector3.Distance(elbow, known):F0} mm from the library's");
        GD.Print($"hands: {what} {pose}: elbows from the points: left {One(held.Left.ElbowMm, known.Usual.LeftElbow)}; right {One(held.Right.ElbowMm, known.Usual.RightElbow)}; its shoulder {One(held.Right.ShoulderMm, known.Usual.RightShoulder)}");
    }

    private static void PrintFingers(string what, CarbineHold hold)
    {
        static string One(FingerFit f) => string.Create(
            CultureInfo.InvariantCulture,
            $"{f.Name} {string.Join('/', f.Bends.Select(b => $"{b:F0}"))} degrees {string.Join('/', f.FromForm.Select(m => $"{m:F0}"))} mm");
        var (right, left) = hold.Fit();
        GD.Print($"hands: {what} right fingers, bent and from the form: {string.Join("; ", right.Select(One))}");
        GD.Print($"hands: {what} left fingers, bent and from the form: {string.Join("; ", left.Select(One))}");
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
