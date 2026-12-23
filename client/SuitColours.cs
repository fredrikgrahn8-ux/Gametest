using Godot;

namespace Gametest.Client;

/// <summary>The colours of a suit's stuffs, whole and worn, and of what is sewn on them, in the order that <c>materials/suit.gdshader</c> has them.</summary>
internal sealed record SuitColours(Color[] Whole, Color[] Bared, Color[] Sewn)
{
    private const int Count = 16;

    /// <summary>A suit's colours for one person: the two are told apart by them from afar.</summary>
    public static SuitColours Of(Suit suit, Figure who)
    {
        ArgumentNullException.ThrowIfNull(suit);
        ArgumentNullException.ThrowIfNull(who);
        return who.Word == "woman"
            ? Coat(["#3e4228", "#36312a", "#342b20", "#3e3a35", "#464138", "#3a271a", "#544c3b", "#403d34", "#3c4039", "#8c7340", "#1f1d1a", "#3a2b1f", "#474039"],
                ["#69664a", "#4d4940", "#4a3e2f", "#47433c", "#5c564a", "#6d5036", "#857959", "#565143", "#85847f", "#b89d63", "#393530", "#604a35", "#5a5249"],
                "#21170f", "#3f2f26", "#8d8068")
            : Coat(["#46382b", "#302e2c", "#343022", "#413e37", "#4c524a", "#38291e", "#565346", "#3f3b36", "#3a403f", "#846b3b", "#1e1c1a", "#3c2e23", "#414a4d"],
                ["#6f5d49", "#4a4741", "#4b4535", "#48443d", "#5e645a", "#614b38", "#787461", "#544f48", "#85847f", "#b39862", "#393530", "#655241", "#566063"],
                "#1a130f", "#2f3532", "#7c796f");
    }

    /// <summary>Gives them to a material.</summary>
    public void PutOn(ShaderMaterial material)
    {
        ArgumentNullException.ThrowIfNull(material);
        material.SetShaderParameter("whole", Whole);
        material.SetShaderParameter("bared", Bared);
        material.SetShaderParameter("sewn", Sewn);
    }

    private static SuitColours Coat(string[] whole, string[] bared, string horn, string stripe, string linen)
    {
        // Horn on the coat, linen in the boots, brass on the gaiters, a dark stripe in what is woven and knitted.
        string[] sewn = [horn, horn, horn, horn, stripe, linen, "#7d6538", stripe, "#85847f", "#8c7340", linen, linen, stripe];
        return new(Filled(whole), Filled(bared), Filled(sewn));
    }

    private static Color[] Filled(string[] words) => [.. Enumerable.Range(0, Count).Select(i => new Color(i < words.Length ? words[i] : "#808080"))];
}
