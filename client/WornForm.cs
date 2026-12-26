using Gametest.Generators;
using Gametest.Logic;
using Vector3 = System.Numerics.Vector3;

namespace Gametest.Client;

/// <summary>
/// One detailed carbine and all that its wear needs to know of its form: each body with its edges, and two grids round the
/// whole, of its crevices and of the places that are touched, rubbed and sooted. It is worked out without the engine, and so on any
/// thread and on several at once; <see cref="WornSurfaces"/> hands it to the engine. The finish changes nothing here
/// but what some of the bodies are made of.
/// </summary>
internal sealed class WornForm
{
    // From this angle an edge is sharp, in degrees; and the crevices' grid: its cells and how far it looks, in metres. The
    // cells are just so big that the longest carbine has no more of them than every graphics card takes; for a longer weapon they are larger.
    internal const float CreaseDegrees = 35f;
    private const float CreviceCell = 0.0041f;
    private const float CreviceRadius = 0.012f;
    private const float MostCells = 253f;

    private WornForm(CarbineRecipe recipe, CarbineMix mix)
    {
        Mix = mix;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var size = mix.Frame.Range.As(recipe);
        Parts = mix.Frame.Assemble(size, mix.Parts, mix.Finish);
        BuildMs = clock.Elapsed.TotalMilliseconds;

        var places = mix.Frame.WornPlaces(size, mix.Parts);
        var along = Parts.SelectMany(p => Enumerable.Range(0, p.Mesh.Positions.Length / 3).Select(i => p.Mesh.Positions[3 * i])).ToArray();
        var cell = Math.Max(CreviceCell, (along.Max() - along.Min()) / MostCells);
        var slides = places.Where(p => p.Along != default).ToArray();
        var edged = new EdgedMesh[Parts.Count];
        var ways = new Vector3?[Parts.Count];
        CavityVolume? grid = null;
        Parallel.Invoke(
            () => grid = CavityVolume.Of([.. Parts.Select(p => p.Mesh)], cell, CreviceRadius),
            () => Parallel.For(0, Parts.Count, i =>
            {
                edged[i] = EdgedMesh.Of(Parts[i].Mesh, CreaseDegrees);
                ways[i] = slides.FirstOrDefault(p => p.MayReach(Parts[i].Mesh))?.Along;
            }));
        (Edged, SlidesAlong, Grid) = (edged, ways, grid!);
        // A fourth channel is only there because graphics cards want four.
        Surroundings = WearField.Of(places, Grid, null, WearCause.Handling, WearCause.Dirt, null);
        WornPlaces = WearField.Of(places, Grid, WearCause.Edges, WearCause.Hands, WearCause.MovingParts, WearCause.PowderGas);
        LeverArc = mix.Frame.LeverArc?.Invoke(mix.Frame.Layout(size));
    }

    /// <summary>What it is made of.</summary>
    public CarbineMix Mix { get; }

    /// <summary>The bodies, in the mix's finish.</summary>
    public IReadOnlyList<TargetPart> Parts { get; }

    /// <summary>Each body with its edges.</summary>
    public IReadOnlyList<EdgedMesh> Edged { get; }

    /// <summary>For each body the way that something slides on it, or null.</summary>
    public IReadOnlyList<Vector3?> SlidesAlong { get; }

    /// <summary>The cells that both fields below are in.</summary>
    public CavityVolume Grid { get; }

    /// <summary>In the grid's cells: how filled it is, what is carried against the body, and where dirt gathers.</summary>
    public byte[] Surroundings { get; }

    /// <summary>In the grid's cells: what is knocked, touched, slid on and sooted.</summary>
    public byte[] WornPlaces { get; }

    /// <summary>See <see cref="WeaponFrame.LeverArc"/>.</summary>
    public (string Body, Vector3 Middle, float Radius)? LeverArc { get; }

    /// <summary>How long <see cref="WeaponFrame.Assemble"/> took of it, in milliseconds.</summary>
    public double BuildMs { get; }

    /// <summary>Works out the weapon of a mix. A frame other than the carbine's is as large in its own range as the recipe is in the carbine's.</summary>
    /// <exception cref="CannotBeMadeException">Its parts cannot be together in these measures; the message says why.</exception>
    public static WornForm Of(CarbineRecipe recipe, CarbineMix mix) => mix.WhyNot(recipe) is { } why ? throw new CannotBeMadeException(why) : new(recipe, mix);
}

/// <summary>The parts of a weapon cannot be together in its measures; the message says why, in words such as a player reads.</summary>
internal sealed class CannotBeMadeException(string why) : InvalidOperationException(why);
