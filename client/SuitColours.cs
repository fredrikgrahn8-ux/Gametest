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
            ? Coat(["#424130", "#63655d", "#2f2c26", "#45413b", "#464138", "#3a271a", "#514b3d", "#47443a", "#474d46", "#6d6b62", "#24231f", "#3a2b1f", "#5a4a3c"],
                ["#6f6c54", "#7d7e74", "#4b463d", "#504c44", "#5c564a", "#6d5036", "#857959", "#5e594b", "#85847f", "#a39f94", "#45423b", "#604a35", "#6e5e4e"],
                "#7c7a6e", "#3f2f26")
            : Coat(["#463b2f", "#5f625f", "#2b2b29", "#45423b", "#4c524a", "#38291e", "#5b584b", "#46423d", "#454c4b", "#66665f", "#232321", "#3c2e23", "#414a4d"],
                ["#6b5a49", "#787b77", "#474641", "#4f4b43", "#5e645a", "#614b38", "#787461", "#5c5750", "#85847f", "#9c9c94", "#444340", "#655241", "#566063"],
                "#76766e", "#2f3532");
    }

    /// <summary>Gives them to a material.</summary>
    public void PutOn(ShaderMaterial material)
    {
        ArgumentNullException.ThrowIfNull(material);
        material.SetShaderParameter("whole", Whole);
        material.SetShaderParameter("bared", Bared);
        material.SetShaderParameter("sewn", Sewn);
    }

    private static SuitColours Coat(string[] whole, string[] bared, string latch, string stripe)
    {
        // Latches on what is closed, a hard cap on the boots, glass in what is hard, a dark stripe in what is woven and knitted.
        const string Glass = "#0d1211", Cap = "#3d3f3b";
        string[] sewn = [latch, latch, latch, latch, stripe, Cap, latch, stripe, Glass, latch, latch, latch, stripe];
        return new(Filled(whole), Filled(bared), Filled(sewn));
    }

    private static Color[] Filled(string[] words) => [.. Enumerable.Range(0, Count).Select(i => new Color(i < words.Length ? words[i] : "#808080"))];
}
