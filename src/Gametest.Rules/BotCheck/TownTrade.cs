using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.BotCheck;

/// <summary>
/// What a bot of the bot check asks the outpost for when it is welcomed within reach of one of its places: at the counter
/// it asks to sell ore each second for ten seconds; at the bank's desk it hands in a sealed cell once and then takes a pack
/// out once. It stands at its place until <see cref="Until"/>. So the bookings with several legs, the accounts and the
/// vault are in the ledger that the bot check adds up.
/// </summary>
/// <param name="place">The place in reach where the bot was welcomed.</param>
public sealed class TownTrade(OutpostPlace place)
{
    /// <summary>When it asks first, counted from the bot's first <c>Welcome</c>: after <see cref="CrateSchedule.PickUpAt"/>, so the sealed cell is in its hands.</summary>
    public static readonly TimeSpan From = TimeSpan.FromSeconds(4);

    /// <summary>
    /// When a bot at the bank asks for a pack: so late that a trial grant (<see cref="Ledger.TrialBookings.GrantEvery"/>) has come
    /// since the welcome, and the cell server has heard of it (<see cref="Cell.ThingsAskEveryTurns"/>). Until then the trial's
    /// upkeep may have taken some of what the bot handed in, and there is no whole pack to take out.
    /// </summary>
    public static readonly TimeSpan PackAt = TimeSpan.FromSeconds(13);

    /// <summary>When it has asked for the last time and walks off.</summary>
    public static readonly TimeSpan Until = TimeSpan.FromSeconds(14);

    private static readonly TimeSpan Every = TimeSpan.FromSeconds(1);

    private TimeSpan next = From;

    /// <summary>Whether the bot trades here: it was welcomed at the counter or at the bank's desk.</summary>
    public bool Trades { get; } = place is OutpostPlace.Counter or OutpostPlace.Bank;

    /// <summary>Whether it picks up what is nearest whatever its number: at the bank, where that is the cell it hands in.</summary>
    public bool PicksUp => place == OutpostPlace.Bank;

    /// <summary>What the bot asks at <paramref name="since"/> after its <c>Welcome</c>, or null for nothing; each once.</summary>
    /// <param name="since">The time since the bot's first <c>Welcome</c>.</param>
    /// <returns>The message to send reliably.</returns>
    public IMessage? Ask(TimeSpan since)
    {
        if (!Trades || since < next || next >= Until)
        {
            return null;
        }

        if (place == OutpostPlace.Counter)
        {
            next += Every;
            return new SellOre();
        }

        var first = next == From;
        next = first ? PackAt : Until;
        return new AtBank((byte)(first ? BankAsk.Deposit : BankAsk.Pack));
    }
}
