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

    private readonly Node parent;
    private readonly PlaceGround ground;
    private readonly ImageTexture3D chance;
    private readonly IReadOnlyList<Shader> shaders = ThingSurfaces.Shaders();
    private readonly SemaphoreSlim working = new(1);
    private readonly List<GeometryInstance3D> earthed = [];
    private (Node3D Node, ThingSurfaces Surfaces)? silo;
    private ThingSurfaces? crate;
    private readonly List<Node3D> crates = [];
    private CancellationTokenSource? wanted;

    /// <summary>Nothing stands there before <see cref="Show"/> is done.</summary>
    public PlaceThings(Node parent, PlaceGround ground, ImageTexture3D chance) => (this.parent, this.ground, this.chance) = (parent, ground, chance);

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

            Put(made.Silo, wear);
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
        GC.KeepAlive(shaders);
    }

    private static ThingForm FormOf(string key, SiloState state, CancellationToken given)
    {
        var (parts, worn, scorched) = ThingsShown.All.First(t => t.Key == key).Forms[0](state);
        return new ThingForm(parts, worn, scorched, given);
    }

    private void Put(ThingForm form, Wear wear)
    {
        var surfaces = new ThingSurfaces(form, chance);
        var node = new Node3D { Name = "Silo", Position = (float)HighlandStead.SunkMetres * Vector3.Down, Rotation = new Vector3(0, SiloTurn, 0) };
        surfaces.AddTo(node, wear, ground.Gathered);
        Drop();
        parent.AddChild(node);
        silo = (node, surfaces);
        earthed.AddRange(node.GetChildren().OfType<GeometryInstance3D>().Zip(form.Parts).Where(p => p.Second.Treatment == ThingTreatment.Sand).Select(p => p.First));
    }

    private void Put(ThingForm form, Wear wear, List<Node3D> nodes)
    {
        crate = new ThingSurfaces(form, chance);
        foreach (var (at, i) in HighlandStead.Crates.Select((c, i) => (c, i)))
        {
            var node = new Node3D { Transform = ground.Standing(new Vector3((float)at.X, 0, (float)at.Z), (float)at.Turn) };
            crate.AddTo(node, wear with { Seed = (wear.Seed + (101 * (i + 1))) & 0xffff }, ground.Gathered);
            parent.AddChild(node);
            nodes.Add(node);
        }
    }

    private void Drop()
    {
        earthed.Clear();
        silo?.Node.Free();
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
