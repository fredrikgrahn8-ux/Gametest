using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>The words on screen for the outpost: plain values, worked out here so that every interface says the same.</summary>
public static class OutpostText
{
    /// <summary>The zone, always shown: "TOWN: no shots here" or "FREE LAND: no one comes"; empty in a world without zones.</summary>
    /// <param name="zone">The zone of the newest <see cref="You"/>, or null.</param>
    /// <returns>The line.</returns>
    public static string ZoneLine(byte? zone) => zone switch
    {
        (byte)Zone.Town => "TOWN: no shots here",
        (byte)Zone.FreeLand => "FREE LAND: no one comes",
        _ => "",
    };

    /// <summary>The zone's name in lower case, for a log: "town" or "free land"; empty for none.</summary>
    /// <param name="zone">The zone, or null.</param>
    /// <returns>The name.</returns>
    public static string ZoneName(byte? zone) => zone switch
    {
        (byte)Zone.Town => "town",
        (byte)Zone.FreeLand => "free land",
        _ => "",
    };

    /// <summary>The name on a place's box.</summary>
    /// <param name="place">The place.</param>
    /// <returns>"board", "counter", "locker" or "gate"; empty for none.</returns>
    public static string Name(OutpostPlace place) => place switch
    {
        OutpostPlace.Board => "board",
        OutpostPlace.Counter => "counter",
        OutpostPlace.Locker => "locker",
        OutpostPlace.Gate => "gate",
        _ => "",
    };

    /// <summary>What a press came to; empty for a word this client does not know.</summary>
    /// <param name="told">The server's answer.</param>
    /// <returns>The line.</returns>
    public static string Line(Told told)
    {
        ArgumentNullException.ThrowIfNull(told);
        return (ToldWhat)told.What switch
        {
            ToldWhat.NoShotsInTown => "no shots in town",
            _ => "",
        };
    }
}
