using Godot;

namespace Gametest.Client;

/// <summary>The colours of a suit's stuffs, whole and worn, and of what is fastened on them, in the order that <c>materials/suit.gdshader</c> has them.</summary>
internal sealed record SuitColours(Color[] Whole, Color[] Bared, Color[] Sewn)
{
    private const int Count = 16;

    /// <summary>A suit's colours for one person: the two are told apart by them from afar.</summary>
    public static SuitColours Of(Suit suit, Figure who)
    {
        ArgumentNullException.ThrowIfNull(suit);
        ArgumentNullException.ThrowIfNull(who);
        return who.Word == "woman"
            ? Of(["#51372f", "#6d706b", "#2b2b29", "#3b4146", "#464138", "#303335", "#585c54", "#3d3f3c", "#4b5253", "#6b6c66", "#272828", "#3a3634", "#7f7869", "#4b555a", "#7a776d", "#3c4a55"],
                ["#745347", "#83867f", "#474641", "#50565a", "#5c564a", "#4c5051", "#7d8076", "#5f615b", "#8a8b87", "#9c9c94", "#4a4a47", "#5d5650", "#948d7d", "#6f797c", "#a6a298", "#5b6973"],
                "#3a6673", "#4a423b")
            : Of(["#7b776b", "#666c6d", "#292a2a", "#44413b", "#4c524a", "#2b2a29", "#4a4f51", "#3b4347", "#4a4f50", "#66665f", "#252525", "#373432", "#4a5050", "#3b4851", "#4a504b", "#5c3a33"],
                ["#9b978a", "#7d8283", "#474641", "#5b574f", "#5e645a", "#484645", "#6c7172", "#5b6569", "#8a8b87", "#9c9c94", "#484846", "#585350", "#5e6464", "#5b6972", "#6e746d", "#7f574c"],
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
