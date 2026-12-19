using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// "Walk the ground": the small world's ground drawn by Terrain3D at 1 m, 1.5 m or 2.3 m between points, with a
/// capsule walked by the keys and the mouse. No server. The heights are baked on a background thread while "Baking
/// the ground…" shows; the grid becomes a 32-bit float image in metres that Terrain3D imports at the spacing as its
/// vertex spacing. The body starts at x = +1200 m, z = 0, 2 m above the ground, held still until the ground's collision
/// is under it (or 2 s have passed). The corner shows <c>fps &lt;now&gt;, lowest &lt;m&gt;</c>, m the lowest second of the
/// last ten since the body stood.
/// Opened from the start menu, or by the start option <c>--walk-ground[=100|150|230]</c> (230 when no spacing is given),
/// which also prints <c>walk-ground: &lt;spacing&gt; cm, &lt;n&gt; x &lt;n&gt;, baked in &lt;t&gt; ms, standing at &lt;h&gt; m</c> when the
/// body first stands, and the fps line 10 s after that. <c>--walk-ground-shot=&lt;file.png&gt;</c> also saves the window
/// then and quits.
/// </summary>
public partial class WalkGround : Node3D
{
    private const string Option = "--walk-ground";
    private const string ShotOption = "--walk-ground-shot=";
    private const int DefaultSpacingCm = 230;
    private const int RegionSize = 1024;
    private const float WorldOriginMetres = -2000f;
    private const int StartXCm = 120_000;
    private const int StartZCm = 0;
    private const float DropMetres = 2f;
    private const ulong CollisionWaitMs = 2_000;
    private const float WalkSpeed = 1.5f;
    private const float RunSpeed = 6f;
    private const float MouseRadiansPerPixel = 0.0035f;
    private const float PitchLimit = 1.5f;
    private const float StartPitch = -0.25f;
    private const double PrintFpsAfterSeconds = 10.0;
    private const float FallLimitMetres = 5f;
    private const int EarthTextureSize = 256;
    private static readonly Color EarthColour = new(0.4f, 0.32f, 0.22f);
    private const int FpsWindowSeconds = 10;

    // Terrain3D's Terrain3DCollision.CollisionMode.DYNAMIC_GAME: collision is built around the collision target.
    private const int CollisionDynamicGame = 1;

    private readonly Queue<int> fpsSeconds = new();
    private double fpsClock;
    private int fpsFrames;
    private int spacingCm = DefaultSpacingCm;
    private int bakeGeneration;
    private bool fromCommandLine;
    private string? shotPath;

    private Node3D? terrain;
    private CharacterBody3D body = null!;
    private Camera3D camera = null!;
    private Label status = null!;
    private Label fps = null!;
    private readonly List<Button> spacingButtons = [];

    // The body is held until the ground's collision is under it; then the first landing is reported once.
    private bool held = true;
    private bool baking;
    private bool placed;
    private ulong heldSinceMs;
    private bool reported;
    private long bakedMs;
    private double sinceStanding = -1;

    /// <summary>Whether the command line asks for the scene: <c>--walk-ground</c> or <c>--walk-ground=&lt;spacing&gt;</c>.</summary>
    public static bool Asked(IReadOnlyList<string> args) =>
        args.Any(a => a == Option || a.StartsWith(Option + "=", StringComparison.Ordinal));

    /// <summary>The spacing the command line asks for: 100, 150 or 230; 230 when none is given; null when not one of those.</summary>
    public static int? SpacingAsked(IReadOnlyList<string> args)
    {
        var given = args.LastOrDefault(a => a.StartsWith(Option + "=", StringComparison.Ordinal));
        if (given is null)
        {
            return DefaultSpacingCm;
        }

        return int.TryParse(given.AsSpan(Option.Length + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var cm)
               && Array.IndexOf(GroundSamples.Spacings, cm) >= 0
            ? cm
            : null;
    }

    /// <summary>Opens the scene from the command line: prints the standing line and the fps line.</summary>
    public void FromCommandLine(int spacing, string? shot)
    {
        spacingCm = spacing;
        fromCommandLine = true;
        shotPath = shot;
    }

    /// <summary>The path given by <c>--walk-ground-shot=</c>, if any.</summary>
    public static string? ShotAsked(IReadOnlyList<string> args) =>
        args.LastOrDefault(a => a.StartsWith(ShotOption, StringComparison.Ordinal)) is { } given
            ? given[ShotOption.Length..]
            : null;

    public override void _Ready()
    {
        body = GetNode<CharacterBody3D>("Body");
        camera = GetNode<Camera3D>("Body/Camera");
        status = GetNode<Label>("%Status");
        fps = GetNode<Label>("%Fps");
        GetNode<Button>("%Back").Pressed += () =>
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
            StartMenu.ReturnFromWalk(this);
        };
        foreach (var cm in GroundSamples.Spacings)
        {
            var button = GetNode<Button>($"%Spacing{cm}");
            button.Pressed += () => _ = Bake(cm);
            spacingButtons.Add(button);
        }

        if (!ClassDB.ClassExists("Terrain3D"))
        {
            status.Text = "Terrain3D did not load: the ground cannot be drawn.";
            GD.PrintErr("walk-ground: the Terrain3D class is not registered, the extension did not load");
            foreach (var button in spacingButtons)
            {
                button.Disabled = true;
            }

            return;
        }

        // Looking west from the ridge's crest, a little down, toward the plain and the valley.
        body.Rotation = new Vector3(0, Mathf.Pi / 2, 0);
        camera.Rotation = new Vector3(StartPitch, 0, 0);
        _ = Bake(spacingCm);
    }

    public override void _ExitTree()
    {
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    public override void _Process(double delta)
    {
        CountFps(delta);
        if (!reported || sinceStanding < 0)
        {
            return;
        }

        sinceStanding += delta;
        if (sinceStanding >= PrintFpsAfterSeconds)
        {
            sinceStanding = -1;
            if (fromCommandLine)
            {
                GD.Print($"walk-ground: {spacingCm} cm, {fps.Text}");
            }

            if (shotPath is not null)
            {
                Save(shotPath);
            }
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (held)
        {
            Hold();
            return;
        }

        var velocity = body.Velocity;
        if (!body.IsOnFloor())
        {
            velocity += body.GetGravity() * (float)delta;
        }

        var input = Input.MouseMode == Input.MouseModeEnum.Captured
            ? Input.GetVector("move_left", "move_right", "move_forward", "move_back")
            : Vector2.Zero;
        var speed = Input.IsActionPressed("run") ? RunSpeed : WalkSpeed;
        var direction = body.Transform.Basis * new Vector3(input.X, 0, input.Y);
        velocity.X = direction.X * speed;
        velocity.Z = direction.Z * speed;
        body.Velocity = velocity;
        body.MoveAndSlide();
        CatchFall();
        if (held)
        {
            return;
        }

        if (!reported && body.IsOnFloor())
        {
            reported = true;
            sinceStanding = 0;
            var feet = body.GlobalPosition.Y - (CapsuleHeight / 2);
            var size = GroundSamples.SizeFor(spacingCm);
            var line = string.Create(
                CultureInfo.InvariantCulture,
                $"walk-ground: {spacingCm} cm, {size} x {size}, baked in {bakedMs} ms, standing at {feet:0.00} m");
            GD.Print(line);
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseMotion motion when Input.MouseMode == Input.MouseModeEnum.Captured:
                body.RotateY(-motion.Relative.X * MouseRadiansPerPixel);
                var pitch = Math.Clamp(camera.Rotation.X - (motion.Relative.Y * MouseRadiansPerPixel), -PitchLimit, PitchLimit);
                camera.Rotation = new Vector3(pitch, 0, 0);
                break;
            case InputEventKey { Pressed: true, PhysicalKeycode: Key.Escape }:
                Input.MouseMode = Input.MouseModeEnum.Visible;
                break;
            case InputEventMouseButton { Pressed: true }:
                Input.MouseMode = Input.MouseModeEnum.Captured;
                break;
        }
    }

    private float CapsuleHeight => ((CapsuleShape3D)GetNode<CollisionShape3D>("Body/Shape").Shape).Height;

    /// <summary>
    /// Bakes the grid at <paramref name="cm"/> off the main thread, then hands it to a new Terrain3D. The body stays
    /// where it is (at the start the start point), lifted to 2 m over the ground and held until collision is ready.
    /// A failure is printed and shown in the status line, and the spacing buttons come back.
    /// </summary>
    private async Task Bake(int cm)
    {
        var generation = ++bakeGeneration;
        spacingCm = cm;
        held = true;
        reported = false;
        sinceStanding = -1;
        baking = true;
        status.Text = "Baking the ground…";
        status.Visible = true;
        SetSpacingButtons(enabled: false);
        try
        {
            var clock = Stopwatch.StartNew();
            var size = GroundSamples.SizeFor(cm);
            var bytes = await Task.Run(() => HeightBytes(cm)).ConfigureAwait(true);
            bakedMs = clock.ElapsedMilliseconds;
            if (!IsInstanceValid(this) || generation != bakeGeneration || !IsInsideTree())
            {
                return;
            }

            await DropTerrain().ConfigureAwait(true);
            status.Text = "Handing the ground to Terrain3D…";
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!IsInstanceValid(this) || generation != bakeGeneration || !IsInsideTree())
            {
                return;
            }

            var importClock = Stopwatch.StartNew();
            using (var image = Image.CreateFromData(size, size, false, Image.Format.Rf, bytes))
            {
                Import(image, cm);
            }

            var importMs = importClock.ElapsedMilliseconds;

            // The first bake puts the body at the start point; a later one keeps it where it walked to, inside the world.
            var at = body.GlobalPosition;
            var xCm = placed ? Math.Clamp((int)MathF.Round(at.X * 100), -199_000, 199_000) : StartXCm;
            var zCm = placed ? Math.Clamp((int)MathF.Round(at.Z * 100), -199_000, 199_000) : StartZCm;
            placed = true;
            var ground = Lift(xCm, zCm);
            GD.Print(string.Create(
                CultureInfo.InvariantCulture,
                $"walk-ground: {cm} cm, imported by Terrain3D in {importMs} ms; the ground under the body is at {ground:0.00} m"));
            status.Text = $"Ground at {cm / 100f:0.0#} m between points. Click to walk (WASD, Shift runs), Esc frees the mouse.";
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            GD.PrintErr($"walk-ground: the ground at {cm} cm could not be made: {e}");
            status.Text = $"The ground at {cm / 100f:0.0#} m could not be made: {e.Message}";
        }
        finally
        {
            if (IsInstanceValid(this) && generation == bakeGeneration)
            {
                baking = false;
                SetSpacingButtons(enabled: true);
            }
        }
    }

    private void SetSpacingButtons(bool enabled)
    {
        foreach (var button in spacingButtons)
        {
            button.Disabled = !enabled;
        }
    }

    /// <summary>
    /// Puts the body 2 m above the ground at (<paramref name="xCm"/>, <paramref name="zCm"/>), still, and holds it
    /// until collision is ready; returns the ground's height there in metres.
    /// </summary>
    private float Lift(int xCm, int zCm)
    {
        var ground = Ground.SmallWorld.HeightCm(xCm, zCm) / 100f;
        body.Velocity = Vector3.Zero;
        body.GlobalPosition = new Vector3(xCm / 100f, ground + DropMetres + (CapsuleHeight / 2), zCm / 100f);
        held = true;
        heldSinceMs = Time.GetTicksMsec();
        return ground;
    }

    /// <summary>The heights at <paramref name="cm"/> in metres, as the bytes of a 32-bit float image, row-major.</summary>
    private static byte[] HeightBytes(int cm)
    {
        var heights = GroundSamples.HeightsCm(Ground.SmallWorld, cm);
        var bytes = new byte[heights.Length * sizeof(float)];
        var metres = MemoryMarshal.Cast<byte, float>(bytes.AsSpan());
        for (var k = 0; k < heights.Length; k++)
        {
            metres[k] = heights[k] / 100f;
        }

        return bytes;
    }

    /// <summary>Takes the old Terrain3D out of the tree and lets a frame pass, so it is gone before the new one comes.</summary>
    private async Task DropTerrain()
    {
        if (terrain is null)
        {
            return;
        }

        RemoveChild(terrain);
        terrain.QueueFree();
        terrain = null;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    /// <summary>A new Terrain3D (by reflection, through ClassDB) at <paramref name="cm"/>, holding <paramref name="image"/>.</summary>
    private void Import(Image image, int cm)
    {
        terrain = ClassDB.Instantiate("Terrain3D").AsGodotObject() as Node3D
                  ?? throw new InvalidOperationException("Terrain3D is not a Node3D");
        terrain.Name = "Terrain";
        terrain.Set("vertex_spacing", cm / 100f);
        // Freeing the editor's textures needs the assets saved to a file; the scene keeps none, so it is off.
        terrain.Set("free_editor_textures", false);
        GiveEarth(terrain);
        AddChild(terrain);
        terrain.Call("change_region_size", RegionSize);
        terrain.Set("collision_target", body);
        terrain.Set("collision_mode", CollisionDynamicGame);
        var data = terrain.Get("data").AsGodotObject();
        using var images = new Godot.Collections.Array { image, default, default };
        data.Call("import_images", images, new Vector3(WorldOriginMetres, 0, WorldOriginMetres), 0f, 1f);
    }

    /// <summary>
    /// Terrain3D's assets with one plain earth texture in place of its checker, so the light alone shapes the ground
    /// and its facets. The texture is made here: earth brown, a faint grain, no file.
    /// </summary>
    private static void GiveEarth(GodotObject target)
    {
        using var grain = new Godot.FastNoiseLite { Frequency = 0.05f };
        using var picture = Image.CreateEmpty(EarthTextureSize, EarthTextureSize, false, Image.Format.Rgba8);
        for (var y = 0; y < EarthTextureSize; y++)
        {
            for (var x = 0; x < EarthTextureSize; x++)
            {
                var shade = 1f + (0.06f * grain.GetNoise2D(x, y));
                picture.SetPixel(x, y, new Color(EarthColour.R * shade, EarthColour.G * shade, EarthColour.B * shade, 0.5f));
            }
        }

        picture.GenerateMipmaps();
        using var albedo = ImageTexture.CreateFromImage(picture);
        using var earth = ClassDB.Instantiate("Terrain3DTextureAsset").AsGodotObject();
        earth.Set("name", "earth");
        earth.Set("albedo_texture", albedo);
        earth.Set("roughness", 0.5f);
        using var assets = ClassDB.Instantiate("Terrain3DAssets").AsGodotObject();
        assets.Call("set_texture_asset", 0, earth);
        target.Set("assets", assets);
    }

    /// <summary>Holds the body still until a ray straight down from it meets the ground's collision, or 2 s pass.</summary>
    private void Hold()
    {
        if (terrain is null || baking)
        {
            return;
        }

        var from = body.GlobalPosition;
        var query = PhysicsRayQueryParameters3D.Create(from, from + (Vector3.Down * 50f), uint.MaxValue, [body.GetRid()]);
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
        if (hit.Count > 0 || Time.GetTicksMsec() - heldSinceMs >= CollisionWaitMs)
        {
            held = false;
            if (hit.Count == 0)
            {
                GD.Print("walk-ground: no collision under the body after 2 s; released anyway");
            }

            // The fps window starts when the body stands free, so the bake and the import do not count as lows.
            fpsSeconds.Clear();
            fpsClock = 0;
            fpsFrames = 0;
            fps.Text = $"fps {(int)Engine.GetFramesPerSecond()}, lowest -";
        }
    }

    /// <summary>
    /// A body more than 5 m under the ground has fallen through it: it goes back 2 m above the ground where it is,
    /// held until collision is ready again.
    /// </summary>
    private void CatchFall()
    {
        var at = body.GlobalPosition;
        var xCm = Math.Clamp((int)MathF.Round(at.X * 100), -199_000, 199_000);
        var zCm = Math.Clamp((int)MathF.Round(at.Z * 100), -199_000, 199_000);
        var feet = at.Y - (CapsuleHeight / 2);
        if (feet >= (Ground.SmallWorld.HeightCm(xCm, zCm) / 100f) - FallLimitMetres)
        {
            return;
        }

        var ground = Lift(xCm, zCm);
        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"walk-ground: the body fell through the ground at ({xCm / 100f:0.0}, {zCm / 100f:0.0}) m; put back 2 m above {ground:0.00} m"));
    }

    /// <summary>
    /// The corner line: the frames counted over the last whole second, and the lowest such second of the last ten
    /// since the body stood. The seconds are this scene's own, so none starts before the body is released.
    /// </summary>
    private void CountFps(double delta)
    {
        fpsClock += delta;
        fpsFrames++;
        if (fpsClock < 1.0)
        {
            return;
        }

        var now = (int)Math.Round(fpsFrames / fpsClock);
        fpsClock = 0;
        fpsFrames = 0;
        if (held)
        {
            fps.Text = $"fps {now}, lowest -";
            return;
        }

        fpsSeconds.Enqueue(now);
        while (fpsSeconds.Count > FpsWindowSeconds)
        {
            fpsSeconds.Dequeue();
        }

        fps.Text = $"fps {now}, lowest {fpsSeconds.Min()}";
    }

    private void Save(string path)
    {
        var picture = GetViewport().GetTexture().GetImage();
        var error = picture.SavePng(path);
        GD.Print(error == Error.Ok ? $"walk-ground: saved {path}" : $"walk-ground: could not save {path}: {error}");
        GetTree().Quit(error == Error.Ok ? 0 : 1);
    }
}
