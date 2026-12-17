using System.Globalization;
using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The renderer measurement: a fixed scene (sun, sky, a close shadow, 400 boxes, two capsules) seen by a fixed
/// camera, with the renderer actually running, the frame rate and the GPU on screen. Vsync is off and the window
/// is 1280 × 720, so both renderers are measured alike. Esc quits.
/// </summary>
public partial class RendererTest : Node3D
{
    private const int GridSide = 20;
    private const float BoxSpacingMetres = 2f;
    private const double LabelIntervalSeconds = 0.5;
    private static readonly Vector2I WindowSize = new(1280, 720);

    private readonly FrameRate frameRate = new();
    private Label readout = null!;
    private string renderer = "";
    private string adapter = "";
    private double sinceLabel;

    public override void _Ready()
    {
        var requested = RendererName.Requested(OS.GetCmdlineUserArgs());
        var actual = RenderingServer.GetCurrentRenderingMethod();
        renderer = RendererName.Describe(requested, actual, RenderingServer.GetCurrentRenderingDriverName());
        adapter = RenderingServer.GetVideoAdapterName();
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 0;
        // Through the root window, not the display server alone, so the viewport follows the new size.
        var window = GetWindow();
        window.Mode = Window.ModeEnum.Windowed;
        window.Size = WindowSize;
        window.Title = $"Gametest — renderer measurement ({RendererName.ForTitle(requested, actual)})";

        AddEnvironment();
        AddGround();
        AddBoxes();
        AddPlayers();
        AddCamera();
        readout = GetNode<Label>("%Readout");
        UpdateReadout();
    }

    public override void _Process(double delta)
    {
        frameRate.Add(delta);
        sinceLabel += delta;
        if (sinceLabel >= LabelIntervalSeconds)
        {
            sinceLabel = 0;
            UpdateReadout();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            GetTree().Quit();
        }
    }

    /// <summary>The figures, with vsync and the size read back from the engine, not taken from what was set.</summary>
    private void UpdateReadout()
    {
        var mode = DisplayServer.WindowGetVsyncMode();
        var vsync = mode == DisplayServer.VSyncMode.Disabled ? "vsync off" : $"vsync on ({mode})";
        var size = (Vector2I)GetViewport().GetVisibleRect().Size;
        readout.Text = string.Create(
            CultureInfo.InvariantCulture,
            $"{renderer}\n{frameRate.AverageFps:0} fps (5 s average)\nworst frame {frameRate.WorstFrameMs:0.0} ms\n{vsync}, {size.X} × {size.Y}\n{adapter}");
    }

    private void AddEnvironment()
    {
        var sky = new Sky { SkyMaterial = new ProceduralSkyMaterial() };
        var environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = sky,
        };
        AddChild(new WorldEnvironment { Environment = environment });

        var sun = new DirectionalLight3D { ShadowEnabled = true };
        AddChild(sun);
        // From behind the grid, low and to the side, so the capsules' shadows fall towards the camera.
        sun.LookAtFromPosition(Vector3.Zero, new Vector3(0.3f, -0.6f, 1f), Vector3.Up);
    }

    private void AddGround()
    {
        var ground = new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(120, 120) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.45f, 0.5f, 0.4f) },
        };
        AddChild(ground);
    }

    /// <summary>400 boxes of 1 m in a 20 × 20 grid, 2 m apart, behind the capsules; each its own draw call.</summary>
    private void AddBoxes()
    {
        var mesh = new BoxMesh { Size = Vector3.One };
        var material = new StandardMaterial3D { AlbedoColor = new Color(0.6f, 0.6f, 0.7f) };
        var firstX = -(GridSide - 1) * BoxSpacingMetres / 2;
        for (var row = 0; row < GridSide; row++)
        {
            for (var column = 0; column < GridSide; column++)
            {
                var box = new MeshInstance3D
                {
                    Mesh = mesh,
                    MaterialOverride = material,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.On,
                    Position = new Vector3(firstX + (column * BoxSpacingMetres), 0.5f, -1f - (row * BoxSpacingMetres)),
                };
                AddChild(box);
            }
        }
    }

    /// <summary>Two capsules 5 m apart, 5 m in front of the camera; the first 1.5 m from the camera's line.</summary>
    private void AddPlayers()
    {
        var scene = GD.Load<PackedScene>("res://Player.tscn");
        var near = scene.Instantiate<Player>();
        AddChild(near);
        near.Place(1.5f, 7f, 180);
        near.ShowId(1);
        var far = scene.Instantiate<Player>();
        AddChild(far);
        far.Place(-3.5f, 7f, 180);
        far.ShowId(2);
    }

    private void AddCamera()
    {
        var camera = new Camera3D { Current = true };
        AddChild(camera);
        camera.LookAtFromPosition(new Vector3(0, 3, 12), new Vector3(0, 0, -10), Vector3.Up);
    }
}
