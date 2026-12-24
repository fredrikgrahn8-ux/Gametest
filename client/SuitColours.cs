using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>Gives a suit's colours, which are in its file of measures, to its material.</summary>
internal static class SuitColours
{
    /// <summary>All of them, in the order that <c>materials/suit.gdshader</c> has the stuffs; see <c>tools/suits/dyes.py</c>.</summary>
    public static void PutOn(ShaderMaterial material, SuitDyes dyes)
    {
        ArgumentNullException.ThrowIfNull(material);
        ArgumentNullException.ThrowIfNull(dyes);
        material.SetShaderParameter("whole", Colours(dyes.Whole));
        material.SetShaderParameter("bared", Colours(dyes.Bared));
        material.SetShaderParameter("sewn", Colours(dyes.Sewn));
    }

    private static Color[] Colours(IReadOnlyList<string> words) => [.. words.Select(word => new Color(word))];
}
