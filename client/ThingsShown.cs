using Gametest.Generators;
using Gametest.Logic.Things;
using Godot;

namespace Gametest.Client;

/// <summary>One thing to choose on the bench: what it is, and how one who comes up to it sees it.</summary>
/// <param name="Word">Its name in the list.</param>
/// <param name="Key">Its name on the command line.</param>
/// <param name="Forms">The forms it is made of; none for today's boxes.</param>
/// <param name="Places">Where they stand: the form's number among those, and the place of the middle of its underside, in metres.</param>
internal sealed record ThingChoice(
    string Word, string Key, Func<SiloState, (IReadOnlyList<ThingPart> Parts, IReadOnlyList<WearPlace> Worn, IReadOnlyList<WearPlace> Scorched)>[] Forms, (int Form, Vector3 At)[] Places)
{
    /// <summary>Half of the ground it covers, along x and z, in metres.</summary>
    public required Vector2 Half { get; init; }

    /// <summary>How much it keeps the sky's light from the ground under it.</summary>
    public float Shade { get; init; } = 0.75f;

    /// <summary>Where the figure stands: to the side and not before the thing for one who stands at it. It faces that one.</summary>
    public required Vector3 Figure { get; init; }

    /// <summary>What the camera looks at when one stands at it.</summary>
    public required Vector3 LooksAt { get; init; }

    /// <summary>The way to where one stands, in degrees from north towards east.</summary>
    public required float From { get; init; }

    /// <summary>How far along the ground from its middle one stands.</summary>
    public required float Stands { get; init; }

    /// <summary>The place on the ground where one stands.</summary>
    public Vector3 Stand => Stands * new Vector3(Mathf.Sin(Mathf.DegToRad(From)), 0, Mathf.Cos(Mathf.DegToRad(From)));

    /// <summary>Whether it is the silo, which has states.</summary>
    public bool HasStates { get; init; }
}

/// <summary>The things on the bench, and today's plain boxes to hold them against.</summary>
internal static class ThingsShown
{
    // As CrateView and SiloView draw them today.
    private static readonly Color Plywood = new(0.78f, 0.62f, 0.40f);
    private static readonly Color Grey = new(0.45f, 0.45f, 0.45f);

    // The heavy crate of the rules, whose own name for it is not on this branch yet.
    private static readonly CrateRecipe Heavy = new(900, 400, 180, 30, 900, 2);

    private static readonly Vector3 SiloSize = new Vector3(SiloForm.WidthMm, SiloForm.HeightMm, SiloForm.DepthMm) / 1000;

    /// <summary>In the list's order.</summary>
    public static IReadOnlyList<ThingChoice> All { get; } =
    [
        new("crate", "crate", [_ => Crate(CrateRecipe.First)], [(0, default)])
        {
            Half = HalfOf(CrateRecipe.First), Figure = new(1.35f, 0, 1.3f), LooksAt = new(0.12f, 0.44f, 0.05f), From = 150, Stands = 1.85f,
        },
        new("two crates, stacked", "stack", [_ => Crate(CrateRecipe.First)], [(0, default), (0, new(0, SizeOf(CrateRecipe.First).Y, 0))])
        {
            Half = HalfOf(CrateRecipe.First), Figure = new(1.15f, 0, 1.6f), LooksAt = new(0.12f, 0.5f, 0.05f), From = 150, Stands = 1.85f,
        },
        new("heavy crate", "heavy", [_ => Crate(Heavy)], [(0, default)])
        {
            Half = HalfOf(Heavy), Figure = new(1.45f, 0, 1.3f), LooksAt = new(0.12f, 0.44f, 0.05f), From = 150, Stands = 1.95f,
        },
        new("silo", "silo", [s => (SiloForm.Build(s), SiloForm.WearPlaces(s), SiloForm.Scorched(s))], [(0, default)])
        {
            Half = new(SiloSize.X / 2, SiloSize.Z / 2), Shade = 0.5f, Figure = new(-2.1f, 0, 1.75f), LooksAt = new(-0.4f, 2.5f, 0.2f), From = 245, Stands = 5.2f, HasStates = true,
        },
        new("today's plain boxes", "today", [], [])
        {
            Half = HalfOf(CrateRecipe.First), Shade = 0, Figure = new(-0.8f, 0, 0.75f), LooksAt = new(0.3f, 1f, 0), From = 150, Stands = 3.2f,
        },
    ];

    /// <summary>Today's boxes: the crate, two of them stacked, the heavy one, and the silo behind.</summary>
    public static void AddToday(Node3D parent)
    {
        var crate = SizeOf(CrateRecipe.First);
        Box(crate, default, Plywood);
        Box(crate, new(0.9f, 0, 0.1f), Plywood);
        Box(crate, new(0.9f, crate.Y, 0.1f), Plywood);
        Box(SizeOf(Heavy), new(2, 0, 0.1f), Plywood);
        Box(SiloSize, new(2.2f, 0, 5), Grey);

        void Box(Vector3 size, Vector3 at, Color colour) => parent.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size }, Position = at + Vector3.Up * size.Y / 2, MaterialOverride = new StandardMaterial3D { AlbedoColor = colour },
        });
    }

    /// <summary>A crate's sides in metres: the width along x, the height and the depth.</summary>
    private static Vector3 SizeOf(CrateRecipe recipe)
    {
        var measures = CrateMeasures.Of(recipe);
        return new Vector3(measures.WidthMm, measures.HeightMm, measures.DepthMm) / 1000;
    }

    private static Vector2 HalfOf(CrateRecipe recipe) => new(SizeOf(recipe).X / 2, SizeOf(recipe).Z / 2);

    private static (IReadOnlyList<ThingPart>, IReadOnlyList<WearPlace>, IReadOnlyList<WearPlace>) Crate(CrateRecipe recipe) =>
        (CrateForm.Build(recipe), CrateForm.WearPlaces(recipe), []);
}
