using System.Runtime.CompilerServices;
using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Puts skin, eyes, hair and undersuit on one of the two people, and lets each of the three levels of detail be seen at its own distance: the parts near by, the
/// same with a third of the triangles, and far away one form with one surface.
/// </summary>
internal static class PersonLook
{
    // All that a person is drawn with, whatever he does and has on, is within this room.
    private static readonly Aabb Room = new(
        new Vector3(-(float)PersonLevels.HalfWide, (float)(PersonLevels.MiddleHeight - PersonLevels.HalfHigh), -(float)PersonLevels.HalfWide),
        2 * new Vector3((float)PersonLevels.HalfWide, (float)PersonLevels.HalfHigh, (float)PersonLevels.HalfWide));

    private const string Far = "Far";
    private static readonly Dictionary<string, ShaderMaterial> made = [];

    // What each part is, kept: it is asked for in every picture (ClothesWatcher), and a node's name is made anew each time that it is read.
    private static readonly ConditionalWeakTable<MeshInstance3D, string> kinds = [];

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

            ShowAt(part, kind == Far ? 2 : second ? 1 : 0);
        }
    }

    /// <summary>
    /// Lets a part of a person, or of what he has on, be seen at its level's distances and there alone. How far off it is is reckoned from the middle of its room, so all have the same: then all change together. One level begins just
    /// where the other ends, for a margin would leave a figure that is first seen there with neither.
    /// </summary>
    public static void ShowAt(MeshInstance3D part, int level)
    {
        var (from, to) = PersonLevels.Of(level);
        (part.CustomAabb, part.VisibilityRangeBegin, part.VisibilityRangeEnd) = (Room, (float)from, (float)to);
    }

    /// <summary>Whether something is worn at each of the three distances: the undersuit, or what is over it.</summary>
    public static bool IsClad(Node body)
    {
        var cloth = body.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>()
            .Where(p => p.Visible && p.Mesh is not null && kinds.GetValue(p, KindOf) is not ("Head" or "Hands" or "Hair" or "Eyes")).Select(p => p.VisibilityRangeBegin).ToHashSet();
        return Enumerable.Range(0, 3).All(level => cloth.Contains((float)PersonLevels.Of(level).From));
    }

    private static string KindOf(MeshInstance3D part) => part.Name.ToString().TrimEnd('1');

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
