using System.Globalization;
using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The start option <c>--body-check</c>: the movements, bound to Godot's humanoid profile, hold on a body with longer
/// legs. It builds the placeholder body (<see cref="PlaceholderBody"/>, its own tree and cross-fade) twice, at rest
/// proportions and with the thighs and calves 1.2 times as long (the bones' rest lengths, not the node's scale), and
/// moves each on flat ground at 2 m/s, at 5 m/s (the match's walk speed) and at 8 m/s (its run speed), the body picking
/// its clip and rate through <see cref="Gait.Pick"/> with its leg-length ratio. It measures how far each foot slides while planted
/// (<see cref="FootDrift"/>) and prints <c>body-check: &lt;body&gt;@&lt;speed&gt; &lt;foot&gt; drift &lt;cm&gt; cm</c>
/// per foot, then <c>body-check: ok</c> and quits with 0 if every drift is under 3 cm, or quits with 1.
/// <para>
/// The body is moved along at the speed it is shown at, so a foot the movement plants stays put in world space. The
/// movement is stepped by hand, so the check needs no frames and runs headless. No IK: the check is about the binding,
/// the pick and the leg-length ratio, not about the ground.
/// </para>
/// <para>
/// <c>--body-check=woman</c> or <c>=man</c> checks one of the bench's two people in their stead; and it checks their stroll, from the
/// slowest to the fastest it is asked for, and prints at which natural speeds the feet stand stillest in the stroll, the jog and the run (<see cref="Gait.StrollSpeed"/>). It says how often its feet come down and how
/// long both are in the air (<see cref="Footfalls"/>), and it goes every way round the clock while it faces one, as the legs are turned then (<see cref="LegsTurned"/>).
/// Today's figure (<c>=today</c>) has neither those movements nor turned legs, and is checked straight ahead alone.
/// </para>
/// </summary>
public partial class BodyCheck : Node
{
    private const string Option = "--body-check";

    /// <summary>
    /// The speeds the bodies are moved at, in metres per second: a walk, the match's walk speed, and its run speed.
    /// </summary>
    private static readonly double[] Speeds = [2, 5, 8];

    /// <summary>The stroll with nothing carried, under the load that slows one the most, and at the ends of what the step is asked for.</summary>
    private static readonly double[] Strolls = [1.7, 1.44, 0.8, 2.4];

    /// <summary>The ways round the clock, in degrees to the right of where the body faces, and the speeds a player goes them at: the creep, the stroll, the jog and the run.</summary>
    private static readonly double[] Ways = [0, 45, 90, 135, 180, -135, -90, -45];
    private static readonly (double Speed, bool Strolls)[] Paces = [(1.5, false), (1.7, true), (5, false), (8, false)];

    /// <summary>How much longer the second body's thighs and calves are.</summary>
    private const float LongLegs = 1.2f;

    private const double StepSeconds = 1.0 / 240;

    // Longer than the cross-fade from standing (PlaceholderBody.FadeSeconds), so only the picked clip is measured.
    private const double WarmUpSeconds = 0.5;

    // Three loops of the clip measured: at least two full steps of each foot, whatever the phase it starts in.
    private const int Loops = 3;

    private static readonly string[] Sides = ["Left", "Right"];
    private static readonly string[] LowerBones = ["LowerLeg", "Foot", "Toes"];

    /// <summary>Whether the command line asks for the check.</summary>
    public static bool Asked(IReadOnlyList<string> args) => args.Any(a => a == Option || a.StartsWith(Option + "=", StringComparison.Ordinal));

    public override void _Ready()
    {
        var library = GD.Load<AnimationLibrary>(PlaceholderBody.LibraryPath);
        var holds = true;
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(Option + "=", StringComparison.Ordinal)) is { } asked)
        {
            End(CheckPerson(Figure.Of(asked[(Option.Length + 1)..]), library));
            return;
        }

        foreach (var speed in Speeds)
        {
            double? restLeg = null;
            foreach (var (name, scale) in new[] { ("rest", 1f), ("legs-1.2", LongLegs) })
            {
                var body = new PlaceholderBody { Name = name };
                AddChild(body);
                var skeleton = body.Skeleton!;
                var leg = LegLength(skeleton);
                restLeg ??= leg;
                if (!Mathf.IsEqualApprox(scale, 1f))
                {
                    Lengthen(skeleton, scale);
                    // The longer legs carry the hips higher: the hips' animated position is scaled by the motion scale,
                    // which Godot's import sets to the hips' height, so it grows by what the legs grew.
                    var longer = LegLength(skeleton);
                    skeleton.MotionScale += (float)(longer - leg);
                    leg = longer;
                }

                body.LegLengthRatio = leg / restLeg.Value;
                body.ShownSpeed = speed;
                var label = string.Create(CultureInfo.InvariantCulture, $"{name}@{speed:0.#}m/s");
                var samples = Walk(body, skeleton, speed, library);
                GD.Print(string.Create(
                    CultureInfo.InvariantCulture,
                    $"body-check: {label} plays {body.Playing.Clip} at rate {body.Playing.PlayRate:0.000}"));
                for (var i = 0; i < Sides.Length; i++)
                {
                    var drift = FootDrift.Measure(samples[i]);
                    holds &= drift.Holds;
                    GD.Print(string.Create(
                        CultureInfo.InvariantCulture,
                        $"body-check: {label} {Sides[i].ToLowerInvariant()} drift {drift.Metres * 100:0.00} cm"));
                }

                body.QueueFree();
            }
        }

        End(holds);
    }

    /// <summary>
    /// One of the bench's people at the three speeds, and every way round the clock. A sprinting foot lands on its toes and is flat for a moment
    /// only, so it is also said how far the toes slide while they are low: see <see cref="Gait"/>.
    /// </summary>
    private bool CheckPerson(Figure who, AnimationLibrary library)
    {
        (double Flat, double Toes) Worst(double speed, bool tells, double faster = 1)
        {
            var body = new PlaceholderBody { Name = who.Word, Who = who, Strolls = Strolls.Contains(speed) };
            AddChild(body);
            body.ShownSpeed = speed;
            List<FootSample>[] onToes = [[], []];
            var hips = new List<double>();
            var walked = Walk(body, body.Skeleton!, speed * faster, library, onToes, hips);
            var flat = walked.Select(FootDrift.Measure).ToArray();
            var toes = onToes.Select(FootDrift.Measure).ToArray();
            if (tells)
            {
                GD.Print(string.Create(
                    CultureInfo.InvariantCulture,
                    $"body-check: {who.Word}@{speed:0.#}m/s plays {body.Playing.Clip} at rate {body.Playing.PlayRate:0.000}: left drift {flat[0].Metres * 100:0.00} cm, right drift {flat[1].Metres * 100:0.00} cm; the toes' {toes[0].Metres * 100:0.00} and {toes[1].Metres * 100:0.00} cm"));
                var falls = Footfalls.Of(walked[0], walked[1], hips, StepSeconds, speed);
                GD.Print(string.Create(
                    CultureInfo.InvariantCulture,
                    $"body-check: {who.Word}@{speed:0.#}m/s takes {falls.StepsAMinute:0} steps a minute of {falls.StepMetres:0.00} m, {falls.AirSeconds:0.000} s in the air between two; the hips go {falls.HipsMetres * 100:0.0} cm up and down"));
            }

            body.Free();
            return (flat.All(d => d.Spans >= 2) ? flat.Max(d => d.Metres) : double.PositiveInfinity, toes.Max(d => d.Metres));
        }

        var held = Speeds.Concat(Strolls).Select(speed => Worst(speed, tells: true)).ToList().TrueForAll(w => w.Flat < FootDrift.MaxMetres);
        if (who.IsPerson)
        {
            held &= RoundTheClock(who, library);
        }

        foreach (var (clip, speed, known) in who.IsPerson ? new[] { (Gait.Trot, Speeds[1], Gait.TrotSpeed), (Gait.Run, Speeds[2], Gait.RunSpeed) } : [])
        {
            var (at, slid) = Enumerable.Range(-120, 241).Select(i => 1 + (i / 1000.0)).Select(f => (f * known, Worst(speed, tells: false, f).Toes)).MinBy(s => s.Toes);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"body-check: {who.Word}'s toes stand stillest in the {clip} where it goes {at:0.000} m/s by itself: {slid * 100:0.00} cm"));
        }

        var (natural, least) = Enumerable.Range(-60, 121).Select(i => 1 + (i / 1000.0)).Select(f => (Natural: f * Gait.StrollSpeed, Worst(Strolls[0], tells: false, f).Flat)).MinBy(s => s.Flat);
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"body-check: {who.Word}'s feet stand stillest in the stroll where it goes {natural:0.000} m/s by itself: {least * 100:0.00} cm"));
        return held;
    }

    /// <summary>One of the two people goes every way while it faces one: how far a planted foot slides at the most, and how near each other the shins and the feet come.</summary>
    private bool RoundTheClock(Figure who, AnimationLibrary library)
    {
        var holds = true;
        foreach (var (speed, strolls) in Paces)
        {
            foreach (var (way, isShouldered) in Ways.Select(w => (w, false)).Append((-90, true)))
            {
                var body = new PlaceholderBody { Name = who.Word, Who = who };
                AddChild(body);
                body.Go(new Going(speed, strolls, way, isShouldered));
                var gaps = new List<double>();
                var feet = Walk(body, body.Skeleton!, speed, library, gaps: gaps).Select(FootDrift.Measure).ToArray();
                holds &= feet.All(d => d.Holds);
                GD.Print(string.Create(
                    CultureInfo.InvariantCulture,
                    $"body-check: {who.Word}@{speed:0.#}m/s going {way:0} degrees to the right{(isShouldered ? " with the butt in the shoulder" : "")} plays {body.Playing.Clip} at rate {body.Playing.PlayRate:0.000}: the worse foot drifts {feet.Max(d => d.Metres) * 100:0.00} cm, planted {feet.Min(d => d.Spans)} times or more, the legs come {gaps.Min() * 100:0.0} cm near each other"));
                body.Free();
            }
        }

        return holds;
    }

    /// <summary>How long the movement is that the body plays, in seconds.</summary>
    private static double LengthOf(string clip, AnimationLibrary library) =>
        (clip is Gait.Stroll or Gait.Trot or Gait.Run ? GD.Load<AnimationLibrary>(PlaceholderBody.MovesPath) : library).GetAnimation(clip).Length;

    private void End(bool holds)
    {
        if (holds)
        {
            GD.Print("body-check: ok");
            GetTree().Quit();
            return;
        }

        GD.PrintErr(string.Create(
            CultureInfo.InvariantCulture,
            $"body-check: a foot slid {FootDrift.MaxMetres * 100:0} cm or more, or was not planted twice"));
        GetTree().Quit(1);
    }

    /// <summary>The distance from the hip to the ankle in the rest pose, in metres.</summary>
    private static double LegLength(Skeleton3D skeleton)
    {
        var hip = skeleton.GetBoneGlobalRest(skeleton.FindBone("LeftUpperLeg")).Origin;
        var ankle = skeleton.GetBoneGlobalRest(skeleton.FindBone("LeftFoot")).Origin;
        return hip.DistanceTo(ankle);
    }

    /// <summary>Makes both thighs and calves <paramref name="scale"/> times as long: the knee and the ankle move down the leg.</summary>
    private static void Lengthen(Skeleton3D skeleton, float scale)
    {
        foreach (var side in Sides)
        {
            foreach (var bone in new[] { $"{side}LowerLeg", $"{side}Foot" })
            {
                var index = skeleton.FindBone(bone);
                var rest = skeleton.GetBoneRest(index);
                rest.Origin *= scale;
                skeleton.SetBoneRest(index, rest);
                // No movement moves these bones, so their pose keeps the rest's position.
                skeleton.SetBonePosePosition(index, rest.Origin);
            }
        }
    }

    /// <summary>The smallest distance between the middles of the two lower legs and the feet.</summary>
    private static double Gap(Skeleton3D skeleton)
    {
        Vector3[] Leg(string side) => [.. LowerBones.Select(b => skeleton.GetBoneGlobalPose(skeleton.FindBone(side + b)).Origin)];
        var (left, right) = (Leg("Left"), Leg("Right"));
        var pairs =
            from i in Enumerable.Range(0, 2)
            from j in Enumerable.Range(0, 2)
            let near = Geometry3D.GetClosestPointsBetweenSegments(left[i], left[i + 1], right[j], right[j + 1])
            select (double)near[0].DistanceTo(near[1]);
        return pairs.Min();
    }

    /// <summary>Moves the body at <paramref name="speed"/> the way that it says it goes, its front along -z; each foot's samples after the warm-up.</summary>
    private static List<FootSample>[] Walk(PlaceholderBody body, Skeleton3D skeleton, double speed, AnimationLibrary library, List<FootSample>[]? onToes = null, List<double>? hips = null, List<double>? gaps = null)
    {
        var (sin, cos) = Math.SinCos(body.Way * Math.PI / 180);
        var middle = skeleton.FindBone("Hips");
        var warmUp = (int)Math.Ceiling(WarmUpSeconds / StepSeconds);
        var feet = Sides.Select(s => (Foot: skeleton.FindBone($"{s}Foot"), Toes: skeleton.FindBone($"{s}Toes"))).ToArray();
        var samples = Sides.Select(_ => new List<FootSample>()).ToArray();
        var steps = int.MaxValue;
        for (var step = 1; step <= steps; step++)
        {
            body.AdvanceByHand(StepSeconds);
            var gone = speed * step * StepSeconds;
            body.Position = new Vector3((float)(gone * sin), 0, (float)(-gone * cos));
            if (step == 1)
            {
                var loopSeconds = LengthOf(body.Playing.Clip, library) / Gait.Play(body.Playing.Clip, speed, body.LegLengthRatio).PlayRate;
                steps = warmUp + (int)Math.Ceiling(Loops * loopSeconds / StepSeconds);
            }

            if (step <= warmUp)
            {
                continue;
            }

            // No picture is drawn, and nobody else turns the bones.
            if (body.Turned is { Active: true } turned)
            {
                turned.Apply(skeleton);
            }

            hips?.Add(skeleton.GetBoneGlobalPose(middle).Origin.Y);
            gaps?.Add(Gap(skeleton));
            var world = skeleton.GlobalTransform;
            for (var i = 0; i < feet.Length; i++)
            {
                var ankle = world * skeleton.GetBoneGlobalPose(feet[i].Foot).Origin;
                var toes = world * skeleton.GetBoneGlobalPose(feet[i].Toes).Origin;
                samples[i].Add(new FootSample(ankle.X, ankle.Z, ankle.Y, toes.Y));
                onToes?[i].Add(new FootSample(toes.X, toes.Z, toes.Y, toes.Y));
            }
        }

        return samples;
    }
}
