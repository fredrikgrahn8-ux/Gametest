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

    /// <summary>Where the figure stands.</summary>
    public required Vector3 Figure { get; init; }

    /// <summary>What the camera looks at when one stands at it.</summary>
    public required Vector3 LooksAt { get; init; }

    /// <summary>The way to where one stands, in degrees from north towards east.</summary>
    public required float From { get; init; }

    /// <summary>How far along the ground from its middle one stands.</summary>
    public required float Stands { get; init; }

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

    /// <summary>In the list's order.</summary>
    public static IReadOnlyList<ThingChoice> All { get; } =
    [
        new("crate", "crate", [_ => Crate(CrateRecipe.First)], [(0, default)])
        {
            Half = new(0.25f, 0.175f), Figure = new(-0.8f, 0, 0.75f), LooksAt = new(-0.1f, 0.3f, 0), From = 205, Stands = 1.45f,
        },
        new("two crates, stacked", "stack", [_ => Crate(CrateRecipe.First)], [(0, default), (0, new(0, 0.3f, 0))])
        {
            Half = new(0.25f, 0.175f), Figure = new(-0.8f, 0, 0.75f), LooksAt = new(-0.1f, 0.42f, 0), From = 205, Stands = 1.5f,
        },
        new("heavy crate", "heavy", [_ => Crate(Heavy)], [(0, default)])
        {
            Half = new(0.45f, 0.2f), Figure = new(-1f, 0, 0.8f), LooksAt = new(-0.1f, 0.25f, 0), From = 205, Stands = 1.5f,
        },
        new("silo", "silo", [s => (SiloForm.Build(s), SiloForm.WearPlaces(s), SiloForm.Scorched(s))], [(0, default)])
        {
            Half = new(1.5f, 1.5f), Shade = 0.5f, Figure = new(-2.1f, 0, 1.75f), LooksAt = new(-0.4f, 2.5f, 0.2f), From = 245, Stands = 5.2f, HasStates = true,
        },
        new("today's plain boxes", "today", [], [])
        {
            Half = new(0.25f, 0.175f), Shade = 0, Figure = new(-0.8f, 0, 0.75f), LooksAt = new(0.3f, 1f, 0), From = 205, Stands = 3.2f,
        },
    ];

    /// <summary>Today's boxes: the crate, two of them stacked, the heavy one, and the silo behind.</summary>
    public static void AddToday(Node3D parent)
    {
        Box(new(0.5f, 0.3f, 0.35f), default, Plywood);
        Box(new(0.5f, 0.3f, 0.35f), new(0.9f, 0, 0.1f), Plywood);
        Box(new(0.5f, 0.3f, 0.35f), new(0.9f, 0.3f, 0.1f), Plywood);
        Box(new(0.9f, 0.18f, 0.4f), new(2, 0, 0.1f), Plywood);
        Box(new(3, 6, 3), new(2.2f, 0, 5), Grey);

        void Box(Vector3 size, Vector3 at, Color colour) => parent.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size }, Position = at + Vector3.Up * size.Y / 2, MaterialOverride = new StandardMaterial3D { AlbedoColor = colour },
        });
    }

    private static (IReadOnlyList<ThingPart>, IReadOnlyList<WearPlace>, IReadOnlyList<WearPlace>) Crate(CrateRecipe recipe) =>
        (CrateForm.Build(recipe), CrateForm.WearPlaces(recipe), []);
}
