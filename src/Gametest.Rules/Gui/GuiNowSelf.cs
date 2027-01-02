using Gametest.Logic;
using Gametest.Logic.Things;

namespace Gametest.Rules.Gui;

/// <summary>What is on the screen about the player: what the game says for a moment, the suit, the lamp and who aims.</summary>
public static partial class GuiNow
{
    private static Draft[] OfWord(GuiState state) => state is { Word.Kind: WordKind.Down, Distress: { } lies } ? [OfLying(lies)]
        : state is { Word.Kind: WordKind.Down, Trial: { } fell } ? [OfLying(fell)]
        : state.Out == GuiOut.LoggedOut ? [new(new(GuiKind.Word, GuiPlace.Top, string.Empty, GuiWords.LoggedOut, [], null, null))]
        : SaidOver(state) is { } word && SaidOf(state, word) is { } said
        ? [StillSays(new(new(GuiKind.Word, GuiPlace.Top, string.Empty, said.Title, said.Facts, said.Why, null)), [.. GuiWords.FactsOnceKnown(word, said.Facts, WhyNoMore(state, word))])]
        : [];

    // The server counts what is on its way as in the bag, and what it says of ore is said by the same count: else the reason would be another
    // when the thing has landed.
    private static BackpackFit NoMoreOreAsTold(GuiState state) => Backpack.WhyNoMoreOre([.. Loose(state).Concat(state.ComesOver).Select(Packed.Of)], state.Ore);

    // The reason that it was said with stands for as long as the word does, whatever has been put back since.
    private static BackpackFit WhyNoMore(GuiState state, Word word) => word.NoMore ?? NoMoreOreAsTold(state);

    // In a fight a hit is told by the suit's own line, and has no place of its own.
    private static (string Title, IReadOnlyList<string> Facts, string? Why)? SaidOf(GuiState state, Word word) =>
        word.Kind == WordKind.Hit && state.InFight ? null : GuiWords.Said(word, WhyNoMore(state, word));

    // One who lies there cannot leave, and what it carried stays where it fell: neither is said over it.
    private static Word? SaidOver(GuiState state) => state is { Word: { Kind: WordKind.Silent } silent } && (state.Distress is not null || state.Trial is not null || state.Suit?.Body == BodyState.Downed)
        ? silent with { OverOneWhoLies = true }
        : state.Word;

    // Always, under what the game says for a moment, and always with how they come back: whoever does not have the keys has
    // no other key to try, and Alt is not theirs either.
    // While this window is the one that is heard there are more words than one who knows them is to be shown.
    private static Draft[] OfKeysElsewhere(GuiState state)
    {
        if (!state.KeysElsewhere)
        {
            return [];
        }

        var why = GuiWords.KeysElsewhereWhy(state.CanHandOver, state.IsHeard);
        var whole = new GuiItem(GuiKind.Word, GuiPlace.Top, string.Empty, GuiWords.KeysElsewhere, [], why, null);
        return state.IsHeard ? [new(whole with { Why = GuiWords.KeysThereSoundHere, Learns = why }, whole, Always: true)] : [new(whole, Always: true)];
    }

    // A touch of X is answered where the game speaks, under what it says; it is over in two seconds, and Alt says it any time.
    // Who has fallen since has no pace, and reads there only that one is down.
    private static Draft[] OfPace(GuiState state) => state is { PaceChanged: true, Walks: { } walks } and not { Word.Kind: WordKind.Down }
        ? [new(new(GuiKind.Word, GuiPlace.Top, string.Empty, GuiWords.Pace(walks), [], null, null))]
        : [];

    // A whole suit is worth a word only in a fight, and with Alt. "You are down" says all there is to say of the suit
    // of one who lies there and gets up again.
    private static IEnumerable<Draft> OfSuit(GuiState state, bool more)
    {
        if (state.Suit is { } suit && !(state is { Word.Kind: WordKind.Down } and ({ Distress: not null } or { Trial: not null })) && (more || state.FightIsOn || suit.Suit < Condition.Fresh.Suit || suit.Body != BodyState.Healthy))
        {
            var line = OfSelf(
                string.Empty, GuiWords.Suit(suit.Suit), FactsOf(suit, state.InFight), GuiWords.SuitWhy(suit, state.InFight), OfWhole(suit.Suit));
            line = state.InFight && suit.Stood > suit.Suit ? line with { Item = line.Item with { Pale = OfWhole(suit.Stood.Value), PaleNow = OfWhole(suit.Reaches ?? suit.Stood.Value) } } : line;
            yield return suit switch
            {
                // How many hits one still stands nobody can count in a fight.
                _ when state.InFight => line,
                { Body: BodyState.Damaged } => StillSays(line, [.. line.Item.Facts, GuiWords.OneMoreHit]),
                { Body: BodyState.Healthy, Suit: <= 0 } => StillSays(line, [GuiWords.TwoMoreHits]),
                _ => line,
            };
        }

        if (state.Lamp is { } lamp)
        {
            yield return OfSelf(string.Empty, GuiWords.Lamp(lamp), [GuiWords.LampFact(lamp)], null, null);
        }

        foreach (var line in OfComrade(state, more).Concat(more ? OfOutside(state) : []))
        {
            yield return line;
        }

        foreach (var (key, does) in more ? state.OtherKeys : [])
        {
            yield return OfSelf(key, does, key == PaceKey && state.Walks is { } walks ? [GuiWords.PaceNow(walks)] : [], null, null);
        }
    }

    // How the body is, and whether it is held to the walk.
    private static string[] FactsOf(SuitNow suit, bool inFight)
    {
        var onlyWalks = inFight && suit is { OnlyWalks: true, Body: not BodyState.Downed };
        return [.. GuiWords.Body(suit.Body, inFight) is { } body ? [body] : Array.Empty<string>(), .. onlyWalks ? [GuiWords.OnlyWalks] : Array.Empty<string>()];
    }

    private static float OfWhole(double suit) => (float)Math.Clamp(suit / Condition.Fresh.Suit, 0, 1);

    private static Draft OfSelf(string key, string title, IReadOnlyList<string> facts, string? why, float? progress) =>
        new(new(GuiKind.Self, GuiPlace.BottomLeft, key, title, facts, why, progress));

    // In a fight it goes after a while although they still aim, and Alt tells it all the same. Who takes aim for a heavy shot is told in its
    // place, for as long as they do.
    private static Draft[] OfAimedAt(GuiState state, bool more) => state.AimedAt is { } aimed && (more || !state.InFight || !aimed.Rests || aimed.TakesAim is not null) ? [OfAimedAt(aimed)] : [];

    private static Draft OfAimedAt(AimedAt aimed) => aimed.TakesAim is { } takes ? new(new(GuiKind.Notice, GuiPlace.Danger, string.Empty, GuiWords.TakesAim(takes.Place), [GuiWords.Tenths(takes.SecondsLeft)], null, null)
    {
        Side = aimed.From?.Side,
    }) : new(new(
        GuiKind.Notice,
        GuiPlace.Danger,
        string.Empty,
        GuiWords.AimsAtYou,
        aimed.From is { } at ? [GuiWords.WhereAndHowFar(at.Side, at.Metres)] : [],
        GuiWords.AimsAtYouWhy,
        null)
    {
        Side = aimed.From?.Side,
    });
}
