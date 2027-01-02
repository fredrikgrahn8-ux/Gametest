using Gametest.Logic.Outposts;

namespace Gametest.Rules.Gui;

/// <summary>What is on the screen of one who is down and can call for help, and of the backpacks that lie where somebody fell.</summary>
public static partial class GuiNow
{
    // One lesson, whatever the seconds.
    private static readonly string StandsUp = Numbers().Replace(GuiWords.StandsUpIn(1), "#");

    // That one is down or that help comes, and when one wakes. What one loses is the state, and is still said to one who knows;
    // where one wakes is not, once it has been read.
    private static Draft OfLying(DistressHere lies)
    {
        var (title, why) = lies.Called ? (GuiWords.HelpComes, GuiWords.CallWhy) : (GuiWords.YouAreDown, lies.LeavesBackpack ? GuiWords.BackpackStaysWhy : null);
        var says = new Draft(new(GuiKind.Word, GuiPlace.Top, string.Empty, title, [GuiWords.WakesIn(lies.SecondsLeft)], why, null));
        return why is null ? says : StillSays(says, [GuiWords.WakesSoon(lies.SecondsLeft), .. Said(lies.Called ? null : GuiWords.BackpackStays)]);
    }

    // What hit and when one stands up. Both are the state, and are said however often they have been read; but known, it has room for the
    // owner's number of words and no more, and then the seconds stand alone.
    private static Draft OfLying(TrialHere lies)
    {
        var hit = GuiWords.HitBy(lies.What, lies.By);
        var whole = new GuiItem(GuiKind.Word, GuiPlace.Top, string.Empty, GuiWords.YouAreDown, Said(hit, GuiWords.StandsUpIn(lies.SecondsLeft)), null, null);
        return whole.Words <= CardWordsKnownAtMost ? new(whole)
            : new(whole with { Facts = Said(hit, GuiWords.UpIn(lies.SecondsLeft)), Learns = StandsUp }, whole);
    }

    // Nothing to press once it is called, nor while the call is on its way, nor when one wakes sooner without it.
    private static Draft? OfCall(DistressHere lies) => Call(lies) is { } card ? card with { Item = card.Item with { OverOneWhoLies = true } } : null;

    private static Draft? Call(DistressHere lies) => lies switch
    {
        { Called: true } => null,
        { HoldShare: > 0 } => Held(Card(DoKey, GuiWords.Calling, [GuiWords.KeepHolding(lies.HoldSeconds)], null, GuiDo.Call), lies.HoldShare),
        { Calling: true } => Card(string.Empty, GuiWords.Calling, [], null),
        { SecondsLeft: > DistressSignal.HelpSeconds, WasLost: true } => Held(Card(DoKey, GuiWords.CallAgain, [GuiWords.CallWasLost], GuiWords.CallWhy, GuiDo.Call), null),
        { SecondsLeft: > DistressSignal.HelpSeconds } => Held(Card(DoKey, GuiWords.CallForHelp, [GuiWords.WakesByCall], GuiWords.CallWhy, GuiDo.Call), null),
        _ => null,
    };

    private static Draft Held(Draft card, float? share) => new(card.Item with { Hold = true, Progress = share });

    private static Draft OfBackpack(BackpackHere lies) => lies.Fits
        ? Card(DoKey, GuiWords.TakeOutOfBackpack, [GuiWords.Holds(lies), GuiWords.Whose(lies)], GuiWords.TakeOutOfBackpackWhy, GuiDo.Empty)
        : Card(string.Empty, GuiWords.WhoseTitle(lies), Said(GuiWords.Holds(lies), GuiWords.WhyItStays(lies.Stays)), GuiWords.BackpackLiesWhy);
}
