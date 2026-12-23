using Gametest.Generators;
using Vector3 = System.Numerics.Vector3;

namespace Gametest.Client;

/// <summary>
/// A crate or a silo and all that its wear needs to know of its form: each body with its edges and its plates, and two grids round
/// the whole. The same as <see cref="WornForm"/> is for a carbine, and as that worked out without the engine, on any thread and on
/// several at once; <see cref="ThingSurfaces"/> hands it to the engine.
/// </summary>
internal sealed class ThingForm
{
    /// <summary>Works it out.</summary>
    /// <param name="parts">The bodies.</param>
    /// <param name="places">Where use and weather wear it.</param>
    /// <param name="scorched">Where a torch has burnt it, as <see cref="WearCause.PowderGas"/>.</param>
    /// <param name="given">Gives it up between two steps: a step takes up to a fourth of a second.</param>
    public ThingForm(IReadOnlyList<ThingPart> parts, IReadOnlyList<WearPlace> places, IReadOnlyList<WearPlace> scorched, CancellationToken given = default)
    {
        given.ThrowIfCancellationRequested();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        (Parts, IsScorched) = (parts, scorched.Count > 0);
        Mesh[] meshes = [.. parts.Select(p => p.Mesh)];
        (Min, Max) = ThingGrid.BoxOf(meshes);
        var cell = ThingGrid.CellFor(Max - Min);
        var slides = places.Where(p => p.Along != default).ToArray();
        var (edged, plates, ways) = (new EdgedMesh[parts.Count], new ThingPlates[parts.Count], new Vector3?[parts.Count]);
        CavityVolume? grid = null;
        byte[]? sky = null;
        Parallel.Invoke(
            () => grid = CavityVolume.Of(meshes, cell, ThingGrid.RadiusInCells * cell),
            // The same cells, but each almost by itself: a plate is thinner than a cell and must still keep the light out.
            () =>
            {
                var alone = CavityVolume.Of(meshes, cell, 1.01f * cell);
                given.ThrowIfCancellationRequested();
                sky = SkyShare.Of(alone);
            },
            () => Parallel.For(0, parts.Count, i =>
            {
                edged[i] = EdgedMesh.Of(meshes[i], WornForm.CreaseDegrees);
                plates[i] = ThingPlates.Of(meshes[i], i);
                ways[i] = slides.FirstOrDefault(p => p.Name == parts[i].Name)?.Along;
            }));
        given.ThrowIfCancellationRequested();
        (Edged, Plates, SlidesAlong, Grid) = (edged, plates, ways, grid!);
        Surroundings = WearField.Of(places, Grid, null, WearCause.Handling, WearCause.Dirt, null);
        for (var i = 0; i < sky!.Length; i++)
        {
            Surroundings[4 * i + 3] = sky[i];
        }

        WornPlaces = WearField.Of([.. places, .. scorched], Grid, WearCause.Edges, WearCause.Hands, WearCause.MovingParts, WearCause.PowderGas);
        WorkedOutMs = clock.Elapsed.TotalMilliseconds;
    }

    /// <summary>The bodies.</summary>
    public IReadOnlyList<ThingPart> Parts { get; }

    /// <summary>The smallest box round it, in metres.</summary>
    public Vector3 Min { get; }

    /// <summary>The box's other corner.</summary>
    public Vector3 Max { get; }

    /// <summary>Each body with its edges.</summary>
    public IReadOnlyList<EdgedMesh> Edged { get; }

    /// <summary>The plates of each body.</summary>
    public IReadOnlyList<ThingPlates> Plates { get; }

    /// <summary>For each body the way that something slides on it, or null.</summary>
    public IReadOnlyList<Vector3?> SlidesAlong { get; }

    /// <summary>The grid whose cells the next two have.</summary>
    public CavityVolume Grid { get; }

    /// <summary>How filled it is round each cell, what is scuffed there, where dirt gathers, and how open it is to the sky.</summary>
    public byte[] Surroundings { get; }

    /// <summary>What is knocked, touched, slid on and burnt.</summary>
    public byte[] WornPlaces { get; }

    /// <summary>Whether a torch has been at it.</summary>
    public bool IsScorched { get; }

    /// <summary>How long it took, but for the bodies themselves, in milliseconds.</summary>
    public double WorkedOutMs { get; }

    /// <summary>What the two grids take on the graphics card, in megabytes.</summary>
    public double Megabytes => (Surroundings.Length + WornPlaces.Length) / 1e6;

    /// <summary>The number of triangles.</summary>
    public int Triangles => Parts.Sum(p => p.Mesh.Indices.Length / 3);
}
