using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>The words of the channels panel: the strength the own signature gives on each channel and which channel gave the player away.</summary>
public static class ChannelPanel
{
    /// <summary>The lines of the panel for the own <paramref name="you"/>.</summary>
    /// <param name="you">The own state, with its signature and buoy notices.</param>
    /// <returns>One line for the pace and ground, one per channel, and "Nothing gave you away" when no channel did.</returns>
    public static IReadOnlyList<string> Lines(You you)
    {
        if (you.Signature is not { } signature)
        {
            return ["No signature yet"];
        }

        var lines = new List<string> { PaceAndGround(signature) };
        var gaveAway = false;
        AddChannel(lines, "Heat", signature.Heat, Channels.Heat, you.Sensors, ref gaveAway);
        AddChannel(lines, "Sound", signature.Sound, Channels.Sound, you.Sensors, ref gaveAway);
        AddChannel(lines, "Vibration", signature.Vibration, Channels.Vibration, you.Sensors, ref gaveAway);
        AddChannel(lines, "Light", signature.Light, Channels.Light, you.Sensors, ref gaveAway);
        if (!gaveAway)
        {
            lines.Add("Nothing gave you away");
        }

        return lines;
    }

    private static string PaceAndGround(OwnSignature signature)
    {
        var pace = (Pace)signature.Pace switch
        {
            Pace.Still => "Standing still",
            Pace.Creep => "Creeping",
            Pace.Stroll => "Walking calmly",
            Pace.Walk => "Walking",
            Pace.Run => "Running",
            _ => "Moving",
        };
        var ground = (GroundKind)signature.Ground switch
        {
            GroundKind.Firm => " on firm ground",
            GroundKind.Soft => " on soft ground",
            GroundKind.Rock => " on rock",
            GroundKind.Water => " in water",
            _ => "",
        };
        return pace + ground;
    }

    private static void AddChannel(
        List<string> lines, string label, int strength, Channels channel, SensorNotice[]? notices, ref bool gaveAway)
    {
        var line = strength == 0
            ? $"{label} 0 · gives nothing"
            : $"{label} {strength}";
        var ids = (notices ?? [])
            .Where(notice => (notice.Channels & (byte)channel) != 0)
            .Select(notice => notice.SensorId)
            .Distinct()
            .Order()
            .ToArray();
        if (ids.Length > 0)
        {
            gaveAway = true;
            line += " · gave you away to " + string.Join(" and ", ids.Select(SensorText.Name));
        }

        lines.Add(line);
    }
}
