using System.Globalization;
using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>What somebody of the bench has on over the undersuit: a suit, less the slots that are left out, and how it has fared.</summary>
/// <param name="Suit">The suit; null for the undersuit alone.</param>
/// <param name="Without">The slots that are empty.</param>
/// <param name="State">Its wear and the weather.</param>
internal sealed record Outfit(Suit? Suit, IReadOnlyCollection<GearSlot> Without, SuitState State)
{
    private const string Nothing = "none";
    private const string Lamp = "lamp";

    /// <summary>The undersuit alone.</summary>
    public static Outfit Undersuit { get; } = new(null, [], SuitState.Usual);

    /// <summary>
    /// What <c>coat,0.4,0,0.3</c> says: the suit, or none, and then how worn, wet and muddy it is, each from 0 to 1. After that can come the wind in metres a second, to
    /// the east and to the south, <c>lamp</c> for a lit lamp, and <c>-Helmet</c> and the like for a slot that is empty.
    /// </summary>
    /// <exception cref="FormatException">It says something else.</exception>
    public static Outfit Of(string said)
    {
        ArgumentNullException.ThrowIfNull(said);
        var words = said.Split(',').Where(w => w != Lamp).ToArray();
        var without = words.Where(w => w.Length > 1 && w[0] == '-' && char.IsAsciiLetter(w[1])).Select(w => Enum.Parse<GearSlot>(w[1..])).ToArray();
        var n = words.Skip(1).Where(w => !(w.Length > 1 && w[0] == '-' && char.IsAsciiLetter(w[1]))).Select(w => float.Parse(w, CultureInfo.InvariantCulture)).ToArray();
        float Number(int i, float otherwise) => i < n.Length ? n[i] : otherwise;
        var usual = SuitState.Usual;
        return new(
            words[0] == Nothing ? null : Suit.Of(words[0]), without,
            new SuitState(Number(0, usual.Wear), Number(1, usual.Wet), Number(2, usual.Mud), new Vector3(Number(3, usual.Wind.X), 0, Number(4, usual.Wind.Z))) { IsLampLit = said.Split(',').Contains(Lamp) });
    }

    /// <summary>Puts it on a body, changing what it had on already; what comes back is what it then wears. Today's figure keeps its own clothes.</summary>
    public WornSuit? PutOn(PlaceholderBody body, WornSuit? before)
    {
        ArgumentNullException.ThrowIfNull(body);
        if (!body.Who.IsPerson || (Suit is null && before is null))
        {
            return null;
        }

        var worn = before ?? WornSuit.On(body);
        worn.Wear(Suit is null ? new Dictionary<GearSlot, Suit>() : Suit.Slots.Where(s => !Without.Contains(s)).ToDictionary(s => s, _ => Suit));
        worn.State = State;
        return worn;
    }
}
