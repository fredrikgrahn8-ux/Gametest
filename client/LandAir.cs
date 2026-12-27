using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>What is in the air of the match's highland: rain round the camera and in sheets far off, and mist in the hollows. All of it is worked out on the graphics card, and none of it is there in clear weather by day.</summary>
internal sealed class LandAir : IDisposable
{
    // The farther of the two walls of rain.
    private const float FarVeilMetres = LandWeather.VeilMetres * 1.6f;

    private const float MistMetres = 230;
    private const float MistCell = 2.3f;
    private const int MistRings = 60;

    // The side of the box that the drops come round in again, and how far a wind of 1 carries them in a second: the shader's own.
    private const float DropsBox = 16;
    private static readonly Vector2 DropsDrift = new(0.92f * 1.5f, 0.39f * 1.5f);

    // For so many drops in the air one is seen to hit the ground.
    private const int DropsToASplash = 4;

    // The two triangles of a square.
    private static readonly int[] Corners = [0, 1, 2, 1, 3, 2];

    // Kept, for they are told in every picture: a text given instead would make a name each time.
    private static readonly StringName Raining = "raining";
    private static readonly StringName LightIn = "light_in";
    private static readonly StringName Windy = "windy";
    private static readonly StringName Pixel = "pixel";
    private static readonly StringName Carried = "carried";

    private readonly Node3D node = new() { Name = "Air" };
    private readonly PlaceMaps maps;
    private readonly ArrayMesh drops;
    private readonly ArrayMesh sheet;
    private readonly ArrayMesh crowns;
    private readonly CylinderMesh[] walls;
    private readonly ShaderMaterial rain = Shaded("land_rain");
    private readonly ShaderMaterial veil = Shaded("land_veil");
    private readonly ShaderMaterial splash = Shaded("land_splash");
    private readonly ShaderMaterial mist = Shaded("land_mist");
    private readonly MeshInstance3D falling;
    private readonly MeshInstance3D lying;
    private readonly MeshInstance3D splashes;
    private readonly List<MeshInstance3D> veils = [];
    private Vector2 carried;
    private float wind;

    /// <summary>The air, clear until it is told something else.</summary>
    /// <param name="parent">The match.</param>
    /// <param name="maps">What the shaders read; it is the caller's.</param>
    /// <param name="count">How many drops there are round the camera.</param>
    public LandAir(Node parent, PlaceMaps maps, int count)
    {
        this.maps = maps;
        drops = Drops(count);
        sheet = Sheet();
        crowns = Drops(count / DropsToASplash);
        maps.GiveTo(mist);
        maps.GiveTo(splash);
        veil.SetShaderParameter("chance", maps.Chance);
        falling = Add("Rain", drops, rain);
        lying = Add("Mist", sheet, mist);
        splashes = Add("Splashes", crowns, splash);
        walls = [.. new[] { LandWeather.VeilMetres, FarVeilMetres }.Select(r => new CylinderMesh { TopRadius = r, BottomRadius = r, Height = 0.7f * r, RadialSegments = 32, Rings = 1, CapTop = false, CapBottom = false })];
        veils.AddRange(walls.Select((w, i) => Add($"Sheets{i}", w, veil)));
        parent.AddChild(node);
    }

    /// <summary>The weather as it is now, and the colour of the haze, which is the sky's light in the air.</summary>
    public void Show(LandWeather weather, Vector3 haze, float misty)
    {
        falling.Visible = splashes.Visible = weather.Rain > 0;
        veils.ForEach(v => v.Visible = weather.Rain > 0);
        lying.Visible = misty > 0.02f;
        foreach (var material in new[] { rain, veil, splash })
        {
            material.SetShaderParameter(Raining, weather.Rain);
            material.SetShaderParameter(LightIn, haze);
        }

        wind = weather.Wind;
        rain.SetShaderParameter(Windy, wind);
    }

    /// <summary>Whether it knows of roofs that it does not rain under.</summary>
    public bool IsSheltered { get; private set; }

    /// <summary>No drop falls where a grid says that the sky is not seen.</summary>
    /// <param name="give">Gives a shader the grid, as the outpost's own have it.</param>
    /// <param name="middle">The point that the grid is reckoned from.</param>
    public void Shelter(Action<ShaderMaterial> give, Vector3 middle)
    {
        IsSheltered = true;
        give(rain);
        rain.SetShaderParameter("around_middle", middle);
        rain.SetShaderParameter("sheltered", true);
    }

    /// <summary>All of it goes with the camera, and the drops with the wind.</summary>
    public void Follow(Vector3 camera, float pixelMetres, double delta)
    {
        carried = (carried + (wind * (float)delta * DropsDrift)).PosMod(DropsBox);
        falling.Position = splashes.Position = camera;
        veils.ForEach(v => v.Position = camera + new Vector3(0, 40, 0));
        // By whole cells of the ground's own grid, or the sheet would be seen to crawl over it.
        lying.Position = new Vector3(Mathf.Round(camera.X / MistCell) * MistCell, 0, Mathf.Round(camera.Z / MistCell) * MistCell);
        rain.SetShaderParameter(Pixel, pixelMetres);
        splash.SetShaderParameter(Pixel, pixelMetres);
        rain.SetShaderParameter(Carried, carried);
    }

    public void Dispose()
    {
        maps.Forget(mist);
        maps.Forget(splash);
        node.Free();
        foreach (var made in new IDisposable[] { drops, sheet, crowns, rain, veil, splash, mist }.Concat(walls))
        {
            made.Dispose();
        }
    }

    private static ShaderMaterial Shaded(string name) => new() { Shader = WornSurfaces.ShaderAt($"res://materials/{name}.gdshader") };

    private MeshInstance3D Add(string name, Mesh mesh, Material material)
    {
        var one = new MeshInstance3D
        {
            Name = name, Mesh = mesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false,
            // Its shader puts it elsewhere than where its form is.
            CustomAabb = new Aabb(new Vector3(-MistMetres, -MistMetres, -MistMetres), 2 * MistMetres * Vector3.One),
        };
        node.AddChild(one);
        return one;
    }

    /// <summary>Each drop a square whose four corners are all at a place of chance in a box of side one; as UV which corner it is, and as UV2 two more numbers of chance.</summary>
    private static ArrayMesh Drops(int count)
    {
        var (points, corners, own, indices) = (new Vector3[4 * count], new Vector2[4 * count], new Vector2[4 * count], new int[6 * count]);
        for (var i = 0; i < count; i++)
        {
            // By chance and not spread evenly: even spreading has rows in it, and they are seen as combs of threads side by side.
            float Chance(int row) => (float)Math.Abs(Math.Sin((i * 12.9898) + (row * 78.233)) * 43758.5453 % 1);
            var at = new Vector3(Chance(0), Chance(1), Chance(2));
            for (var corner = 0; corner < 4; corner++)
            {
                var k = (4 * i) + corner;
                (points[k], corners[k], own[k]) = (at, new Vector2(corner & 1, corner >> 1), new Vector2(Chance(3), Chance(4)));
            }

            for (var k = 0; k < Corners.Length; k++)
            {
                indices[(6 * i) + k] = (4 * i) + Corners[k];
            }
        }

        return Made(points, corners, own, indices);
    }

    /// <summary>Rings round the middle, close together near by and farther and farther apart.</summary>
    private static ArrayMesh Sheet()
    {
        const int around = 96;
        var points = new List<Vector3> { Vector3.Zero };
        var indices = new List<int>();
        for (var ring = 1; ring <= MistRings; ring++)
        {
            var far = MistMetres * MathF.Pow(ring / (float)MistRings, 1.7f);
            for (var i = 0; i < around; i++)
            {
                var (sin, cos) = MathF.SinCos(MathF.Tau * i / around);
                points.Add(new Vector3(far * sin, 0, far * cos));
                var (a, b) = (1 + ((ring - 1) * around) + i, 1 + ((ring - 1) * around) + ((i + 1) % around));
                indices.AddRange(ring == 1 ? [0, b, a] : [a - around, b - around, a, b - around, b, a]);
            }
        }

        return Made([.. points], null, null, [.. indices]);
    }

    private static ArrayMesh Made(Vector3[] points, Vector2[]? corners, Vector2[]? own, int[] indices)
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        if (corners is not null)
        {
            arrays[(int)Mesh.ArrayType.TexUV] = corners;
            arrays[(int)Mesh.ArrayType.TexUV2] = own!;
        }

        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
