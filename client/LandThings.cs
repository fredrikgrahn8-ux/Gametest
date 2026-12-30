using Gametest.Generators;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The silo, the crates, the tools and the buoys of the match in their forms, each where the match has its own plain box or post, and as the server tells them: the silo's casing, lock and vessel are as far as the job has
/// come. The match's own are only hidden, with their labels left, and come back when this goes. The forms are worked out beside the frames; until one is done the silo and the buoys are their boxes, and what is seen of a thing that lies about is as <see cref="AwaitedThing"/> has it.
/// </summary>
internal sealed class LandThings : IDisposable
{
    // The boxes are on the first of the engine's layers.
    private const uint Seen = 1;
    private const uint Hidden = 0;

    // How far inside the silo's box counts as in it.
    private const float WellMetres = 0.5f;

    // How used the things are: some years out of doors.
    private const float Condition = 0.55f;

    // A crate is set down as it comes: turned at the most so far, in radians, by its own number; and it has sunk a little.
    private const float TurnsMost = 0.35f;
    private const float SunkMetres = 0.012f;

    // Kept, for they are asked for while one plays: the label in every picture that a thing is waited for.
    private static readonly NodePath LabelAt = "Label";
    private static readonly NodePath TopAt = "Top";

    private readonly Node3D node = new() { Name = "Things" };
    private readonly SiloView silo;
    private readonly CrateView crates;
    private readonly BuoyView buoys;
    private readonly GroundView ground;
    private readonly LandSurface surface;
    private readonly ImageTexture3D chance = WornSurfaces.NewChance();
    private readonly IReadOnlyList<Shader> shaders = ThingSurfaces.Shaders();
    private readonly SiloSoot soot;
    private readonly ArrayMesh bankForm;
    private readonly ArrayMesh debrisForm;
    private readonly StandardMaterial3D metal = new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Metallic = 0.35f, Roughness = 0.62f };
    private readonly Node3D stead = new() { Name = "Stead", Visible = false };
    private readonly MeshInstance3D debris;
    private readonly float sunk;
    private readonly Dictionary<CrateRecipe, ThingSurfaces?> forms = [];
    private readonly Dictionary<MeshInstance3D, (CrateRecipe Recipe, int Id, Node3D Node)> dressed = [];
    // The boxes of things whose form is not done yet, which thing it is, and since when it could have been seen, in milliseconds.
    private readonly Dictionary<MeshInstance3D, (int Id, ulong Since)> awaited = [];
    private readonly Dictionary<MeshInstance3D, (SpotLight3D Light, MeshInstance3D Glass)> lamps = [];
    private readonly ArrayMesh glassForm = MeshAdapter.ToArrayMesh(BuoyForm.Glass());
    private readonly ShaderMaterial litGlass = NewGlass(true);
    private readonly ShaderMaterial darkGlass = NewGlass(false);
    private ThingSurfaces? buoy;
    private (SiloState State, Node3D Node, ThingSurfaces Surfaces, OutpostSight Sight)? shown;
    private SiloState? asked;
    private CancellationTokenSource? wanted;
    private float wet;
    // What could not be given its form: its box is what is seen, and it is not waited for.
    private readonly HashSet<object> lost = [];
    private bool isGone;

    /// <summary>The things of a match; the match's own are seen until each form is done.</summary>
    public LandThings(Node parent, LandWork work, LandSurface surface, GroundView ground, SiloView silo, CrateView crates, BuoyView buoys)
    {
        (this.surface, this.ground, this.silo, this.crates, this.buoys) = (surface, ground, silo, crates, buoys);
        sunk = (float)work.Stead.Sunk;
        soot = new SiloSoot(work.Soot);
        bankForm = MeshAdapter.ToArrayMesh(work.Banks);
        debrisForm = MeshAdapter.ToArrayMesh(work.Debris.Mesh, work.Debris.Colours);
        stead.AddChild(new MeshInstance3D { Name = "Banks", Mesh = bankForm, MaterialOverride = surface.Gathered, Layers = LandLight.LandLayer, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        debris = new MeshInstance3D { Name = "Debris", Mesh = debrisForm, MaterialOverride = metal, VisibilityRangeEnd = 60, Visible = false };
        stead.AddChild(debris);
        node.AddChild(stead);
        parent.AddChild(node);
        // Those that are always the same, before anybody comes to them; the backpack first, for it is never a box while it is waited for.
        foreach (var recipe in new[] { Backpacks.Recipe, GearThings.CuttingTorch, GearThings.TestTool, CellThings.Pack, CellThings.Cassette, CrateRecipe.First, GearThings.TestSuit })
        {
            Ask(recipe);
        }

        _ = MakeBuoy();
    }

    /// <summary>Whether all that has been asked for is there, but for what never will be.</summary>
    public bool IsReady => forms.All(f => f.Value is not null || lost.Contains(f.Key)) && (buoy is not null || lost.Contains(nameof(buoy))) && (asked is not { } state || shown?.State == state || lost.Contains(state));

    /// <summary>Whether the silo is seen in the form and the surfaces of the state that was asked for, and not as its box.</summary>
    public bool HasSilo => shown is { } there && there.State == asked && there.Node.IsVisibleInTree();

    /// <summary>How many of the things that lie there are not seen in their form.</summary>
    public int Unformed => crates.Seen.Length - dressed.Count;

    /// <summary>The silo's middle, on the ground.</summary>
    public Vector3 Stead => stead.Position;

    /// <summary>The silo is in this state of the job, as far as this player has been told.</summary>
    public void ShowSilo(SiloState state)
    {
        if (asked != state)
        {
            asked = state;
            _ = MakeSilo(state);
        }
    }

    /// <summary>How much of the way between two drawn places is free of the silo, 0 to 1; all of it while the match's own box is what is seen.</summary>
    public float Free(Vector3 from, Vector3 to)
    {
        if (shown is not { } there)
        {
            return 1;
        }

        var (one, other) = (there.Node.ToLocal(from), there.Node.ToLocal(to));
        return there.Sight.Free(new(one.X, one.Y, one.Z), new(other.X, other.Y, other.Z));
    }

    /// <summary>Whether a drawn place is well inside the silo. It is not as broad everywhere as the rules' box, and its sides are met by the sight.</summary>
    public bool IsIn(Vector3 at) => shown is { } there && there.Node.ToLocal(at) is var one
        && Math.Max(Math.Abs(one.X), Math.Abs(one.Z)) < (Silo.WidthCm / 200f) - WellMetres && one.Y > 0 && one.Y < (Silo.HeightCm / 100f) - WellMetres;

    /// <summary>The weather and the hour: how wet all of it is, and how far into the night it is.</summary>
    public void ShowHour(float isWet, float night)
    {
        soot.ShowNight(night);
        if (Math.Abs(isWet - wet) < 0.01f)
        {
            return;
        }

        wet = isWet;
        foreach (var one in forms.Values.Append(buoy).Append(shown?.Surfaces))
        {
            one?.ShowWet(wet);
        }
    }

    /// <summary>One frame more: each form is where the match's own thing is now.</summary>
    /// <param name="isCovered">Whether something stands before all of it, so that nothing is missed yet.</param>
    public void Follow(bool isCovered)
    {
        var isThere = silo.IsVisibleInTree() && silo.Box.Visible;
        stead.Visible = isThere;
        surface.ShadeSilo(new Vector3((float)LandWay.Silo.X, 0, (float)LandWay.Silo.Z), isThere ? 1 : 0, shown?.State.IsCut ?? false);
        stead.Position = silo.Box.Position - (silo.Box.Mesh.GetAabb().Size.Y / 2 * Vector3.Up);
        var there = new HashSet<MeshInstance3D>();
        foreach (var (box, recipe, id) in crates.Shown)
        {
            there.Add(box);
            Dress(box, recipe, id, isCovered);
        }

        foreach (var (box, one) in dressed.Where(d => !there.Contains(d.Key)).ToArray())
        {
            one.Node.QueueFree();
            box.Layers = Seen;
            dressed.Remove(box);
        }

        foreach (var box in awaited.Keys.Where(b => !there.Contains(b)).ToArray())
        {
            NoLongerAwait(box);
        }

        foreach (var (root, post, isLit) in buoys.Posts)
        {
            DressBuoy(root, post, isLit);
        }
    }

    public void Dispose()
    {
        isGone = true;
        GiveUp();
        silo.Box.Layers = Seen;
        foreach (var (box, one) in dressed)
        {
            box.Layers = Seen;
            one.Node.Free();
        }

        foreach (var box in awaited.Keys.ToArray())
        {
            NoLongerAwait(box);
        }

        foreach (var (root, post, _) in buoys.Posts)
        {
            post.Layers = Seen;
            root.GetNode<MeshInstance3D>(TopAt).Layers = Seen;
            post.GetNodeOrNull("Form")?.Free();
        }

        // A post that is gone took its lamp with it.
        foreach (var (light, glass) in lamps.Values.Where(l => GodotObject.IsInstanceValid(l.Light)))
        {
            light.Free();
            glass.Free();
        }

        node.Free();
        shown?.Surfaces.Dispose();
        foreach (var made in forms.Values.Append(buoy))
        {
            made?.Dispose();
        }

        foreach (var made in new IDisposable[] { bankForm, debrisForm, metal, soot, chance, glassForm, litGlass, darkGlass })
        {
            made.Dispose();
        }

        GC.KeepAlive(shaders);
    }

    /// <summary>How a thing stands that has been put down there: along the ground, and turned so.</summary>
    private Transform3D Standing(Vector3 at, float turn)
    {
        var (_, up) = ground.DrawnSurface(at.X, at.Z);
        var right = new Basis(Vector3.Up, turn).X;
        var ahead = right.Cross(up).Normalized();
        return new Transform3D(new Basis(up.Cross(ahead), up, ahead), at - (SunkMetres * up));
    }

    private void Dress(MeshInstance3D box, CrateRecipe recipe, int id, bool isCovered)
    {
        if (dressed.TryGetValue(box, out var has))
        {
            if (has.Recipe == recipe && has.Id == id)
            {
                has.Node.GlobalTransform = Standing(box.GlobalPosition - (recipe.HeightMm / 2000f * Vector3.Up), Turn(id));
                return;
            }

            has.Node.QueueFree();
            dressed.Remove(box);
            box.Layers = Seen;
        }

        if (Ask(recipe) is not { } form)
        {
            Await(box, recipe, id, isCovered);
            return;
        }

        NoLongerAwait(box);

        var one = new Node3D { Name = $"Thing{id}" };
        form.AddTo(one, new Wear(Condition, 1 + Math.Abs(id % 997)), surface.Gathered);
        node.AddChild(one);
        one.GlobalTransform = Standing(box.GlobalPosition - (recipe.HeightMm / 2000f * Vector3.Up), Turn(id));
        box.Layers = Hidden;
        dressed[box] = (recipe, id, one);
    }

    private void Await(MeshInstance3D box, CrateRecipe recipe, int id, bool isCovered)
    {
        var now = Time.GetTicksMsec();
        if (isCovered || !awaited.TryGetValue(box, out var one) || one.Id != id)
        {
            awaited[box] = one = (id, now);
        }

        Show(box, AwaitedThing.ShowsBox(recipe, (now - one.Since) / 1000.0, lost.Contains(recipe)));
    }

    private void NoLongerAwait(MeshInstance3D box)
    {
        if (awaited.Remove(box))
        {
            Show(box, true);
        }
    }

    // The box and its name.
    private static void Show(MeshInstance3D box, bool isSeen) => box.Layers = box.GetNode<Label3D>(LabelAt).Layers = isSeen ? Seen : Hidden;

    private static ShaderMaterial NewGlass(bool isLit)
    {
        var glass = new ShaderMaterial { Shader = WornSurfaces.ShaderAt("res://materials/land_lamp.gdshader") };
        glass.SetShaderParameter("lit", isLit);
        return glass;
    }

    /// <summary>How far a thing is turned that is drawn in its own form, in radians against the clock seen from above.</summary>
    internal static float Turn(int id) => TurnsMost * (float)(((id * 0.6180339887) % 1 * 2) - 1);

    private void DressBuoy(Node3D root, MeshInstance3D post, bool isLit)
    {
        if (buoy is null)
        {
            return;
        }

        if (post.Layers == Seen)
        {
            post.Layers = Hidden;
            var form = new Node3D { Name = "Form", Position = -post.Position };
            buoy.AddTo(form, new Wear(Condition, 5), surface.Gathered);
            post.AddChild(form);
            // The match's ball of colour is a lamp here: glass under a hood, whose light falls round the foot of the mast and nowhere else.
            root.GetNode<MeshInstance3D>(TopAt).Layers = Hidden;
            var glass = new MeshInstance3D { Name = "Glass", Mesh = glassForm, MaterialOverride = darkGlass, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            root.AddChild(glass);
            var light = new SpotLight3D
            {
                Name = "Light", LightColor = Color.FromHtml("#ff8a00"), LightEnergy = 2.4f, SpotRange = 5.5f, SpotAngle = 66, SpotAngleAttenuation = 0.8f, SpotAttenuation = 1.1f,
                Position = new Vector3(0, BuoyForm.PostMm / 1000f, 0), RotationDegrees = new Vector3(-90, 0, 0), Visible = false,
            };
            root.AddChild(light);
            lamps[post] = (light, glass);
        }

        lamps[post].Light.Visible = isLit;
        lamps[post].Glass.MaterialOverride = isLit ? litGlass : darkGlass;
    }

    /// <summary>The form of a crate or a tool, or null while it is worked out.</summary>
    private ThingSurfaces? Ask(CrateRecipe recipe)
    {
        if (!forms.TryGetValue(recipe, out var form))
        {
            forms[recipe] = null;
            _ = Make();
        }

        return form;

        async Task Make()
        {
            var made = await Working(() => new ThingForm(GearForm.Build(recipe), GearForm.WearPlaces(recipe), []));
            if (made is null)
            {
                lost.Add(recipe);
                return;
            }

            forms[recipe] = made;
        }
    }

    private async Task MakeBuoy()
    {
        buoy = await Working(() => new ThingForm(BuoyForm.Build(), BuoyForm.WearPlaces(), []));
        if (buoy is null)
        {
            lost.Add(nameof(buoy));
        }
    }

    /// <summary>Works a form out beside the frames and hands it to the engine; null when nobody wants it any more.</summary>
    private async Task<ThingSurfaces?> Working(Func<ThingForm> work)
    {
        try
        {
            var form = await Task.Run(work, CancellationToken.None);
            if (isGone)
            {
                return null;
            }

            var surfaces = new ThingSurfaces(form, chance);
            surfaces.ShowWet(wet);
            return surfaces;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // The box is still there.
            GD.PrintErr($"match: a thing could not be given its form: {e.GetType().Name}: {e.Message}");
            return null;
        }
    }

    private async Task MakeSilo(SiloState state)
    {
        GiveUp();
        wanted = new CancellationTokenSource();
        var given = wanted.Token;
        try
        {
            OutpostSight? sight = null;
            var surfaces = await Working(() =>
            {
                var parts = SiloForm.Build(state);
                sight = OutpostSight.Of(parts.Select(p => p.Mesh));
                return new ThingForm(parts, SiloForm.WearPlaces(state), SiloForm.Scorched(state), given);
            });
            if (given.IsCancellationRequested)
            {
                if (surfaces is null)
                {
                    lost.Add(state);
                }

                surfaces?.Dispose();
                return;
            }

            if (surfaces is null || sight is null)
            {
                // The form of another state would tell what is not so. The box does not, and the next state is tried again.
                TakeSilo();
                return;
            }

            var form = new Node3D { Name = "Silo", Position = sunk * Vector3.Down };
            surfaces.AddTo(form, new Wear(Condition, 1), surface.Gathered);
            if (state.IsCut)
            {
                soot.AddTo(form);
            }

            TakeSilo();
            stead.AddChild(form);
            shown = (state, form, surfaces, sight);
            silo.Box.Layers = Hidden;
            debris.Visible = state.IsCut;
        }
        catch (OperationCanceledException)
        {
            // Another state was told meanwhile, or the match was left.
        }
    }

    /// <summary>The match's own box is what is seen of the silo.</summary>
    private void TakeSilo()
    {
        shown?.Node.Free();
        shown?.Surfaces.Dispose();
        shown = null;
        silo.Box.Layers = Seen;
        debris.Visible = false;
    }

    private void GiveUp()
    {
        wanted?.Cancel();
        wanted?.Dispose();
        wanted = null;
    }
}
