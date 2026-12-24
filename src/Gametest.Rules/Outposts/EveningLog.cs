using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// What one evening came to, as the player's own window has been told it: each time a buoy noticed the player, when, where
/// and with how much ore, and what was sold, delivered and paid. It is put together from the server's messages alone,
/// changes nothing, and lasts as long as the window; the ledger's own word is the cells and the ore in the last lines.
/// </summary>
public sealed class EveningLog
{
    /// <summary>A noticing within this long of the last, by the same buoy or its neighbour, is still the same one. The AI's first figure of 23 December 2026.</summary>
    public const long SameWithinMs = 20_000;

    /// <summary>The most noticings shown, the latest. The AI's first figure of 23 December 2026.</summary>
    public const int MostShown = 3;

    private readonly List<string> noticed = [];
    private long? lastAtMs;
    private int soldOre;
    private int soldWh;
    private int deliveredOre;
    private int deliveredWh;

    // What the player delivered to others' orders, by taker: ore, and the cells the taker was paid.
    private readonly SortedDictionary<int, (int Ore, int Wh)> givenTo = [];

    /// <summary>How many times a buoy began to notice the player.</summary>
    public int Noticed => noticed.Count;

    /// <summary>What it came to in few numbers, for the quiet screen; null before anything was sold or delivered.</summary>
    public Gui.EveningSum? Sum => HasTraded ? new(soldOre + deliveredOre, soldWh + deliveredWh, noticed.Count, noticed.Count > 0 ? noticed[^1] + "." : null) { GivenOre = givenTo.Values.Sum(g => g.Ore) } : null;

    /// <summary>Whether anything was sold or delivered: from then on there is an evening to look back on.</summary>
    public bool HasTraded => soldOre + deliveredOre > 0 || givenTo.Count > 0;

    /// <summary>
    /// Takes the own state of a turn. When a buoy begins to notice the player, the line of it is kept and returned, such as
    /// "18:04: the valley buoy heard you, 38 m to the west of it, with 500 ore"; null when nothing began. Two buoys that
    /// notice at once, on either side of a gap in their line, are one noticing.
    /// </summary>
    /// <param name="you">The own state.</param>
    /// <param name="at">Where the player is.</param>
    /// <param name="ore">The ore it carries.</param>
    /// <param name="dayMs">The time of day.</param>
    /// <param name="nowMs">The window's own clock, in milliseconds.</param>
    /// <returns>The new line, or null.</returns>
    public string? Take(You you, State at, int ore, uint dayMs, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(you);
        if (Cell.NearestThatNotices(you.Sensors ?? [], at) is not { } by || BuoyLine.WithWorld.FirstOrDefault(b => b.Id == by.SensorId) is not { } buoy)
        {
            return null;
        }

        var goesOn = lastAtMs is { } last && nowMs - last <= SameWithinMs;
        lastAtMs = nowMs;
        if (goesOn)
        {
            return null;
        }

        var began = Noticing(buoy, (Channels)by.Channels, at, ore, dayMs);
        noticed.Add(began);
        return began;
    }

    /// <summary>Takes what came of a press: a sale and a delivery, to this player's order or another's, are added up; anything else changes nothing.</summary>
    /// <param name="told">The server's answer.</param>
    public void Take(Told told)
    {
        ArgumentNullException.ThrowIfNull(told);
        switch ((ToldWhat)told.What)
        {
            case ToldWhat.Sold:
                soldOre += told.Ore;
                soldWh += told.Wh;
                break;
            case ToldWhat.Delivered or ToldWhat.DeliveredForYou:
                deliveredOre += told.Ore;
                deliveredWh += told.Wh;
                break;
            case ToldWhat.DeliveredFor:
                var given = givenTo.GetValueOrDefault(told.Player);
                givenTo[told.Player] = (given.Ore + told.Ore, given.Wh + told.Wh);
                break;
        }
    }

    /// <summary>What the evening gave: what was delivered and sold and for how much, what the player has now, and the latest noticings.</summary>
    /// <param name="ore">The ore carried now, as the server last told.</param>
    /// <param name="cellsWh">The cells on the account now, as the server last told.</param>
    /// <returns>The lines, top to bottom; none before anything was sold or delivered.</returns>
    public IReadOnlyList<string> Lines(int ore, long cellsWh)
    {
        if (!HasTraded)
        {
            return [];
        }

        List<string> lines = ["THE EVENING SO FAR"];
        if (deliveredOre > 0)
        {
            lines.Add(Said($"the order: {deliveredOre} of {FoundryOrder.WantsOre} ore for {OutpostText.Cells(deliveredWh)}"));
        }

        lines.AddRange(givenTo.Select(g => Said($"to player {g.Key}'s order: {g.Value.Ore} ore, {OutpostText.Cells(g.Value.Wh)} to player {g.Key}")));
        if (soldOre > 0)
        {
            lines.Add(Said($"the buyer: {soldOre} ore for {OutpostText.Cells(soldWh)}"));
        }

        lines.Add(Said($"on your account: {OutpostText.Cells(cellsWh)}"));
        lines.Add(ore > 0 ? Said($"still with you: {ore} ore") : "no ore left");
        lines.Add(noticed.Count == 0 ? "no buoy noticed you" : Said($"the buoys noticed you {Times(noticed.Count)}:"));
        lines.AddRange(noticed.TakeLast(MostShown));
        return lines;
    }

    private static string Times(int count) => count switch
    {
        1 => "once",
        2 => "twice",
        _ => Said($"{count} times"),
    };

    private static string Noticing(Sensor buoy, Channels channels, State at, int ore, uint dayMs)
    {
        var verb = (channels & (Channels.Heat | Channels.Light)) != 0 ? "saw"
            : (channels & Channels.Sound) != 0 ? "heard"
            : "felt";
        var metres = (Cell.DistanceCm(at, new State(buoy.XCm, buoy.ZCm, 0)) + 50) / 100;
        var side = Helmet.Compass(at.XCm - buoy.XCm, at.ZCm - buoy.ZCm);
        var with = ore > 0 ? Said($"with {ore} ore") : "with no ore";
        return Said($"{DayClock.Face(dayMs)}: {SensorText.Name(buoy.Id)} {verb} you, {metres} m to the {side} of it, {with}");
    }

    private static string Said(FormattableString words) => words.ToString(CultureInfo.InvariantCulture);
}
