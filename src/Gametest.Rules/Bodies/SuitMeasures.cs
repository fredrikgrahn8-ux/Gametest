using System.Text.Json;

namespace Gametest.Rules.Bodies;

/// <summary>What has to be known of a suit that is cut for one person, beside its form: from the file that is made with it.</summary>
/// <param name="Sole">How much thicker than a bare foot its soles are, in metres: the body stands so much higher.</param>
/// <param name="Back">How far out from the chest's joint what is on the back reaches, in metres.</param>
/// <param name="HatHeight">How high the hat's edge is where it goes round the head, in the middle of it, on the body as its form is bound.</param>
/// <param name="HatBack">How far back that middle is.</param>
/// <param name="HatSlope">How much the edge rises for each metre backward.</param>
public sealed record SuitMeasures(double Sole, double Back, double HatHeight, double HatBack, double HatSlope)
{
    // Less of a bend than this between the two and there is nothing for a shape to follow.
    private const double LeastBend = 5;

    // Whatever is so far out is over something else than a mouth.
    private const double MostOverMouth = 0.08;

    /// <summary>The shapes that come when its wearer's joints are bent; none in a suit that is stiff there.</summary>
    public IReadOnlyList<SuitBend> Bends { get; init; } = [];

    /// <summary>Where the lamp's pane is and which way it shines, on the body as its form is bound: x, up and ahead of each. Empty where there is no lamp.</summary>
    public IReadOnlyList<double> Lamp { get; init; } = [];

    /// <summary>The colours of its stuffs.</summary>
    public SuitDyes Dyes { get; init; } = SuitDyes.Plain;

    /// <summary>Whether what is on the head is closed all round: then neither face nor hair is there to be seen.</summary>
    public bool Sealed { get; init; }

    /// <summary>How far before the lips the front of what covers nose and mouth is, in metres; 0 where the mouth is bare.</summary>
    public double MouthOver { get; init; }

    /// <summary>Reads the file.</summary>
    /// <exception cref="FormatException">It is not such a file, or says something that no suit has.</exception>
    public static SuitMeasures Read(string json)
    {
        try
        {
            using var read = JsonDocument.Parse(json);
            var root = read.RootElement;
            var hat = root.GetProperty("hat").EnumerateArray().Select(e => e.GetDouble()).ToArray();
            var found = new SuitMeasures(root.GetProperty("sole").GetDouble(), root.GetProperty("back").GetDouble(), hat[0], hat[1], hat[2]) 
            {
                Bends = BendsIn(root), Lamp = LampIn(root), Dyes = root.TryGetProperty("dyes", out var dyes) ? SuitDyes.In(dyes) : SuitDyes.Plain,
                Sealed = root.TryGetProperty("sealed", out var closed) && closed.GetBoolean(), MouthOver = root.TryGetProperty("mouthOver", out var over) ? over.GetDouble() / 1000 : 0,
            };
            if (found.MouthOver is not (>= 0 and < MostOverMouth))
            {
                throw new FormatException($"nobody has a cloth {found.MouthOver} m before the lips");
            }

            return found.Sole is >= 0 and < 0.06 && found.Back is > 0.05 and < 0.6 && hat.Length == 3
                ? found
                : throw new FormatException($"no suit has soles of {found.Sole} m and a back of {found.Back} m");
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            throw new FormatException("these are no measures of a suit", e);
        }
    }

    private static double[] LampIn(JsonElement root)
    {
        double[] told = root.TryGetProperty("lamp", out var lamp) ? [.. lamp.EnumerateArray().Select(e => e.GetDouble())] : [];
        return told.Length is 0 or 6 ? told : throw new FormatException("a lamp has a place and a way, three numbers each");
    }

    private static SuitBend[] BendsIn(JsonElement root) => !root.TryGetProperty("bends", out var told)
        ? []
        : [.. told.EnumerateObject().Select(b =>
        {
            var bend = new SuitBend(b.Name, b.Value[0].GetDouble(), b.Value[1].GetDouble());
            return Math.Abs(bend.To - bend.From) >= LeastBend ? bend : throw new FormatException($"the shape '{b.Name}' comes at once");
        })];
}
