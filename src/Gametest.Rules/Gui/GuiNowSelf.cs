using Gametest.Logic;

namespace Gametest.Rules.Gui;

/// <summary>What is on the screen about the player: what the game says for a moment, the suit, the lamp and who aims.</summary>
public static partial class GuiNow
{
    private static Draft[] OfWord(GuiState state) => state.Word is { } word && GuiWords.Said(word) is { } said
        ? [new(new(GuiKind.Word, GuiPlace.Top, string.Empty, said.Title, said.Facts, said.Why, null))]
        : [];

    // Always, under what the game says for a moment. How they come back is said once: a card that is held for the player
    // says it itself.
    private static Draft[] OfKeysElsewhere(GuiState state)
    {
        var said = state is { Countdown: null, BagOpen: false, Silo.HeldForYou: true };
        return state.KeysElsewhere
            ? [new(new(GuiKind.Word, GuiPlace.Top, string.Empty, GuiWords.KeysElsewhere, [], said ? null : GuiWords.KeysElsewhereWhy(state.CanHandOver), null), AtOnce: true)]
            : [];
    }

    // A whole suit is worth a word only while someone is marked, and with Alt.
    private static IEnumerable<Draft> OfSuit(GuiState state, bool more)
    {
        if (state.Suit is { } suit && (more || suit.Suit < Condition.Fresh.Suit || suit.Body != BodyState.Healthy))
        {
            yield return OfSelf(
                string.Empty, GuiWords.Suit(suit.Suit), GuiWords.Body(suit.Body) is { } body ? [body] : [], GuiWords.SuitWhy(suit), Math.Clamp(suit.Suit / (float)Condition.Fresh.Suit, 0f, 1f));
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
            yield return OfSelf(key, does, [], null, null);
        }
    }

    private static Draft OfSelf(string key, string title, IReadOnlyList<string> facts, string? why, float? progress) =>
        new(new(GuiKind.Self, GuiPlace.BottomLeft, key, title, facts, why, progress));

    private static Draft OfAimedAt(AimedAt aimed) => new(new(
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
