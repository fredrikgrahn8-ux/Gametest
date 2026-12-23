using Godot;

namespace Gametest.Client;

/// <summary>The colours of a suit's stuffs, whole and worn, and of what is fastened on them, in the order that <c>materials/suit.gdshader</c> has them.</summary>
internal sealed record SuitColours(Color[] Whole, Color[] Bared, Color[] Sewn)
{
    private const int Count = 16;

    /// <summary>
    /// A suit's colours for one person: the two are told apart by them from afar. What is on legs, arms, hands and neck is never pale and warm, for in a low sun that is
    /// the colour of skin, and somebody looks undressed.
    /// </summary>
    public static SuitColours Of(Suit suit, Figure who)
    {
        ArgumentNullException.ThrowIfNull(suit);
        ArgumentNullException.ThrowIfNull(who);
        return who.Word == "woman"
            ? Of(["#4a302e", "#6d706b", "#2b2b29", "#384147", "#464138", "#303335", "#545c56", "#3d3f3c", "#4b5253", "#6b6c66", "#272828", "#32363a", "#4f5f68", "#4b555a", "#56615e", "#3c4a55"],
                ["#694845", "#83867f", "#474641", "#4d585f", "#5c564a", "#4c5051", "#7a8278", "#5f615b", "#8a8b87", "#9c9c94", "#4a4a47", "#50565b", "#6a7a83", "#6f797c", "#8d9893", "#5b6973"],
                "#3a6673", "#37424a")
            : Of(["#4c5751", "#666c6d", "#292a2a", "#3a4145", "#4c524a", "#2b2a29", "#4a4f51", "#3b4347", "#4a4f50", "#66665f", "#252525", "#33353a", "#4a5050", "#3b4851", "#5a6263", "#4a302e"],
                ["#6b7871", "#7d8283", "#474641", "#50595e", "#5e645a", "#484645", "#6c7172", "#5b6569", "#8a8b87", "#9c9c94", "#484846", "#52555b", "#5e6464", "#5b6972", "#808889", "#694845"],
                "#843640", "#2f3532");
    }

    /// <summary>Gives them to a material.</summary>
    public void PutOn(ShaderMaterial material)
    {
        ArgumentNullException.ThrowIfNull(material);
        material.SetShaderParameter("whole", Whole);
        material.SetShaderParameter("bared", Bared);
        material.SetShaderParameter("sewn", Sewn);
    }

    private static SuitColours Of(string[] whole, string[] bared, string signal, string stripe)
    {
        // The mirror cloth where an edge is turned out, wire on the boots, glass in sheet, the signal colour on shells, a dark stripe in what is knitted, thread on what is mended.
        const string Mirror = "#6f7574", Glass = "#0d1211", Wire = "#7b7d78", Thread = "#8f897b";
        string[] sewn = [Mirror, stripe, stripe, stripe, stripe, Wire, Wire, stripe, Glass, Wire, Wire, stripe, stripe, Mirror, signal, Thread];
        return new(Filled(whole), Filled(bared), Filled(sewn));
    }

    private static Color[] Filled(string[] words) => [.. Enumerable.Range(0, Count).Select(i => new Color(i < words.Length ? words[i] : "#808080"))];
}
