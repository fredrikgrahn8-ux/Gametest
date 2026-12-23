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
    /// <summary>Reads the file.</summary>
    /// <exception cref="FormatException">It is not such a file, or says something that no suit has.</exception>
    public static SuitMeasures Read(string json)
    {
        try
        {
            using var read = JsonDocument.Parse(json);
            var root = read.RootElement;
            var hat = root.GetProperty("hat").EnumerateArray().Select(e => e.GetDouble()).ToArray();
            var found = new SuitMeasures(root.GetProperty("sole").GetDouble(), root.GetProperty("back").GetDouble(), hat[0], hat[1], hat[2]);
            return found.Sole is >= 0 and < 0.06 && found.Back is > 0.05 and < 0.6 && hat.Length == 3
                ? found
                : throw new FormatException($"no suit has soles of {found.Sole} m and a back of {found.Back} m");
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            throw new FormatException("these are no measures of a suit", e);
        }
    }
}
