using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Gametest.Client.Gui;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The highland's first seconds, behind a plain screen (<see cref="StartScreen"/>). The first time that a machine draws a thing its driver must turn the shaders into its own language, which takes seconds for each of the large
/// ones and minutes for all of them one after another; the picture stands still if it is not done when the thing is to be drawn. The engine does it beside the frames for what is in the scene and is not drawn yet. So all of the
/// highland is put there with a camera that sees nothing of it; when the processor has come to rest it is drawn, a part at a time; and when the frames go as they should the screen is taken away.
/// <para>
/// The shaders' own text comes before that, all that there is of it: who asks for a thing whose shader is not read through must wait for it, and behind everything else that is under way.
/// </para>
/// </summary>
internal sealed partial class LandStart : Node
{
    // Behind the screen there is no need for more, and what the engine's own turning takes would else be taken for work.
    private const int FramesASecond = 60;

    // The processor is at rest when all of the program takes less than so much of one of its cores, so many times in a row.
    private const double RestsUnder = 0.5;
    private const double AskedEverySeconds = 0.15;
    private const int RestsAsked = 3;

    // Nobody is held behind the screen for longer than this, whatever is not done; and nobody waits so long for a cluster that does not answer.
    private const double MostSeconds = 150;
    private const double AnswerSeconds = 20;
    private const double MostToReadSeconds = 40;

    // Where the shaders are; and those that only the benches draw with. One that is not known here is read, and costs some time at the most.
    private const string Materials = "res://materials/";
    private static readonly string[] OfTheBenches = ["bench_ground", "surface", "worn_wood", "highland_cliff", "highland_grass", "highland_gravel", "highland_ground", "highland_rock", "highland_water"];

    // What the last start on this machine had made ready when it was over.
    private const string Kept = "user://start.cfg";
    private const string Section = "ready";
    private const string Key = "all";

    // So many frames in a row must have gone without a stop.
    private const int FramesInARow = 6;
    private const double StopMs = 400;

    private readonly LandView land = null!;
    private readonly Camera3D camera = null!;
    private readonly DirectionalLight3D sun = null!;
    private readonly StartScreen screen = new();
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly Stopwatch frame = Stopwatch.StartNew();
    private readonly int framesBefore = Engine.MaxFps;
    private readonly uint seenBefore;
    private readonly TaskCompletionSource read = new();
    private readonly Queue<string> toRead = new();
    private readonly List<Shader> shaders = [];
    private readonly List<ShaderMaterial> materials = [];
    private Step step = Step.Reads;
    private double stepAt;
    private double askedAt;
    private TimeSpan used;
    private int inARow;
    private string all = "";
    private bool isKnown;

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public LandStart()
    {
    }

    /// <summary>Before the first frame of the match.</summary>
    /// <param name="land">The highland that is to come.</param>
    /// <param name="camera">The camera that is to see it.</param>
    /// <param name="sun">The sun, whose shadows are drawn also of what the camera does not see.</param>
    public LandStart(LandView land, Camera3D camera, DirectionalLight3D sun)
    {
        (Name, this.land, this.camera, this.sun, seenBefore) = ("Start", land, camera, sun, camera.CullMask);
        land.IsCovered = true;
        AddChild(screen);
    }

    /// <summary>Done when what is to be drawn can be made: before that it would only be waited for.</summary>
    public Task IsRead => read.Task;

    private enum Step
    {
        Reads,
        Works,
        Compiles,
        Draws,
        Lights,
        Settles,
        Over,
    }

    public override void _Ready()
    {
        // Not even the look before: that would be so much more to make ready, for nobody.
        GetViewport().Disable3D = true;
        camera.CullMask = 0;
        sun.Visible = false;
        Engine.MaxFps = FramesASecond;
        // What is made ready takes every core there is, and the picture is to go on moving meanwhile.
        Thread.CurrentThread.Priority = ThreadPriority.AboveNormal;
        LightSettings.WillHave(LandQuality.Of(land.Look).Air.Edges);
        foreach (var file in ResourceLoader.ListDirectory(Materials).Where(f => f.EndsWith(".gdshader", StringComparison.Ordinal) && !OfTheBenches.Contains(Path.GetFileNameWithoutExtension(f))).Order(StringComparer.Ordinal))
        {
            toRead.Enqueue(Materials + file);
        }
    }

    public override void _ExitTree() => GiveUp();

    /// <summary>The screen goes now, whatever there is behind it: something else is to be read.</summary>
    public void GiveUp()
    {
        if (step == Step.Over)
        {
            return;
        }

        step = Step.Over;
        read.TrySetResult();
        land.Uncover();
        GetViewport().Disable3D = false;
        camera.CullMask = seenBefore;
        sun.Visible = true;
        Engine.MaxFps = framesBefore;
        Thread.CurrentThread.Priority = ThreadPriority.Normal;
        screen.Go();
    }

    public override void _Process(double delta)
    {
        if (step == Step.Over)
        {
            return;
        }

        var (now, took) = (clock.Elapsed.TotalSeconds, frame.Elapsed.TotalMilliseconds);
        frame.Restart();
        if (now > MostSeconds || (now > AnswerSeconds && !land.IsMet && step <= Step.Works) || land.Look == Rules.LandLook.Old)
        {
            GD.Print("match: the highland is not waited for any longer");
            GiveUp();
            return;
        }

        switch (step)
        {
            case Step.Reads:
                screen.Tell(0.1 * (1 - Math.Exp(-now / 5)));
                Read(now);
                break;
            case Step.Works:
                if (land.IsShown)
                {
                    GetViewport().Disable3D = false;
                }

                screen.Tell(land.IsReady ? 0.35 : land.IsShown ? 0.25 : 0.12);
                if (isKnown || Rests(now))
                {
                    // The highland comes in parts, each when what the last one brought is done: together they would be one long stop. Where all of it has been made ready before there is nothing to wait for.
                    land.GoOn();
                    inARow = 0;
                }

                if (land.IsShown && land.IsReady && land.IsPeopled)
                {
                    Begin(Step.Compiles, now);
                    (askedAt, used) = (now, System.Environment.CpuUsage.TotalTime);
                }

                break;
            case Step.Compiles:
                screen.Tell(0.35 + (0.5 * (1 - Math.Exp(-(now - stepAt) / 15))));
                if (Rests(now))
                {
                    camera.CullMask = seenBefore;
                    Begin(Step.Draws, now);
                }

                break;
            case Step.Draws:
                if (InARow(took, 2))
                {
                    sun.Visible = true;
                    Begin(Step.Lights, now);
                }

                screen.Tell(0.9);
                break;
            case Step.Lights:
                if (InARow(took, 2))
                {
                    Engine.MaxFps = framesBefore;
                    Begin(Step.Settles, now);
                }

                screen.Tell(0.95);
                break;
            default:
                screen.Tell(1);
                if (InARow(took, FramesInARow))
                {
                    Keep();
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: the highland is seen after {now:0.0} s"));
                    GiveUp();
                }

                break;
        }
    }

    /// <summary>One more in each frame, which begins to work it through beside the frames; and when that is done for all of them the rest may come.</summary>
    private void Read(double now)
    {
        if (toRead.TryDequeue(out var path))
        {
            if (GD.Load<Shader>(path) is { } shader)
            {
                shaders.Add(shader);
                // To ask for this is to have it sent to the renderer.
                _ = shader.GetRid();
            }

            if (toRead.Count == 0)
            {
                // The ground's own text is put together of several.
                _ = land.Dress.GetRid();
                all = All();
                using var file = new ConfigFile();
                isKnown = file.Load(Kept) == Error.Ok && file.GetValue(Section, Key, "").AsString() == all;
            }

            (askedAt, used) = (now, System.Environment.CpuUsage.TotalTime);
            return;
        }

        if (isKnown || Rests(now) || now > MostToReadSeconds)
        {
            // The first material of each makes what was worked through the renderer's own, and has it kept on disk: Terrain3D has the ground's text over again, and then finds it there.
            materials.AddRange(shaders.Append(land.Dress).Select(s => new ShaderMaterial { Shader = s }));
            materials.ForEach(m => _ = m.GetRid());
            read.SetResult();
            Begin(Step.Works, now);
        }
    }

    /// <summary>All that the shaders say and who draws with them, as one short word: when it is the same as the last time, what the driver made of them then is still what it needs.</summary>
    private string All()
    {
        var parts = ResourceLoader.ListDirectory(Materials).Where(f => f.EndsWith(".gdshaderinc", StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(f => GD.Load<ShaderInclude>(Materials + f).Code);
        var text = string.Join('\n', shaders.Append(land.Dress).Select(s => s.Code).Concat(parts).Append(RenderingServer.GetVideoAdapterName()).Append(RenderingServer.GetVideoAdapterApiVersion()).Append($"{land.Look}"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    private void Keep()
    {
        using var file = new ConfigFile();
        file.SetValue(Section, Key, all);
        if (!isKnown && file.Save(Kept) != Error.Ok)
        {
            GD.Print($"match: what was made ready could not be noted in {Kept}");
        }
    }

    private void Begin(Step next, double now)
    {
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: behind the screen {step} took {now - stepAt:0.0} s"));
        (step, stepAt, inARow) = (next, now, -1);
    }

    /// <summary>Whether so many frames have now gone without a stop, the one that something was changed in not counted.</summary>
    private bool InARow(double tookMs, int many)
    {
        inARow = inARow < 0 || tookMs < StopMs ? inARow + 1 : 0;
        return inARow > many;
    }

    /// <summary>Whether nothing more is made ready beside the frames. The engine does not say how much it has left; what it takes of the processor does.</summary>
    private bool Rests(double now)
    {
        if (now - askedAt < AskedEverySeconds)
        {
            return false;
        }

        var total = System.Environment.CpuUsage.TotalTime;
        var share = (total - used).TotalSeconds / (now - askedAt);
        (askedAt, used) = (now, total);
        inARow = share < RestsUnder ? Math.Max(inARow, 0) + 1 : 0;
        return inARow >= RestsAsked;
    }
}
