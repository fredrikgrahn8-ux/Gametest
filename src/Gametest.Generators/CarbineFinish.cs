namespace Gametest.Generators;

/// <summary>A coat of paint.</summary>
/// <param name="Colour">Its colour in sRGB, as <c>#rrggbb</c>. A strong daylight makes it look a good deal paler.</param>
/// <param name="Roughness">0 is a mirror, 0.4 satin, and 0.8 matt.</param>
public sealed record Coat(string Colour, float Roughness)
{
    /// <summary>
    /// How rough it is where hands and cloth have polished it: less than when new. If nothing is said, satin for a matt paint,
    /// and for one that is satin already two thirds of its own.
    /// </summary>
    public float Polish { get; init; } = Math.Min(0.42f, 0.67f * Roughness);

    /// <summary>What it lies on, in sRGB as <c>#rrggbb</c>: a thin rim round each chip.</summary>
    public string Primer { get; init; } = "#292827";
}

/// <summary>
/// How the steel is treated: each of the treated steels, from the barrel to the catch, is drawn towards one look, so that
/// they still differ from each other. What is polished or plated stays as it is.
/// </summary>
/// <param name="Colour">The look they are drawn towards, in sRGB as <c>#rrggbb</c>.</param>
/// <param name="Roughness">Its roughness.</param>
/// <param name="Share">How far they are drawn: 0 leaves each as it is, 1 makes them all alike.</param>
public sealed record SteelTone(string Colour, float Roughness, float Share)
{
    /// <summary>Blued and phosphated, each in its own dark shade.</summary>
    public static SteelTone Treated { get; } = new("#46484b", 0.5f, 0f);

    /// <summary>Raw and browned by heat and handling, with only oil on it.</summary>
    public static SteelTone Raw { get; } = new("#625d55", 0.6f, 0.65f);
}

/// <summary>A sort of wood, oiled.</summary>
/// <param name="Name">What it is.</param>
/// <param name="Colour">The wood between the rings' dark lines, in sRGB as <c>#rrggbb</c>.</param>
/// <param name="Ring">The dark line that ends each year's growth, and its pores.</param>
/// <param name="Fresh">The wood under its oil and its dirt, where it has been knocked.</param>
public sealed record WoodTone(string Name, string Colour, string Ring, string Fresh)
{
    /// <summary>A dark brown wood.</summary>
    public static WoodTone Walnut { get; } = new("walnut", "#4d3521", "#2a1b10", "#7f6a51");

    /// <summary>A pale one, like honey.</summary>
    public static WoodTone Ash { get; } = new("ash", "#736049", "#4e3d2a", "#9a8b74");
}

/// <summary>
/// How a carbine is finished, whatever parts it is made of: a choice of its own beside them. It says what colour each
/// <see cref="Treatment"/> has, and what the pieces that every carbine has are made of. It never changes the form.
/// </summary>
/// <param name="Key">
/// What it is called where a choice is stored, such as <c>finish-green</c>. Like a part's key it never changes and is never
/// used again: see <see cref="CarbineLibrary"/>.
/// </param>
/// <param name="Name">What it is, as it is shown, without comma or colon. It may be changed.</param>
public sealed record CarbineFinish(string Key, string Name)
{
    /// <summary>The paint on what is <see cref="Treatment.Painted"/>.</summary>
    public required Coat Paint { get; init; }

    /// <summary>
    /// The same paint's darker tone, on what is <see cref="Treatment.PaintedDark"/>: the spine is told apart from the
    /// receiver straight from the side by it.
    /// </summary>
    public required Coat Spine { get; init; }

    /// <summary>How the steel is treated.</summary>
    public SteelTone Steel { get; init; } = SteelTone.Treated;

    /// <summary>The bare steel under the paint, in sRGB as <c>#rrggbb</c>, seen where the paint is off.</summary>
    public string Bare { get; init; } = "#70706e";

    /// <summary>The colour of all moulded plastic, in sRGB as <c>#rrggbb</c>.</summary>
    public string Polymer { get; init; } = "#222325";

    /// <summary>The wood, where a part or the grip is of wood.</summary>
    public WoodTone Wood { get; init; } = WoodTone.Walnut;

    /// <summary>What the receiver's two bands are made of, and with them the trigger guard.</summary>
    public Treatment Bands { get; init; } = Treatment.Moulded;

    /// <summary>What the grip is made of.</summary>
    public Treatment Grip { get; init; } = Treatment.MouldedForTheHand;

    /// <summary>What the magazine is made of.</summary>
    public Treatment Magazine { get; init; } = Treatment.MouldedInHalves;

    /// <summary>What closes the magazine below: the same, but for the line where a mould's halves met.</summary>
    public Treatment MagazineBase => Magazine == Treatment.MouldedInHalves ? Treatment.Moulded : Magazine;

    /// <summary>Whether it is no longer offered. It can still be used, for the carbines that have it.</summary>
    public bool IsRetired { get; init; }

    /// <summary>A part's body as this finish has it: a form is made without knowing of any finish.</summary>
    public TargetPart On(TargetPart body)
    {
        ArgumentNullException.ThrowIfNull(body);
        return body.Finished switch
        {
            FinishedAs.Grip => body with { Treatment = Grip },
            FinishedAs.Magazine => body with { Treatment = Magazine },
            FinishedAs.MagazineBase => body with { Treatment = MagazineBase },
            FinishedAs.Bands => body with { Treatment = Bands },
            _ => body,
        };
    }
}
