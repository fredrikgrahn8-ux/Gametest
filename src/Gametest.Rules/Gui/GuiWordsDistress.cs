using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>The words of the call for help and of the backpacks, after the owner's yes of 24 December 2026, and of a fall where one practises.</summary>
public static partial class GuiWords
{
    /// <summary>The player is down.</summary>
    public const string YouAreDown = "You are down";

    /// <summary>The server has the call.</summary>
    public const string HelpComes = "Help is on its way";

    /// <summary>What the key does for one who is down.</summary>
    public const string CallForHelp = "Call for help";

    /// <summary>The same when the last call was lost with its server: it takes a new hold.</summary>
    public const string CallAgain = "Call again";

    /// <summary>Why once more.</summary>
    public const string CallWasLost = "the call was lost";

    /// <summary>The key is held, or the call is on its way.</summary>
    public const string Calling = "Calling for help";

    /// <summary>Who comes.</summary>
    public const string CallWhy = "A rescue drone fetches you.";

    /// <summary>What a call is good for, beside the longer count without it: "20 s later" would read as so much longer.</summary>
    public static string WakesByCall { get; } = "then " + WakesSoon(DistressSignal.HelpSeconds);

    /// <summary>What a fall costs.</summary>
    public const string BackpackStays = "your backpack stays here";

    /// <summary>The same in whole words.</summary>
    public const string BackpackStaysWhy = "Your backpack stays here, with your tools and ore.";

    /// <summary>What E does at a backpack.</summary>
    public const string TakeOutOfBackpack = "Take what you can carry";

    /// <summary>What becomes of the rest, there and in the open silo.</summary>
    public const string TakeOutOfBackpackWhy = "What does not fit stays here.";

    /// <summary>What becomes of what nobody can carry now.</summary>
    public const string BackpackLiesWhy = "What you leave lies here until someone takes it.";

    /// <summary>The way to the player's own.</summary>
    public const string YourBackpack = "Your backpack";

    /// <summary>Enough of the player's own goes along already.</summary>
    internal const string OnlyTwo = "only two things go with you";
    private const string TooHeavyForIt = "Too heavy for the backpack";

    /// <summary>What stands over another who lies there.</summary>
    /// <param name="hasCalled">Whether they are seen to have called for help.</param>
    public static string LiesThere(bool hasCalled) => hasCalled ? People.DoingText.HasCalled : "is down";

    /// <summary>When and where one who is down wakes.</summary>
    public static string WakesIn(int seconds) => seconds > 0 ? "you wake in the outpost in " + Seconds(seconds) : WakesSoon(seconds);

    /// <summary>The same for one who knows where that is.</summary>
    public static string WakesSoon(int seconds) => seconds > 0 ? "you wake in " + Seconds(seconds) : "you wake soon";

    /// <summary>When one who is down stands up where one practises.</summary>
    public static string StandsUpIn(int seconds) => seconds > 0 ? "you stand up in " + Seconds(seconds) : "you stand up soon";

    /// <summary>The same for one who knows what the seconds are to, where there is no room for all of it.</summary>
    public static string UpIn(int seconds) => seconds > 0 ? Seconds(seconds) : "soon";

    /// <summary>What one fell by, and by whom when that is known; null when the server does not know.</summary>
    public static string? HitBy(TrialHit what, byte by) => what switch
    {
        TrialHit.AimedShot => "an aimed shot" + From(by),
        TrialHit.ControlledBurst => "a controlled burst" + From(by),
        TrialHit.CoveringFire => "covering fire" + From(by),
        _ => null,
    };

    /// <summary>All are whole after a fall where one practises.</summary>
    public const string WholeAgain = "Whole again";

    /// <summary>How long the key is still to be held.</summary>
    public static string KeepHolding(int seconds) => "keep holding, " + Seconds(seconds);

    /// <summary>"450 ore, 2 things".</summary>
    public static string Holds(BackpackHere lies)
    {
        ArgumentNullException.ThrowIfNull(lies);
        return Counted(lies.Ore, lies.Things, ", ");
    }

    /// <summary>"your backpack", "Player 2's backpack".</summary>
    public static string Whose(BackpackHere lies)
    {
        ArgumentNullException.ThrowIfNull(lies);
        return (lies.IsYours ? "your" : lies.Place == 0 ? "another's" : NameOf(lies.Place) + "'s") + " backpack";
    }

    /// <summary>The same as a card's title.</summary>
    public static string WhoseTitle(BackpackHere lies) => Capital(Whose(lies));

    /// <summary>Why nothing of it can be taken, in one reason as there is room for on the card. Where two are so, it is what the ore or the first thing lacks, before that two go along.</summary>
    public static string? WhyItStays(RestStays stays) => WhyTheRestStays(stays) is [var first, ..] ? first : null;

    private static string From(byte by) => by == 0 ? string.Empty : " from " + NameOf(by);

    private static (string Title, IReadOnlyList<string> Facts, string? Why) Woke(int leftBackpack) =>
        ("You woke in the outpost", leftBackpack > 0 ? ["your backpack lies where you fell"] : [], null);

    // What came of a press at a backpack or at the open silo, or null when it has no words. Ore stays for its weight, and for
    // want of room only where it was the slots that stopped it when that was said (DistressFacts.NoMore).
    private static (string Title, IReadOnlyList<string> Facts, string? Why)? Came(Emptied? told, BackpackFit noMore)
    {
        if (told is null)
        {
            return null;
        }

        var isForSlots = noMore == BackpackFit.NoSlot;
        var (isAlong, isRoom) = (Stays(told, EmptiedStays.Along), Stays(told, EmptiedStays.Room));
        var left = Counted(told.OreLeft, told.ThingsLeft, ", ");
        IReadOnlyList<string> stays = [left + (told.ThingsLeft == 0 || told is { OreLeft: 0, ThingsLeft: 1 } ? " stays here" : " stay here")];
        return (EmptiedWhat)told.What switch
        {
            EmptiedWhat.Took when told.OreLeft + told.ThingsLeft == 0 => (Took(told), ["nothing is left"], null),
            EmptiedWhat.Took => (Took(told), [left + " left"], isAlong ? (isRoom ? (isForSlots ? "You have no room, and " : "It is too heavy, and ") + OnlyTwo : Capital(OnlyTwo)) + "." : isRoom ? (isForSlots ? "You have no room for the rest." : "The rest is too heavy.") : null),
            EmptiedWhat.EnoughAlong => (Capital(OnlyTwo), stays, null),
            EmptiedWhat.NoRoom => (isForSlots ? "You have no room for it" : TooHeavyForIt, stays, isAlong ? "And " + OnlyTwo + "." : null),
            EmptiedWhat.OneAtATime => ("Wait a moment", ["then press again"], null),
            EmptiedWhat.SomebodyWasFirst => ("Somebody else was at it first", [], null),
            _ => ("Nothing within reach", [], null),
        };
    }

    // Why a part stays, once the whole sentence is known. Things in the silo stay for no reason: what tells this there is a press for ore alone.
    private static string? WhyNotAll(Emptied? told, BackpackFit noMore) =>
        told is not { What: (byte)EmptiedWhat.Took } || told.OreLeft + told.ThingsLeft == 0 ? null
        : Stays(told, EmptiedStays.Room) ? (noMore == BackpackFit.NoSlot ? "no room for the rest" : "the rest is too heavy") : Stays(told, EmptiedStays.Along) ? "only two go along" : null;

    private static string Took(Emptied told) => "You took " + Counted(told.Ore, told.Things, " and ");

    private static bool Stays(Emptied told, EmptiedStays reason) => ((EmptiedStays)told.Stays).HasFlag(reason);

    private static string Counted(int ore, int things, string and)
    {
        var of = things == 1 ? "1 thing" : Text($"{things} things");
        return things == 0 ? LooseOre(ore) : ore == 0 ? of : LooseOre(ore) + and + of;
    }
}
