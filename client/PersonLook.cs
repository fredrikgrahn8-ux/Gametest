using Godot;

namespace Gametest.Client;

/// <summary>
/// Puts skin, eyes, hair and undersuit on one of the two people, and lets each of the three levels of detail be seen at its own distance: the parts near by, the
/// same with a third of the triangles, and far away one form with one surface.
/// </summary>
internal static class PersonLook
{
    /// <summary>From here on the second level is seen, and from here the third: a head is then some forty and some twelve points high at 1080 lines.</summary>
    public const float NearMetres = 4.5f;
    public const float MiddleMetres = 17f;

    // So much farther away than where it comes a level goes, so that one who sways at the border does not blink.
    private const float Margin = 0.4f;

    private const string Far = "Far";
    private static readonly Dictionary<string, ShaderMaterial> made = [];

    /// <summary>Dresses the body's parts. The materials are made once for each person and shared by all who look the same.</summary>
    public static void Dress(Node body, Figure who)
    {
        foreach (var part in body.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            var name = part.Name.ToString();
            var second = name.EndsWith('1');
            var kind = second ? name[..^1] : name;
            part.MaterialOverride = Of(kind, who);
            if (kind == "Eyes")
            {
                part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            }

            (part.VisibilityRangeBegin, part.VisibilityRangeEnd) = kind == Far ? (MiddleMetres, 0) : second ? (NearMetres, MiddleMetres) : (0, NearMetres);
            (part.VisibilityRangeBeginMargin, part.VisibilityRangeEndMargin) = (kind == Far || second ? Margin : 0, kind == Far ? 0 : Margin);
        }
    }

    private static ShaderMaterial Of(string kind, Figure who)
    {
        var part = kind is "Head" or "Hands" ? "skin" : kind.ToLowerInvariant();
        var key = $"{who.Word}-{part}";
        if (made.TryGetValue(key, out var known))
        {
            return known;
        }

        var material = new ShaderMaterial { Shader = WornSurfaces.ShaderAt($"res://materials/person_{part}.gdshader") };
        void Picture(string name, string end) => material.SetShaderParameter(name, GD.Load<Texture2D>(who.File(end)));
        switch (part)
        {
            case "skin":
                Picture("colour_map", "_skin.webp");
                Picture("form_map", "_skin_form.webp");
                break;
            case "hair":
                Picture("colour_map", "_hair.webp");
                Picture("form_map", "_hair_form.webp");
                break;
            case "eyes":
                Picture("ball_map", "_eye.webp");
                break;
            default:
                break;
        }

        return made[key] = material;
    }
}
