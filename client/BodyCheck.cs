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
/// </summary>
public partial class BodyCheck : Node
{
    private const string Option = "--body-check";

    /// <summary>
    /// The speeds the bodies are moved at, in metres per second: a walk, the match's walk speed, and its run speed.
    /// </summary>
    private static readonly double[] Speeds = [2, 5, 8];

    /// <summary>How much longer the second body's thighs and calves are.</summary>
    private const float LongLegs = 1.2f;

    private const double StepSeconds = 1.0 / 240;

    // Longer than the cross-fade from standing (PlaceholderBody.FadeSeconds), so only the picked clip is measured.
    private const double WarmUpSeconds = 0.5;

    // Three loops of the clip measured: at least two full steps of each foot, whatever the phase it starts in.
    private const int Loops = 3;

    private static readonly string[] Sides = ["Left", "Right"];

    /// <summary>Whether the command line asks for the check.</summary>
    public static bool Asked(IReadOnlyList<string> args) => args.Contains(Option);

    public override void _Ready()
    {
        var library = GD.Load<AnimationLibrary>(PlaceholderBody.LibraryPath);
        var holds = true;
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

    /// <summary>Moves the body along -z (its front) at <paramref name="speed"/>; each foot's samples after the warm-up.</summary>
    private static List<FootSample>[] Walk(PlaceholderBody body, Skeleton3D skeleton, double speed, AnimationLibrary library)
    {
        var warmUp = (int)Math.Ceiling(WarmUpSeconds / StepSeconds);
        var feet = Sides.Select(s => (Foot: skeleton.FindBone($"{s}Foot"), Toes: skeleton.FindBone($"{s}Toes"))).ToArray();
        var samples = Sides.Select(_ => new List<FootSample>()).ToArray();
        var steps = int.MaxValue;
        for (var step = 1; step <= steps; step++)
        {
            body.AdvanceByHand(StepSeconds);
            body.Position = new Vector3(0, 0, (float)(-speed * step * StepSeconds));
            if (step == 1)
            {
                var loopSeconds = library.GetAnimation(body.Playing.Clip).Length / body.Playing.PlayRate;
                steps = warmUp + (int)Math.Ceiling(Loops * loopSeconds / StepSeconds);
            }

            if (step <= warmUp)
            {
                continue;
            }

            var world = skeleton.GlobalTransform;
            for (var i = 0; i < feet.Length; i++)
            {
                var ankle = world * skeleton.GetBoneGlobalPose(feet[i].Foot).Origin;
                var toes = world * skeleton.GetBoneGlobalPose(feet[i].Toes).Origin;
                samples[i].Add(new FootSample(ankle.X, ankle.Z, ankle.Y, toes.Y));
            }
        }

        return samples;
    }
}
