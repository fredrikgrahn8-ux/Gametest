namespace Gametest.Generators;

/// <summary>The shape checks a built carbine passes before it is drawn.</summary>
public static class CarbineChecks
{
    /// <summary>Gaps of up to this many metres between parts that should touch are forgiven.</summary>
    public const float TouchToleranceMetres = 0.0005f;

    private static readonly string[] PartNames = ["receiver", "barrel", "stock", "grip", "magazine", "sight", "sight post"];

    /// <summary>
    /// The first check the form fails, in words, or null when it passes them all: every part is there, closed and
    /// of positive volume; every part but the sight touches the receiver; and the sight touches its post.
    /// </summary>
    public static string? FirstFailure(IReadOnlyList<Part> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        var byName = parts.ToDictionary(p => p.Name, p => p.Mesh);
        if (PartNames.FirstOrDefault(n => !byName.ContainsKey(n)) is { } missing)
        {
            return $"the form has no {missing}";
        }

        foreach (var part in parts)
        {
            if (!ShapeChecks.IsClosed(part.Mesh))
            {
                return $"the {part.Name} is not closed";
            }

            if (ShapeChecks.SignedVolume(part.Mesh) <= 0)
            {
                return $"the {part.Name} has no volume";
            }
        }

        foreach (var part in parts.Where(p => p.Name is not ("receiver" or "sight")))
        {
            if (!ShapeChecks.Touches(part.Mesh, byName["receiver"], TouchToleranceMetres))
            {
                return $"the {part.Name} does not touch the receiver";
            }
        }

        return ShapeChecks.Touches(byName["sight"], byName["sight post"], TouchToleranceMetres)
            ? null
            : "the sight does not touch the sight post";
    }
}
