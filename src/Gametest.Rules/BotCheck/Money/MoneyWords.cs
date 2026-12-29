using System.Globalization;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.BotCheck.Trades;

namespace Gametest.Rules.BotCheck.Money;

/// <summary>
/// The words of the page of figures, in the owner's language and in English. The ledger's reasons are plain texts where they are
/// booked, so what they are called here is a table: a reason that is not in it has no words, and the evening is red.
/// </summary>
public static class MoneyWords
{
    /// <summary>The language of the owner's page.</summary>
    public const string Swedish = "sv";

    /// <summary>The language of the text for CI and the pull request.</summary>
    public const string English = "en";

    /// <summary>The reason of the bookings that pay for the order.</summary>
    internal const string OnTheOrder = "delivered on the order";

    /// <summary>The reason of the bookings that sell to the buyer.</summary>
    internal const string AtTheCounter = "sold at the counter";

    /// <summary>The reason of the bookings of what is thrown away for good: a thing with its charge, or ore.</summary>
    internal const string ThrownAway = "thrown away";

    private const char Minus = '\u2212';

    private static readonly Dictionary<string, (string Swedish, string English)> Ways = new(StringComparer.Ordinal)
    {
        ["set aside by the foundry"] = ("Gjuteriet lade undan till uppdraget", "The foundry set aside for the order"),
        ["starting capital"] = ("Köparens kassa", "The buyer's purse"),
        ["starting kit"] = ("Bottarnas cellpack", "The bots' cell packs"),
        ["world charged"] = ("Laddat i saker när världen började", "Charged into things at the world's start"),
        ["burned"] = ("Lamporna på vägen hem", "The lamps on the way home"),
        ["handed in at the bank"] = ("Inlämnat på banken", "Handed in at the bank"),
        ["handed out at the bank"] = ("Uttaget på banken", "Handed out at the bank"),
        [OnTheOrder] = ("Lämnat på uppdraget", "Delivered on the order"),
        [AtTheCounter] = ("Sålt till köparen", "Sold to the buyer"),
        ["world filled"] = ("Fyllt i silon när världen började", "Filled into the silo at the world's start"),
        ["lost working fast"] = ("Spillt när silon tömdes fort", "Lost working fast"),
        ["lifted aboard"] = ("Lyft ur silon", "Lifted out of the silo"),
        ["fetched from the silo"] = ("Hämtat ur den öppna silon", "Fetched from the open silo"),
        ["put back in the silo"] = ("Lagt tillbaka i silon", "Put back in the silo"),
        [ThrownAway] = ("Slängt", "Thrown away"),
        ["handed out for the trial"] = ("Utdelat för ett prov", "Handed out for a trial"),
        ["left where its owner fell"] = ("Lämnat där någon föll", "Left where its owner fell"),
        ["taken from a backpack"] = ("Taget ur en ryggsäck", "Taken from a backpack"),
    };

    /// <summary>What a way is called: the reason of a booking of cells or ore.</summary>
    /// <param name="reason">The reason in the ledger.</param>
    /// <param name="language"><see cref="Swedish"/> or <see cref="English"/>.</param>
    /// <returns>The words; null for a way that has none.</returns>
    public static string? Way(string reason, string language) =>
        Ways.TryGetValue(reason, out var words) ? Say(language, words.Swedish, words.English) : null;

    /// <summary>What it is called that an account holds: for cells a row's name, for ore the words after the number.</summary>
    /// <param name="account">The account.</param>
    /// <param name="asset">Cells or ore.</param>
    /// <param name="language">The language.</param>
    /// <returns>The words, such as "I cellpacken" and "hos köparen"; null for an account that has none.</returns>
    public static string? Holds(string account, string asset, string language) => !LedgerAccount.TryParse(account, out var parsed) ? null : (asset, parsed.Kind) switch
    {
        (LedgerAssets.Cells, AccountKind.Holder) => Say(language, $"Hos spelare {parsed.Name}", $"With player {parsed.Name}"),
        (LedgerAssets.Cells, AccountKind.Thing) when !parsed.IsBackpack => Say(language, "I cellpacken", "In the cell packs"),
        (LedgerAssets.Cells, AccountKind.Order) => Say(language, "Kvar att betala för uppdraget", "Still set aside for the order"),
        (LedgerAssets.Cells, AccountKind.Actor) when parsed.Name == Buyer.Name => Say(language, "I köparens kassa", "In the buyer's purse"),
        (LedgerAssets.Cells, AccountKind.Actor) when parsed.Name == FoundryOrder.Foundry => Say(language, "I gjuteriets kassa", "In the foundry's purse"),
        (LedgerAssets.Ore, AccountKind.Holder) => Say(language, "i en ryggsäck", "in a backpack"),
        (LedgerAssets.Ore, AccountKind.Thing) when parsed.IsBackpack => Say(language, "i en ryggsäck som ligger där någon föll", "in a backpack that lies where its owner fell"),
        (LedgerAssets.Ore, AccountKind.Thing) when IsSilo(account) => Say(language, "kvar i silon", "still in the silo"),
        (LedgerAssets.Ore, AccountKind.Actor) when parsed.Name == Buyer.Name => Say(language, "hos köparen", "with the buyer"),
        (LedgerAssets.Ore, AccountKind.Actor) when parsed.Name == FoundryOrder.Foundry => Say(language, "hos gjuteriet", "with the foundry"),
        _ => null,
    };

    /// <summary>What an account is called in a sentence.</summary>
    /// <param name="account">The account.</param>
    /// <param name="language">The language.</param>
    /// <returns>The words, such as "köparen"; the ledger's own name for one that has none.</returns>
    public static string Name(string account, string language) => !LedgerAccount.TryParse(account, out var parsed) ? account : parsed.Kind switch
    {
        AccountKind.Holder => Say(language, $"spelare {parsed.Name}", $"player {parsed.Name}"),
        AccountKind.Thing when IsSilo(account) => Say(language, "silon", "the silo"),
        AccountKind.Thing when parsed.IsBackpack => Say(language, $"ryggsäck {parsed.Name}", $"backpack {parsed.Name}"),
        AccountKind.Thing => Say(language, $"cellpack {parsed.Name}", $"cell pack {parsed.Name}"),
        AccountKind.Order => Say(language, "pengarna för uppdraget", "the order's pay"),
        AccountKind.Actor when parsed.Name == Buyer.Name => Say(language, "köparen", "the buyer"),
        AccountKind.Actor when parsed.Name == FoundryOrder.Foundry => Say(language, "gjuteriet", "the foundry"),
        _ => account,
    };

    /// <summary>What an account is called as a place, such as "hos spelare 1" and "in the silo".</summary>
    /// <param name="account">The account.</param>
    /// <param name="language">The language.</param>
    /// <returns>The words.</returns>
    public static string At(string account, string language)
    {
        var isInside = LedgerAccount.TryParse(account, out var parsed) && parsed.Kind is AccountKind.Thing or AccountKind.Order;
        return $"{(isInside ? Say(language, "i", "in") : Say(language, "hos", "at"))} {Name(account, language)}";
    }

    /// <summary>What an account has, as what a sentence of it begins with: "Köparens kassa", "The ore in the silo"; for a source or a sink the ledger's own name.</summary>
    internal static string Purse(string account, string asset, string language)
    {
        if (!LedgerAccount.TryParse(account, out var parsed) || !parsed.IsHolder)
        {
            return account;
        }

        var name = Name(account, language);
        var words = (asset, parsed.Kind) switch
        {
            (LedgerAssets.Ore, _) => $"{Say(language, "malmen", "the ore")} {At(account, language)}",
            (_, AccountKind.Holder) => Say(language, $"{name}:s kassa", $"{name}'s purse"),
            (_, AccountKind.Actor) => Say(language, $"{name}s kassa", $"{name}'s purse"),
            _ => name,
        };
        return $"{char.ToUpperInvariant(words[0])}{words[1..]}";
    }

    /// <summary>What an account is called where something went astray: what comes out of a source or into a sink is from or to nowhere, with the ledger's own name for it.</summary>
    internal static string Whence(string account, string language) =>
        MoneyGates.IsSource(account) || MoneyGates.IsSink(account) ? $"{Say(language, "ingenstans", "nowhere")} ({account})" : Name(account, language);

    /// <summary>A way's words in quotation marks.</summary>
    internal static string Quoted(string way, string language) => Say(language, $"”{Way(way, language) ?? way}”", $"\"{Way(way, language) ?? way}\"");

    /// <summary>How a bot's evening ended, as what is said after its name.</summary>
    /// <param name="reason">The ending. <see cref="EndReason.Paid"/> says nothing of pay: that is read from the ledger.</param>
    /// <param name="language">The language.</param>
    /// <returns>The words.</returns>
    public static string Ending(EndReason reason, string language) => reason switch
    {
        EndReason.Paid => Say(language, "kom hem och blev av med sin malm", "came home and got rid of its ore"),
        EndReason.NotLetIn => Say(language, "släpptes aldrig in i världen", "was never let into the world"),
        EndReason.Lost => Say(language, "tappade kontakten med servern", "lost its connection to the server"),
        EndReason.NoWay => Say(language, "kom inte fram dit den skulle", "could not get to where it was going"),
        EndReason.NoTool => Say(language, "fick inte fram verktyget som arbetet kräver", "did not get the tool that the work needs"),
        EndReason.OrderIsAnothers => Say(language, "kunde inte ta uppdraget, som redan var någon annans", "could not take the order, which was another's already"),
        EndReason.SiloIsEmpty => Say(language, "fick veta att silon var tom", "was told that the silo was empty"),
        EndReason.NoSecondHand => Say(language, "stod vid lyftet, som kräver två, fick ingen hjälp inom 2 minuter och gick hem utan malm", "stood at the lift, which takes two, got no second hand within 2 minutes and went home without ore"),
        EndReason.WorkStopped => Say(language, "fick inte arbetet vid silon att gå vidare och gick hem utan malm", "could not get the work at the silo to go on and went home without ore"),
        EndReason.Down => Say(language, "föll och blev liggande", "went down and was left lying"),
        EndReason.NobodyBuys => Say(language, "kom hem, men ingen tog emot något av malmen", "came home, but nobody took any of its ore"),
        EndReason.OutOfTime => Say(language, "hann inte klart innan tiden var slut", "was not done before the time was out"),
        _ => reason.ToString(),
    };

    /// <summary>Where a bot was when its evening ended.</summary>
    /// <param name="leg">The leg.</param>
    /// <param name="language">The language.</param>
    /// <returns>The words.</returns>
    public static string Leg(Leg leg, string language) => leg switch
    {
        Trades.Leg.Town => Say(language, "i utposten, före resan", "in the outpost, before it left"),
        Trades.Leg.Out => Say(language, "på vägen ut", "on the way out"),
        Trades.Leg.Work => Say(language, "vid silon", "at the silo"),
        Trades.Leg.Home => Say(language, "på vägen hem", "on the way home"),
        Trades.Leg.Sell => Say(language, "hemma, när malmen skulle säljas", "at home, with the ore to sell"),
        _ => leg.ToString(),
    };

    /// <summary>How the silo was opened.</summary>
    /// <param name="way">The way of working.</param>
    /// <param name="language">The language.</param>
    /// <returns>The words, such as "på det säkra sättet".</returns>
    public static string OpenedBy(WorkWay way, string language) => way switch
    {
        WorkWay.Safe => Say(language, "på det säkra sättet", "the safe way"),
        WorkWay.Quiet => Say(language, "på det tysta sättet", "the quiet way"),
        WorkWay.Fast => Say(language, "på det snabba sättet", "the fast way"),
        _ => way.ToString(),
    };

    /// <summary>One of two texts.</summary>
    internal static string Say(string language, string swedish, string english) => language == Swedish ? swedish : english;

    /// <summary>Wh as cells with three decimals, so that rows add up as they are shown: 19,965 in Swedish, where a point parts thousands, and 19.965 in English. Below 0 it has its sign.</summary>
    internal static string Cells(long wh, string language)
    {
        var cells = ((decimal)wh / CellThings.WhPerCell).ToString("0.000", CultureInfo.InvariantCulture);
        return Say(language, cells.Replace('.', ',').Replace('-', Minus), cells);
    }

    /// <summary>An amount with its unit: "1.000 cell", "2.500 cells", "3 ore".</summary>
    internal static string Amount(long amount, string asset, string language) => asset == LedgerAssets.Cells
        ? $"{Cells(amount, language)} {(Math.Abs(amount) == CellThings.WhPerCell ? "cell" : Say(language, "celler", "cells"))}"
        : $"{Ore(amount, language)} {Say(language, "malm", "ore")}";

    /// <summary>A number of ore; below 0 with its sign.</summary>
    internal static string Ore(long ore, string language)
    {
        var number = ore.ToString(CultureInfo.InvariantCulture);
        return Say(language, number.Replace('-', Minus), number);
    }

    /// <summary>A time in minutes and seconds.</summary>
    internal static string Time(TimeSpan time) => string.Create(CultureInfo.InvariantCulture, $"{(int)time.TotalMinutes} min {time.Seconds} s");

    private static bool IsSilo(string account) => account == LedgerAccount.Thing(Silo.ThingId);
}
