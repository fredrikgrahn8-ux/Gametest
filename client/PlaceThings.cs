using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>
/// What stands in the highland place: the silo in a state of the job, and two crates that have been set down before its hatch. The forms are
/// worked out beside the frames, and the ones before stand until they are done.
/// </summary>
internal sealed class PlaceThings : IDisposable
{
    /// <summary>How far the silo is turned, in radians: see <see cref="HighlandStead.SiloTurn"/>.</summary>
    public const float SiloTurn = (float)HighlandStead.SiloTurn * MathF.PI / 180;

    // How much wider than the hole the soot is, and how far out from the front it is laid: over what the flame has bent there.
    private const float SootWide = 1.35f;
    private const float SootOut = 0.012f;
    private const float GloomOut = -0.05f;

    private readonly Node parent;
    private readonly PlaceGround ground;
    private readonly ImageTexture3D chance;
    private readonly IReadOnlyList<Shader> shaders = ThingSurfaces.Shaders();
    private readonly SemaphoreSlim working = new(1);
    private readonly List<GeometryInstance3D> earthed = [];
    private (Node3D Node, Node3D Other, ThingSurfaces Surfaces)? silo;
    private ThingSurfaces? crate;
    private readonly List<Node3D> crates = [];
    private readonly ArrayMesh bankForm;
    private readonly MeshInstance3D banks;
    private readonly ImageTexture soot;
    private readonly QuadMesh sheetForm = new() { Size = Vector2.One };
    private readonly StandardMaterial3D sooted;
    private readonly GradientTexture2D shade = new() { Gradient = new Gradient { Colors = [new Color(0, 0, 0, 0), Colors.Black], Offsets = [0.35f, 0.75f] }, Width = 4, Height = 64, FillFrom = Vector2.Zero, FillTo = new Vector2(0, 1) };
    private readonly StandardMaterial3D gloomy;
    private CancellationTokenSource? wanted;

    /// <summary>Only the earth is there before <see cref="Show"/> is done.</summary>
    public PlaceThings(Node parent, PlaceGround ground, ImageTexture3D chance, PlaceWork work)
    {
        (this.parent, this.ground, this.chance) = (parent, ground, chance);
        bankForm = MeshAdapter.ToArrayMesh(work.Banks);
        banks = new MeshInstance3D { Name = "Banks", Mesh = bankForm, MaterialOverride = ground.Gathered, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        parent.AddChild(banks);
        using var image = Image.CreateFromData(HighlandSoot.Wide, HighlandSoot.High, false, Image.Format.Rgba8, work.Soot);
        image.GenerateMipmaps();
        soot = ImageTexture.CreateFromImage(image);
        gloomy = new StandardMaterial3D { AlbedoTexture = shade, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        ShowNight(0);
        sooted = new StandardMaterial3D { AlbedoTexture = soot, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 1, MetallicSpecular = 0.1f };
    }

    /// <summary>What shades the ground, but for the silo.</summary>
    public static IEnumerable<StandsOn> Shades => HighlandStead.Crates.Select(c => new StandsOn(new Vector3((float)c.X, 0, (float)c.Z), (float)c.Reach, 0.6f));

    /// <summary>Shows the silo in a state, and the crates the first time.</summary>
    /// <returns>False when another was asked for meanwhile, which is then shown instead.</returns>
    public async Task<bool> Show(SiloState state, Wear wear)
    {
        GiveUp();
        wanted = new CancellationTokenSource();
        var unwanted = wanted.Token;
        try
        {
            await working.WaitAsync(unwanted);
            (ThingForm Silo, ThingForm? Crate) made;
            try
            {
                var needsCrate = crate is null;
                made = await Task.Run(() => (FormOf("silo", state, unwanted), needsCrate ? FormOf("crate", state, unwanted) : null), unwanted);
            }
            finally
            {
                working.Release();
            }

            if (unwanted.IsCancellationRequested)
            {
                return false;
            }

            Put(made.Silo, wear, state.IsCut);
            if (made.Crate is not null)
            {
                Put(made.Crate, wear, crates);
            }

            return true;
        }
        catch (Exception) when (unwanted.IsCancellationRequested)
        {
            // Given up, in whatever words.
            return false;
        }
    }

    /// <summary>What has gathered on the feet is drawn as the ground is now.</summary>
    public void FollowGround()
    {
        banks.MaterialOverride = ground.Gathered;
        foreach (var instance in earthed)
        {
            instance.MaterialOverride = ground.Gathered;
        }
    }

    public void Dispose()
    {
        GiveUp();
        Drop();
        crates.ForEach(c => c.Free());
        crate?.Dispose();
        banks.Free();
        bankForm.Dispose();
        sooted.Dispose();
        gloomy.Dispose();
        shade.Dispose();
        sheetForm.Dispose();
        soot.Dispose();
        GC.KeepAlive(shaders);
    }

    private static ThingForm FormOf(string key, SiloState state, CancellationToken given)
    {
        var (parts, worn, scorched) = ThingsShown.All.First(t => t.Key == key).Forms[0](state);
        return new ThingForm(parts, worn, scorched, given);
    }

    private void Put(ThingForm form, Wear wear, bool isCut)
    {
        var surfaces = new ThingSurfaces(form, chance);
        var node = new Node3D { Name = "Silo", Position = (float)HighlandStead.SunkMetres * Vector3.Down, Rotation = new Vector3(0, SiloTurn, 0) };
        surfaces.AddTo(node, wear, ground.Gathered);
        if (isCut)
        {
            foreach (var hole in SiloForm.CutHoles)
            {
                node.AddChild(SootOver(hole));
                node.AddChild(GloomIn(hole));
            }
        }

        Drop();
        parent.AddChild(node);
        // Another of the same kind, far out on the plain: so far that nobody sees in what state it is.
        var other = new Node3D
        {
            Name = "OtherSilo", Position = ground.OnGround(new Vector3((float)HighlandWay.Silo.X, 0, (float)HighlandWay.Silo.Z)) + (0.15f * Vector3.Down), Rotation = new Vector3(0, 0.5f, 0),
        };
        surfaces.AddTo(other, wear with { Seed = 77 }, ground.Gathered);
        foreach (var piece in other.GetChildren().OfType<GeometryInstance3D>())
        {
            piece.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }

        parent.AddChild(other);
        silo = (node, other, surfaces);
        // Each of the two has the form's parts first, in their order.
        earthed.AddRange(new[] { node, other }.SelectMany(n => n.GetChildren().OfType<GeometryInstance3D>().Take(form.Parts.Count).Zip(form.Parts)).Where(p => p.Second.Treatment == ThingTreatment.Sand).Select(p => p.First));
    }

    private void Put(ThingForm form, Wear wear, List<Node3D> nodes)
    {
        crate = new ThingSurfaces(form, chance);
        foreach (var (at, i) in HighlandStead.Crates.Select((c, i) => (c, i)))
        {
            // One corner has gone deeper than the rest.
            var stands = ground.Standing(new Vector3((float)at.X, 0, (float)at.Z), (float)at.Turn);
            var leans = new Basis(new Vector3(i == 0 ? 1 : -0.6f, 0, i == 0 ? 0.7f : 1).Normalized(), (float)HighlandStead.CrateLeans);
            var node = new Node3D { Transform = new Transform3D(stands.Basis * leans, stands.Origin + ((float)HighlandStead.CrateSunkMetres * Vector3.Down)) };
            crate.AddTo(node, wear with { Seed = (wear.Seed + (101 * (i + 1))) & 0xffff }, ground.Gathered);
            parent.AddChild(node);
            nodes.Add(node);
        }
    }

    /// <summary>It is so far into the night, 0 to 1: the light plate low down in the open casing sees next to nothing of the sky, and would else shine white there.</summary>
    public void ShowNight(float night) => gloomy.AlbedoColor = new Color(1, 1, 1, 0.84f * night);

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

    private void Drop()
    {
        earthed.Clear();
        silo?.Node.Free();
        silo?.Other.Free();
        silo?.Surfaces.Dispose();
        silo = null;
    }

    private void GiveUp()
    {
        wanted?.Cancel();
        wanted?.Dispose();
        wanted = null;
    }
}
