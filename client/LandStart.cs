using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Gametest.Client.Gui;
using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The highland's first seconds, behind a plain screen (<see cref="StartScreen"/>). The first time that a machine draws a thing its driver must turn the shaders into its own language, which takes seconds for each of the large
/// ones and minutes for all of them one after another; the picture stands still if it is not done when the thing is to be drawn. The engine does it beside the frames for what is in the scene and is not drawn yet. So all of the
/// highland is put there with a camera that sees nothing of it; when the processor has come to rest it is drawn, a part at a time; and when the frames go as they should the screen is taken away.
/// <para>
/// A window that is minimised is drawn no frames, and none are counted: the screen then goes after <see cref="StartSteps.MostSeconds"/>, and the picture can stand still for some seconds when the window is taken up again.
/// </para>
/// <para>
/// The shaders' own text comes before that, all that there is of it: who asks for a thing whose shader is not read through must wait for it, and behind everything else that is under way.
/// </para>
/// </summary>
internal sealed partial class LandStart : Node
{
    // Behind the screen there is no need for more, and what the engine's own turning takes would else be taken for work.
    private const int FramesASecond = 60;

    // Where the shaders are; and those that only the benches draw with. One that is not known here is read, and costs some time at the most.
    private const string Materials = "res://materials/";
    private static readonly string[] OfTheBenches = ["bench_ground", "surface", "worn_wood", "highland_cliff", "highland_grass", "highland_gravel", "highland_ground", "highland_rock", "highland_water"];

    // What the last start on this machine noted (StartNote).
    private const string Kept = "user://start.cfg";
    private const string Section = "start";
    private const string Key = "note";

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
    private readonly StartSteps steps = new();
    private int drawn;
    private string all = "";
    private LandLook madeFor;
    private bool isOver;
    private bool isStruck;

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

    /// <summary>Whether the ground is to have the highland's surfaces from the first, when it is made now.</summary>
    public bool IsDressed => steps.IsDressed;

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

    /// <summary>Whether the screen is gone and the picture moves: what is written on it can be read from now on.</summary>
    public bool IsSeen => steps.IsSeen;

    /// <summary>Somebody has struck the player, or the player is down: the screen goes in this frame, and what is written of the hit is seen. Then what there is of the highland, and the rest comes while one looks.</summary>
    public void Strike() => isStruck = true;

    /// <summary>The screen goes now, whatever there is behind it: something else is to be read.</summary>
    public void GiveUp()
    {
        if (isOver)
        {
            return;
        }

        isOver = true;
        steps.Leave(clock.Elapsed.TotalSeconds);
        land.Uncover();
        GetViewport().Disable3D = false;
        camera.CullMask = seenBefore;
        sun.Visible = true;
        Engine.MaxFps = framesBefore;
        Thread.CurrentThread.Priority = ThreadPriority.Normal;
        if (land.Look == LandLook.Old)
        {
            // It was told what the highland is drawn with.
            LightSettings.GiveBack(GetViewport());
        }

        materials.Clear();
        shaders.Clear();
        screen.Go(fades: true);
        // Last, for whoever waits goes on at once, and is to find that nothing is covered any more.
        read.TrySetResult();
    }

    public override void _Process(double delta)
    {
        if (isOver)
        {
            _ = steps.Look(Seen());
            return;
        }

        if (all.Length == 0 && !isStruck)
        {
            Read();
        }

        if (land.Look == LandLook.Old && !isStruck)
        {
            GD.Print("match: the highland is not waited for any longer");
            GiveUp();
            return;
        }

        if (land.IsShown && !isStruck)
        {
            GetViewport().Disable3D = false;
        }

        var (seen, before) = (Seen(), steps.Step);
        var turn = steps.Look(seen);
        screen.Tell(steps.Share);
        if (steps.Step != before && turn != StartTurn.GivesUp)
        {
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: behind the screen {before} took {steps.StepSeconds:0.0} s{(steps.GaveUp.Contains(before) ? ", and was not waited for any longer" : "")}"));
        }

        Do(turn, seen.Seconds);
    }

    /// <summary>What a new driver, or a new version of the engine, makes anew though all else is the same.</summary>
    private static string Maker() => $"{RenderingServer.GetVideoAdapterName()} {RenderingServer.GetVideoAdapterApiVersion()} {RenderingServer.GetRenderingDevice()?.GetDevicePipelineCacheUuid()} {Engine.GetVersionInfo()["string"]}";

    private StartSeen Seen()
    {
        var (took, before) = (frame.Elapsed.TotalSeconds, drawn);
        frame.Restart();
        drawn = Engine.GetFramesDrawn();
        return new StartSeen(clock.Elapsed.TotalSeconds, took, drawn > before, System.Environment.CpuUsage.TotalTime.TotalSeconds, all.Length > 0, land.IsMet, land.Parts, land.IsReady, isStruck);
    }

    private void Do(StartTurn turn, double now)
    {
        switch (turn)
        {
            case StartTurn.Makes:
                // The first material of each makes what was worked through the renderer's own, and has it kept on disk: Terrain3D has the ground's text over again, and then finds it there.
                materials.AddRange(shaders.Append(land.Dress).Select(s => new ShaderMaterial { Shader = s }));
                materials.ForEach(m => _ = m.GetRid());
                read.TrySetResult();
                break;
            case StartTurn.NextPart:
                land.GoOn();
                break;
            case StartTurn.GivesBack:
                WorkMemory.GiveBack();
                break;
            case StartTurn.Draws:
                camera.CullMask = seenBefore;
                break;
            case StartTurn.Lights:
                sun.Visible = true;
                break;
            case StartTurn.Settles:
                Engine.MaxFps = framesBefore;
                break;
            case StartTurn.Ends:
                Keep();
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"match: the highland is seen after {now:0.0} s"));
                GiveUp();
                break;
            case StartTurn.ShowsHit:
                // The first time that the picture is drawn may take seconds, and until then the screen would be what is seen.
                GD.Print("match: the screen goes, for the player is struck");
                GetViewport().Disable3D = true;
                screen.Go(fades: false);
                break;
            case StartTurn.GivesUp:
                if (steps.GaveUp.Count > 0 && !isStruck)
                {
                    Keep();
                }

                GD.Print(isStruck ? "match: the hit is seen, and now the picture" : "match: the highland is not waited for any longer");
                GiveUp();
                break;
        }
    }

    /// <summary>One more in each frame, which begins to work it through beside the frames. If the ground's own cannot be read there is no highland, and one plays on in the look before.</summary>
    private void Read()
    {
        try
        {
            if (toRead.TryDequeue(out var path) && WornSurfaces.Held(path) is { } shader)
            {
                shaders.Add(shader);
                // To ask for this is to have it sent to the renderer.
                _ = shader.GetRid();
            }

            if (toRead.Count == 0)
            {
                // The ground's own text is put together of several.
                _ = land.Dress.GetRid();
                (all, madeFor) = (All(), land.Look);
                using var file = new ConfigFile();
                steps.Remember(file.Load(Kept) == Error.Ok ? StartNote.Read(file.GetValue(Section, Key, "").AsString()) : null, all);
            }
        }
        catch (Exception e)
        {
            GD.PrintErr($"match: the highland's shaders could not be read: {e.GetType().Name}: {e.Message}");
            land.Show(LandLook.Old);
        }
    }

    /// <summary>All that the shaders say and who draws with them, as one short word: when it is the same as the last time, what the driver made of them then is still what it needs.</summary>
    private string All()
    {
        var parts = ResourceLoader.ListDirectory(Materials).Where(f => f.EndsWith(".gdshaderinc", StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(f => LandSurface.TextOf(Materials + f));
        var text = string.Join('\n', shaders.Append(land.Dress).Select(s => s.Code).Concat(parts).Append(Maker()).Append($"{land.Look}"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    private void Keep()
    {
        if (land.Look != madeFor)
        {
            // Somebody chose another look behind the screen: what was read is not what was drawn.
            return;
        }

        using var file = new ConfigFile();
        file.SetValue(Section, Key, steps.Note(all).Text);
        if (file.Save(Kept) != Error.Ok)
        {
            GD.Print($"match: what was made ready could not be noted in {Kept}");
        }
    }
}
