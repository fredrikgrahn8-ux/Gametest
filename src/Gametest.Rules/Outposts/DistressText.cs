using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>The words of the distress signal: one line at a time, for the old screen and the log.</summary>
public static class DistressText
{
    /// <summary>Nearer to one's own backpack than this the way there is not shown any more, in metres: it is seen.</summary>
    public const int ThereMetres = 5;

    private const string OnlyTwo = "only two things go with you";

    /// <summary>The line to show now; empty when there is nothing to say.</summary>
    /// <param name="facts">What the client knows.</param>
    /// <param name="xCm">East position of the feet in centimetres.</param>
    /// <param name="zCm">South position of the feet in centimetres.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>The line.</returns>
    public static string Line(DistressFacts facts, int xCm, int zCm, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return facts.State switch
        {
            DistressState.Down => Down(facts, nowMs),
            DistressState.Called => Called(SecondsLeft(facts, nowMs)),
            _ when facts.Taken is { } taken && nowMs - taken.AtMs < DistressFacts.NewsMs => What(taken.What, facts.NoMore == BackpackFit.NoSlot),
            _ when facts.Near is { } near => Near(near),
            _ when facts.WokeAtMs is { } woke && nowMs - woke < DistressFacts.NewsMs => facts.Own is null ? "You woke in the outpost" : "You woke in the outpost. Your backpack lies where you fell",
            _ => facts.Own is { } own ? Way(own.XCm - xCm, own.ZCm - zCm) : "",
        };
    }

    private static int SecondsLeft(DistressFacts facts, long nowMs) => (int)Math.Ceiling(facts.TurnsLeft(nowMs) * TurnClock.TurnMilliseconds / 1_000.0);

    // That the hold counts, and that one wakes without a call too.
    private static string Down(DistressFacts facts, long nowMs) => facts.HoldShare(nowMs) switch
    {
        > 0 and var share => Said($"Keep holding E: calling for help, {(int)Math.Ceiling((1 - share) * DistressSignal.HoldSeconds)} s"),
        _ when facts.IsCalling(nowMs) => "Calling for help",
        _ when SecondsLeft(facts, nowMs) is > 0 and var seconds => Said($"You are down. Hold E: call for help. Awake in {seconds} s"),
        _ => "You are down. You wake soon",
    };

    private static string Called(int seconds) => seconds > 0 ? Said($"Help is on its way: {seconds} s") : "Help is on its way";

    private static string Near(BackpackNear near) => Said($"A backpack: {What(near.Ore, near.Things.Length)}. E: take what you can carry");

    // Ore stays for its weight, and for want of room only where it is the slots that stopped it.
    private static string What(Emptied told, bool isForSlots) => (EmptiedWhat)told.What switch
    {
        EmptiedWhat.Took when told.OreLeft + told.ThingsLeft > 0 => Said($"You took {What(told.Ore, told.Things)}; {What(told.OreLeft, told.ThingsLeft)} left{WhyLeft(told, isForSlots)}"),
        EmptiedWhat.Took => Said($"You took {What(told.Ore, told.Things)}; nothing is left"),
        EmptiedWhat.EnoughAlong => Said($"O{OnlyTwo[1..]}: {What(told.OreLeft, told.ThingsLeft)} {(told.ThingsLeft == 1 ? "stays" : "stay")} here"),
        EmptiedWhat.NoRoom when IsForTheLimit(told) => Said($"{(isForSlots ? "You have no room" : "It is too heavy")}, and {OnlyTwo}: {What(told.OreLeft, told.ThingsLeft)} left"),
        EmptiedWhat.NoRoom => Said($"{(isForSlots ? "You have no room for it" : "Too heavy for the backpack")}: {What(told.OreLeft, told.ThingsLeft)} left"),
        EmptiedWhat.OneAtATime => "Wait a moment, then press again",
        EmptiedWhat.SomebodyWasFirst => "Somebody else was at it first",
        _ => "There is nothing within reach",
    };

    // Why the rest of it stays; nothing where it stays for no reason.
    private static string WhyLeft(Emptied told, bool isForSlots)
    {
        string[] why = [.. IsForRoom(told) ? [isForSlots ? "you have no room" : "it is too heavy"] : Array.Empty<string>(), .. IsForTheLimit(told) ? [OnlyTwo] : Array.Empty<string>()];
        return why.Length == 0 ? "" : ": " + string.Join(", and ", why);
    }

    private static bool IsForRoom(Emptied told) => ((EmptiedStays)told.Stays).HasFlag(EmptiedStays.Room);

    private static bool IsForTheLimit(Emptied told) => ((EmptiedStays)told.Stays).HasFlag(EmptiedStays.Along);

    private static string What(int ore, int things)
    {
        var of = things == 1 ? "1 thing" : Said($"{things} things");
        return things == 0 ? Said($"{ore} ore") : ore == 0 ? of : Said($"{ore} ore and {of}");
    }

    // To the nearest ten metres, but to the metre once it is that near.
    private static string Way(int east, int south)
    {
        var metres = Cell.DistanceCm(new State(0, 0, 0), new State(east, south, 0)) / 100;
        return metres < ThereMetres ? "" : Said($"Your backpack: {(metres < 100 ? metres : (metres + 5) / 10 * 10)} m to the {Helmet.Compass(east, south)}");
    }

    private static string Said(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
