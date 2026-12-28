using System.Globalization;
using System.Text.Json;

namespace Gametest.Rules.BotCheck;

/// <summary>
/// The owner's floors for the bot check's figures, from <c>thresholds/bot-check.json</c>. The ledger floor
/// (<c>ledgerTransfersAtLeast</c>) is optional: a file without it has no ledger floor (0). So is <c>secondsLostAtMost</c>
/// (measurement 6): without it no time lost is red.
/// </summary>
public sealed record Floors(int HandOversAtLeast, int CellMovesAtLeast, int LedgerTransfersAtLeast = 0, int? SecondsLostAtMost = null)
{
    /// <summary>No floor for any deal; one and the same, so that two floors without any are equal.</summary>
    public static IReadOnlyDictionary<string, int> NoDeals { get; } = new Dictionary<string, int>();

    /// <summary>
    /// The fewest deals booked of each kind that a run in a town must have, by the start of their keys
    /// (<see cref="LedgerCounts.DealPrefixes"/>); not in the file, but the bot check's <c>--deals-of-each-at-least</c>.
    /// </summary>
    public IReadOnlyDictionary<string, int> DealsAtLeast { get; init; } = NoDeals;

    /// <summary>The fewest falls that left a backpack, and the fewest emptyings of one, that a run with bots that fall must have; the bot check's <c>--backpacks-at-least</c>.</summary>
    public int BackpacksAtLeast { get; init; }

    /// <summary>The kinds the bots in a town deal in, a sale, a cell handed in and a cell taken out, each with the same floor.</summary>
    /// <param name="each">The fewest of each.</param>
    public static IReadOnlyDictionary<string, int> InTown(int each) =>
        new Dictionary<string, int>(StringComparer.Ordinal) { ["sell-"] = each, ["deposit-"] = each, ["withdraw-"] = each };
}

/// <summary>
/// The figures of one bot-check run besides the three counts: the hand-overs the bots saw, the cell moves in the
/// service host's log, the bots that got a <c>Welcome</c> of those started, and the rows of the ownership history.
/// The cheating bots (<paramref name="Cheaters"/>), the put-backs of them and of the honest bots, and the cheaters'
/// connected time in whole seconds (<paramref name="CheaterSeconds"/>, see <see cref="CheaterSecondsOf"/>) come from the
/// bots' records; the crates astray (<paramref name="ThingsAstray"/>, see <see cref="ThingCounts"/>) from the bots'
/// records and the ledger together.
/// </summary>
public sealed record Figures(
    int HandOvers, int CellMoves, int BotsConnected, int BotsStarted, int HistoryRows,
    int Cheaters = 0, int CheaterPutBacks = 0, int HonestPutBacks = 0, int CheaterSeconds = 0, int ThingsAstray = 0, int HandOversCarrying = 0)
{
    /// <summary>The cheating bots' time from <c>Welcome</c> to leaving, together, in whole seconds.</summary>
    public static int CheaterSecondsOf(IEnumerable<BotRecord> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        var connected = records.Where(r => r.Cheater && r.LeftAt > r.WelcomedAt).Aggregate(TimeSpan.Zero, (sum, r) => sum + (r.LeftAt - r.WelcomedAt));
        return (int)Math.Min(int.MaxValue, Math.Floor(connected.TotalSeconds));
    }
}

/// <summary>
/// The bot check's verdict. Red when a count is not zero, a bot never connected, no bot started, the history is empty,
/// or a figure is under its floor; without floors no figure is red for want of one. It is also red if no bot cheated,
/// if the cheating bots were put back fewer than <see cref="CheaterPutBacksPerSecondAtLeast"/> times a second of their
/// connected time (never at all: the server let a cheater walk), or if the honest bots were put back more than
/// <see cref="HonestPutBacksAtMost"/> times together; and if a bot whose line broke is not back where it was
/// (<see cref="BotReturns"/>). Of the crates, it is red when one is in two places, nowhere or
/// astray, and, once anything is booked, when no crate was made or none picked up.
/// </summary>
public static class Verdict
{
    /// <summary>
    /// The fewest put-backs a cheater must have in each second it is connected. A cheating bot sends a refused step every
    /// 100 ms and the server puts it back at most once every other server turn, so at most 5 a second; the live runs of
    /// batch 8 gave about 3.8. Two a second leaves room for a hand-over or a frozen server, and is far above a cheater
    /// who is put back only now and then.
    /// </summary>
    public const int CheaterPutBacksPerSecondAtLeast = 2;

    /// <summary>
    /// The most put-backs all the honest bots may have together. Honest bots walk on ground the server accepts and none was
    /// put back in the live runs of batch 8, so a put-back is a fault; two is only a margin for a hand-over or a
    /// replacement landing on the very step that was sent.
    /// </summary>
    public const int HonestPutBacksAtMost = 2;

    /// <summary>
    /// Reads the floors file. A missing file (<paramref name="json"/> null) is no floors; a malformed one throws
    /// <see cref="InvalidDataException"/> naming the problem.
    /// </summary>
    public static Floors? ParseFloors(string? json)
    {
        if (json is null)
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("The floors are not an object.");
            }

            return new Floors(
                Floor(root, "handOversAtLeast"),
                Floor(root, "cellMovesAtLeast"),
                root.TryGetProperty("ledgerTransfersAtLeast", out _) ? Floor(root, "ledgerTransfersAtLeast") : 0,
                root.TryGetProperty("secondsLostAtMost", out _) ? Floor(root, "secondsLostAtMost", 1) : null);
        }
        catch (JsonException e)
        {
            throw new InvalidDataException("The floors are not valid JSON.", e);
        }
    }

    /// <summary>
    /// The lines the bot check prints: the three counts, the figures (with <c>no floors yet</c> when there are none),
    /// the two ledger lines, the ore line (when any ore was booked), the things line, the cells line, the burned line, the saved line (when the saves were read), the line of those that came back (when any line broke), and <c>bot check: green</c> or <c>bot check: red: </c> with the reasons, joined by semicolons.
    /// </summary>
    public static IReadOnlyList<string> Lines(Counts counts, Figures figures, Floors? floors, LedgerCounts ledger, SavedCounts? saved = null, MeasurementSix? six = null, MeasurementFive? five = null, BotReturns? returns = null)
    {
        ArgumentNullException.ThrowIfNull(counts);
        ArgumentNullException.ThrowIfNull(figures);
        ArgumentNullException.ThrowIfNull(ledger);
        var reasons = Reasons(counts, figures, floors, ledger, saved, six, five, returns);
        var lines = new List<string>
        {
            Invariant($"bot check: twice {counts.Twice}, nowhere {counts.Nowhere}, stale writes {counts.StaleWrites}"),
            Invariant($"bot check: hand-overs {figures.HandOvers}, cell moves {figures.CellMoves}, bots {figures.BotsConnected}/{figures.BotsStarted}")
                + (floors is null ? ", no floors yet" : string.Empty),
            Invariant($"bot check: put-backs: cheaters {figures.CheaterPutBacks} of {figures.Cheaters} in {figures.CheaterSeconds} s, honest {figures.HonestPutBacks}"),
        };
        {
            var sum = ledger.Sum;
            lines.Add(Invariant($"bot check: ledger: transfers {sum.Transfers}, duplicates refused {ledger.Duplicates}, refused {ledger.Refused}"));
            lines.Add(Invariant($"bot check: ledger: exists {sum.Exists} = sourced {sum.Sourced} - sunk {sum.Sunk}, ") + (sum.Holds ? "holds" : "off"));
            if (ledger.Ore.Transfers > 0)
            {
                lines.Add(Invariant($"bot check: ore: exists {ledger.Ore.Exists} = sourced {ledger.Ore.Sourced} - sunk {ledger.Ore.Sunk}, ") + (ledger.Ore.Holds ? "holds" : "off"));
            }

            lines.Add(Invariant($"bot check: things: crates {ledger.ThingsMade}, picked up {ledger.ThingsPickedUp}, given {ledger.ThingsGiven}, put down {ledger.ThingsPutDown}"));
            lines.Add(Invariant($"bot check: cells: things charged {ledger.ThingsCharged}, holding {ledger.ChargeWh} Wh, in things never made {ledger.ChargeInNothing}"));
            lines.Add(Invariant(
                $"bot check: burned: {ledger.BurnedWh} Wh in {ledger.BurnLumps} lumps from {ledger.ThingsBurned} things, {ledger.ThingsRunDown} run down; charged {ledger.ChargedWh} - burned {ledger.BurnedWh}{Thrown(ledger.Flow)} = held {ledger.HeldWh} Wh{Accounts(ledger.Flow)}, ")
                + (ledger.BurnHolds ? "holds" : "off"));
            if (ledger.DealsBooked + ledger.DealsRefused > 0)
            {
                lines.Add(Invariant($"bot check: deals: booked {ledger.DealsBooked}, refused {ledger.DealsRefused}"));
            }

            if (ledger.Backpacks != (0, 0))
            {
                lines.Add(Invariant($"bot check: distress: {ledger.Backpacks.Falls} backpacks left, {ledger.Backpacks.Emptyings} times emptied"));
            }

            if (saved is not null)
            {
                lines.Add(Invariant($"bot check: saved: {saved.Players} of {figures.BotsConnected} players, by {saved.Servers} cell servers"));
            }

            if (six is not null)
            {
                lines.Add(SixLine(six, floors));
            }

            lines.Add(Invariant($"bot check: measurement 4: {figures.HandOversCarrying} of {figures.HandOvers} hand-overs carried crates"));
            if (returns is not null)
            {
                lines.Add(returns.Line());
            }

            if (five is not null)
            {
                lines.Add(StoppedFirst(five)
                    ? Invariant($"bot check: measurement 5: cell server {five.Server} frozen; woken after it was replaced, it stopped on the world's verdict before it sent a booking; {five.Booked} booked; {five.SavesTaken} saves taken")
                    : Invariant($"bot check: measurement 5: cell server {five.Server} frozen; woken after it was replaced, it sent {five.Sent} bookings, {five.Booked} booked; {five.SavesTaken} saves taken"));
            }
        }

        lines.Add(reasons.Count == 0 ? "bot check: green" : "bot check: red: " + string.Join("; ", reasons));
        return lines;
    }

    /// <summary>Whether the run is green: no reason to be red.</summary>
    public static bool IsGreen(Counts counts, Figures figures, Floors? floors, LedgerCounts ledger, SavedCounts? saved = null, MeasurementSix? six = null, MeasurementFive? five = null, BotReturns? returns = null)
    {
        ArgumentNullException.ThrowIfNull(counts);
        ArgumentNullException.ThrowIfNull(figures);
        ArgumentNullException.ThrowIfNull(ledger);
        return Reasons(counts, figures, floors, ledger, saved, six, five, returns).Count == 0;
    }

    private static List<string> Reasons(Counts counts, Figures figures, Floors? floors, LedgerCounts ledger, SavedCounts? saved, MeasurementSix? six, MeasurementFive? five, BotReturns? returns)
    {
        var reasons = new List<string>(returns?.Reasons() ?? []);
        if (counts.Twice != 0)
        {
            reasons.Add(Invariant($"twice {counts.Twice}"));
        }

        if (counts.Nowhere != 0)
        {
            reasons.Add(Invariant($"nowhere {counts.Nowhere}"));
        }

        if (counts.StaleWrites != 0)
        {
            reasons.Add(Invariant($"stale writes {counts.StaleWrites}"));
        }

        if (figures.BotsStarted == 0)
        {
            reasons.Add("no bot started");
        }
        else if (figures.BotsConnected < figures.BotsStarted)
        {
            reasons.Add(Invariant($"{figures.BotsStarted - figures.BotsConnected} of {figures.BotsStarted} bots never connected"));
        }

        if (figures.HistoryRows == 0)
        {
            reasons.Add("the ownership history is empty");
        }

        if (figures.Cheaters == 0)
        {
            reasons.Add("no cheating bot ran");
        }
        else if (figures.CheaterPutBacks == 0)
        {
            reasons.Add("the cheater was never put back");
        }
        else if (figures.CheaterPutBacks < (long)figures.CheaterSeconds * CheaterPutBacksPerSecondAtLeast)
        {
            reasons.Add(Invariant(
                $"the cheater was put back {figures.CheaterPutBacks} times in {figures.CheaterSeconds} s, fewer than {(long)figures.CheaterSeconds * CheaterPutBacksPerSecondAtLeast}"));
        }

        if (figures.HonestPutBacks > HonestPutBacksAtMost)
        {
            reasons.Add(Invariant($"honest bots put back {figures.HonestPutBacks} times, more than {HonestPutBacksAtMost}"));
        }

        if (floors is not null && figures.HandOvers < floors.HandOversAtLeast)
        {
            reasons.Add(Invariant($"hand-overs {figures.HandOvers}, under the floor handOversAtLeast {floors.HandOversAtLeast}"));
        }

        if (floors is not null && figures.CellMoves < floors.CellMovesAtLeast)
        {
            reasons.Add(Invariant($"cell moves {figures.CellMoves}, under the floor cellMovesAtLeast {floors.CellMovesAtLeast}"));
        }

        if (!ledger.Sum.Holds)
        {
            reasons.Add("ledger sum off");
        }

        if (!ledger.Ore.Holds)
        {
            reasons.Add("ore sum off");
        }

        if (ledger.OneSided != 0)
        {
            reasons.Add(Invariant($"ledger one-sided transfers {ledger.OneSided}"));
        }

        if (ledger.BalancesDiffer != 0)
        {
            reasons.Add(Invariant($"ledger balances differ {ledger.BalancesDiffer}"));
        }

        if (ledger.OutOfBounds != 0)
        {
            reasons.Add(Invariant($"ledger balances out of bounds {ledger.OutOfBounds}"));
        }

        if (ledger.Sum.Transfers == 0)
        {
            reasons.Add("ledger empty");
        }

        if (floors is not null && ledger.Sum.Transfers < floors.LedgerTransfersAtLeast)
        {
            reasons.Add(Invariant($"ledger transfers {ledger.Sum.Transfers}, under the floor ledgerTransfersAtLeast {floors.LedgerTransfersAtLeast}"));
        }

        foreach (var (kind, least) in floors?.DealsAtLeast ?? Floors.NoDeals)
        {
            var booked = ledger.DealsOfKind.GetValueOrDefault(kind);
            if (booked < least)
            {
                reasons.Add(Invariant($"deals {kind.TrimEnd('-')} booked {booked}, fewer than {least}"));
            }
        }

        if (Math.Min(ledger.Backpacks.Falls, ledger.Backpacks.Emptyings) < (floors?.BackpacksAtLeast ?? 0))
        {
            reasons.Add(Invariant($"backpacks left {ledger.Backpacks.Falls} and emptied {ledger.Backpacks.Emptyings}, fewer than {floors!.BackpacksAtLeast}"));
        }

        // The bots ask for nothing that the ledger should refuse, but the same booking twice, and that is a Duplicate.
        if (ledger.DealsRefused != 0)
        {
            reasons.Add(Invariant($"deals refused {ledger.DealsRefused}"));
        }

        // The bot check sends every booking twice on purpose, so no refused duplicate means the key was never exercised.
        if (ledger.Duplicates == 0)
        {
            reasons.Add("ledger duplicates refused 0");
        }

        if (ledger.ThingsInTwoPlaces != 0)
        {
            reasons.Add(Invariant($"things in two places {ledger.ThingsInTwoPlaces}"));
        }

        if (ledger.ThingsNowhere != 0)
        {
            reasons.Add(Invariant($"things nowhere {ledger.ThingsNowhere}"));
        }

        // No bot throws anything away, and what lies there is neither nowhere nor astray.
        if (ledger.ThingsThrownAway != 0)
        {
            reasons.Add(Invariant($"things thrown away {ledger.ThingsThrownAway}"));
        }

        if (figures.ThingsAstray != 0)
        {
            reasons.Add(Invariant($"things astray {figures.ThingsAstray}"));
        }

        if (ledger.ChargeInNothing != 0)
        {
            reasons.Add(Invariant($"charge in things never made {ledger.ChargeInNothing}"));
        }

        if (!ledger.BurnHolds)
        {
            reasons.Add("burned off");
        }

        if (ledger.ChargedWh > 0 && ledger.BurnLumps == 0)
        {
            reasons.Add("nothing burned");
        }

        if (saved is not null && saved.Players < figures.BotsConnected)
        {
            reasons.Add(Invariant($"saved {saved.Players} of {figures.BotsConnected} players"));
        }

        if (six is not null && six.Fault.Length > 0)
        {
            if (six.BotsOnIt == 0)
            {
                reasons.Add("measurement 6: no bot on the killed cell server");
            }

            if (floors?.SecondsLostAtMost is { } most && six.LongestMs > most * 1000)
            {
                reasons.Add(Invariant($"measurement 6: {MeasurementSix.Tenths(six.LongestMs)} s lost, over the floor secondsLostAtMost {most}"));
            }

            if (six.ThingsLost > 0)
            {
                reasons.Add(Invariant($"measurement 6: {six.ThingsLost} carried things lost"));
            }

            if (six.NotTold > 0)
            {
                reasons.Add(Invariant($"measurement 6: {six.NotTold} of {six.BotsOnIt} bots not told what they carry"));
            }
        }

        // The bot check always runs a crate preset, so a ledger with bookings but no crate made or none picked up is
        // red; a ledger with nothing booked at all stays the one reason "ledger empty", as in batch 19.
        var nothingBooked = ledger.Sum.Transfers == 0 && ledger.ThingsMade == 0 && ledger.ThingsPickedUp == 0;
        if (!nothingBooked && ledger.ThingsMade == 0)
        {
            reasons.Add("no crate made");
        }

        if (!nothingBooked && ledger.ThingsPickedUp == 0)
        {
            reasons.Add("no crate picked up");
        }

        if (figures.HandOvers > 0 && ledger.ThingsPickedUp > 0 && figures.HandOversCarrying == 0)
        {
            reasons.Add("no hand-over carried a crate");
        }

        if (five is not null)
        {
            if (five.Booked > 0)
            {
                reasons.Add(Invariant($"stale bookings {five.Booked}"));
            }

            if (five.SavesTaken > 0)
            {
                reasons.Add(Invariant($"stale saves {five.SavesTaken}"));
            }

            // A server that stopped on the world module's verdict before it booked anything is the fence's other way of
            // holding; a server that neither booked nor stopped left the fence untested.
            if (five.Sent == 0 && !StoppedFirst(five))
            {
                reasons.Add("measurement 5: the woken server sent nothing, so the fence was not put to the test");
            }
        }

        return reasons;
    }

    private static bool StoppedFirst(MeasurementFive five) => five.StoppedFirst && five.Sent == 0;

    private static string SixLine(MeasurementSix six, Floors? floors)
    {
        if (six.Fault.Length == 0)
        {
            return "bot check: measurement 6: no cell server was killed";
        }

        if (six.BotsOnIt == 0)
        {
            return Invariant($"bot check: measurement 6: cell server {six.Server} {six.Fault}; no bot was on it");
        }

        var most = floors?.SecondsLostAtMost is { } f ? Invariant($" (at most {f} s)") : string.Empty;
        return Invariant(
            $"bot check: measurement 6: cell server {six.Server} {six.Fault}; {six.BotsOnIt} bots on it lost median {MeasurementSix.Tenths(six.MedianMs)} s, longest {MeasurementSix.Tenths(six.LongestMs)} s{most}; carried {six.CarriedBefore} things before, {six.CarriedAfter} after, {six.ThingsLost} lost");
    }

    private static int Floor(JsonElement root, string name, int least = 0) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var floor) && floor >= least
            ? floor
            : throw new InvalidDataException($"The floors have no {name} that is a whole number of at least {least}.");

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    private static string Thrown(CellFlow flow) => flow.ThrownWh == 0 ? string.Empty : Invariant($" - thrown away {flow.ThrownWh}");

    // What the accounts hold, and what was put into them, once there is any.
    private static string Accounts(CellFlow flow) =>
        flow is { InAccountsWh: 0, HandedInWh: 0, PutInWh: 0, AstrayWh: 0 }
            ? string.Empty
            : Invariant($"; put in {flow.PutInWh}, taken out {flow.TakenOutWh}, handed in {flow.HandedInWh}, on accounts {flow.InAccountsWh}")
            + (flow.AstrayWh == 0 ? string.Empty : Invariant($", gone astray {flow.AstrayWh}"));
}
