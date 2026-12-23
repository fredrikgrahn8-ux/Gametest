using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>
/// What a torch has left on the silo's two fronts besides what is burnt in the plate itself: soot in tongues over each hole, and the dark inside it at night, which the engine's own light does not give there.
/// The silo's form is the same wherever it stands, and so are these.
/// </summary>
internal sealed class SiloSoot : IDisposable
{
    // How much wider than the hole the soot is, and how far out from the front it is laid: over what the flame has bent there.
    private const float SootWide = 1.35f;
    private const float SootOut = 0.012f;
    private const float GloomOut = -0.05f;

    private readonly ImageTexture soot;
    private readonly QuadMesh sheetForm = new() { Size = Vector2.One };
    private readonly StandardMaterial3D sooted;
    private readonly GradientTexture2D shade = new() { Gradient = new Gradient { Colors = [new Color(0, 0, 0, 0), Colors.Black], Offsets = [0.35f, 0.75f] }, Width = 4, Height = 64, FillFrom = Vector2.Zero, FillTo = new Vector2(0, 1) };
    private readonly StandardMaterial3D gloomy;

    /// <summary>The soot of these bytes: see <see cref="HighlandSoot.Texture"/>.</summary>
    public SiloSoot(byte[] bytes)
    {
        using var image = Image.CreateFromData(HighlandSoot.Wide, HighlandSoot.High, false, Image.Format.Rgba8, bytes);
        image.GenerateMipmaps();
        soot = ImageTexture.CreateFromImage(image);
        gloomy = new StandardMaterial3D { AlbedoTexture = shade, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        ShowNight(0);
        sooted = new StandardMaterial3D { AlbedoTexture = soot, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 1, MetallicSpecular = 0.1f };
    }

    /// <summary>Lays it on a silo that has been cut open.</summary>
    public void AddTo(Node3D silo)
    {
        foreach (var hole in SiloForm.CutHoles)
        {
            silo.AddChild(SootOver(hole));
            silo.AddChild(GloomIn(hole));
        }
    }

    /// <summary>It is so far into the night, 0 to 1: the light plate low down in the open casing sees next to nothing of the sky, and would else shine white there.</summary>
    public void ShowNight(float night) => gloomy.AlbedoColor = new Color(1, 1, 1, 0.84f * night);

    public void Dispose()
    {
        sooted.Dispose();
        gloomy.Dispose();
        shade.Dispose();
        sheetForm.Dispose();
        soot.Dispose();
    }

    /// <summary>
    /// Soot on the front round one of the holes: a thin sheet a finger's breadth before it. The engine's own way of laying one picture over another cost all the picture two milliseconds.
    /// </summary>
    private MeshInstance3D SootOver(System.Numerics.Vector3[] hole)
    {
        var (_, size) = Lies(hole);
        var (wide, high) = (SootWide * size.X, SootWide * size.X * HighlandSoot.High / HighlandSoot.Wide);
        return Sheet("Soot", hole, sooted, new Vector2(wide, high), (size.Y / 2) + (((float)HighlandSoot.Over - 0.5f) * high), SootOut);
    }

    /// <summary>The dark in one of the holes, a little way in.</summary>
    private MeshInstance3D GloomIn(System.Numerics.Vector3[] hole) => Sheet("Gloom", hole, gloomy, 0.98f * Lies(hole).Size, 0, GloomOut);

    /// <summary>The middle of a hole, turned so that x runs along the front and z out of it; and how wide and high the hole is.</summary>
    private static (Transform3D Middle, Vector2 Size) Lies(System.Numerics.Vector3[] hole)
    {
        var (least, most) = (new Vector3(hole.Min(p => p.X), hole.Min(p => p.Y), hole.Min(p => p.Z)), new Vector3(hole.Max(p => p.X), hole.Max(p => p.Y), hole.Max(p => p.Z)));
        var middle = (least + most) / 2;
        var isAlongX = Math.Abs(middle.Z) > Math.Abs(middle.X);
        var way = isAlongX ? new Vector3(0, 0, Math.Sign(middle.Z)) : new Vector3(Math.Sign(middle.X), 0, 0);
        return (new Transform3D(new Basis(Vector3.Up.Cross(way), Vector3.Up, way), middle), new Vector2(isAlongX ? most.X - least.X : most.Z - least.Z, most.Y - least.Y));
    }

    /// <summary>A sheet along the front that a hole is in, so far over the hole's middle and so far out from the front.</summary>
    private MeshInstance3D Sheet(string name, System.Numerics.Vector3[] hole, Material material, Vector2 size, float up, float @out) => new()
    {
        Name = name, Mesh = sheetForm, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        Transform = Lies(hole).Middle * new Transform3D(Basis.FromScale(new Vector3(size.X, size.Y, 1)), new Vector3(0, up, @out)),
    };
}
