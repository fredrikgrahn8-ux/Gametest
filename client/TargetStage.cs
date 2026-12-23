using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>
/// One view of detailed carbines: a world of its own, both lights and both looks, of which one of each is used at a time, a
/// perspective camera, and the node that is turned as if it were held in the hand. The scene is the caller's.
/// </summary>
internal sealed class TargetStage : IDisposable
{
    private const float NearMetres = 0.02f;
    private const float FarMetres = 10f;

    private readonly TargetScene scene;
    private readonly WorldEnvironment world;
    private readonly Godot.Environment sheetLook;
    private readonly DirectionalLight3D sheetLight;
    private readonly DirectionalLight3D sun;

    public TargetStage(TargetScene scene, SubViewportContainer parent)
    {
        this.scene = scene;
        Viewport = new SubViewport { OwnWorld3D = true, Msaa3D = TargetScene.Smoothing };
        parent.AddChild(Viewport);
        world = new WorldEnvironment { Environment = new Godot.Environment() };
        Viewport.AddChild(world);
        sheetLight = CarbineScene.AddLight(Viewport);
        CarbineScene.ShowLit(world, sheetLight, []);
        sheetLook = world.Environment;

        sun = TargetScene.AddSun(Viewport);
        Camera = new Camera3D { Fov = TargetScene.FieldOfViewDegrees, Near = NearMetres, Far = FarMetres };
        Viewport.AddChild(Camera);
        Held = new Node3D();
        Viewport.AddChild(Held);
        RenderingServer.ViewportSetMeasureRenderTime(Viewport.GetViewportRid(), true);
    }

    public SubViewport Viewport { get; }

    public Camera3D Camera { get; }

    /// <summary>What the carbines are put under, in their own coordinates.</summary>
    public Node3D Held { get; }

    /// <summary>What the last frame took here, in milliseconds, for the graphics card and for the processor.</summary>
    public (double Graphics, double Processor) FrameMs =>
        (RenderingServer.ViewportGetMeasuredRenderTimeGpu(Viewport.GetViewportRid()), RenderingServer.ViewportGetMeasuredRenderTimeCpu(Viewport.GetViewportRid()));

    /// <summary>Daylight, or the sheet's flat light.</summary>
    public void Light(bool daylight)
    {
        world.Environment = daylight ? scene.Daylight : sheetLook;
        sun.Visible = daylight;
        sheetLight.Visible = !daylight;
    }

    /// <summary>See <see cref="TargetScene.Pose"/>; the shadow map covers what is within <paramref name="reach"/> of the pivot and no more.</summary>
    public void Pose(Basis turn, Vector3 pivot, Vector2 aside, float distance, float reach) =>
        TargetScene.Pose(Held, Camera, sun, turn, pivot, aside, distance, reach);

    /// <summary>Lets go of the looks. The nodes go with their parent.</summary>
    public void Dispose()
    {
        world.Environment = null;
        sheetLook.Dispose();
    }
}
