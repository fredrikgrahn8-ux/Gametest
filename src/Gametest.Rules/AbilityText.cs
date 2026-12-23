using System.Globalization;
using Gametest.Logic.Things;

namespace Gametest.Rules;

/// <summary>The words for the tools' abilities, and the two rules for which keys act while working.</summary>
public static class AbilityText
{
    /// <summary>How long the bar says "used" after an ability is answered, in milliseconds: the AI's first figure of 20 December 2026.</summary>
    public const int UsedMs = 2000;

    /// <summary>The name of an ability: "Freeze the Counter", "Read the Lock", "Cool the Cut" or "Brace".</summary>
    /// <param name="ability">The ability.</param>
    /// <returns>The name.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The ability is none or not an ability.</exception>
    public static string Name(ToolAbility ability) => ability switch
    {
        ToolAbility.FreezeTheCounter => "Freeze the Counter",
        ToolAbility.ReadTheLock => "Read the Lock",
        ToolAbility.CoolTheCut => "Cool the Cut",
        ToolAbility.Brace => "Brace",
        _ => throw new ArgumentOutOfRangeException(nameof(ability), ability, "ability has no name."),
    };

    /// <summary>
    /// The bar of the tool in hand: "breaching tool · 2: Freeze the Counter · 3: Read the Lock", with ", used" after the
    /// ability whose slot was just used. Empty for no tool in hand or a kind with no abilities.
    /// </summary>
    /// <param name="inHand">The kind in the tool hand, or null.</param>
    /// <param name="usedSlot">The slot just used (1 or 2), 0 for none; another value marks nothing.</param>
    /// <returns>The bar.</returns>
    public static string Bar(ThingKind? inHand, int usedSlot)
    {
        if (inHand is not { } kind || !ToolAbilities.HasAbilities(kind))
        {
            return string.Empty;
        }

        var abilities = ToolAbilities.Of(kind);
        var text = CrateLook.Name(kind);
        for (var i = 0; i < abilities.Count; i++)
        {
            var used = usedSlot == i + 1 ? ", used" : string.Empty;
            text = string.Create(CultureInfo.InvariantCulture, $"{text} · {i + 2}: {Name(abilities[i])}{used}");
        }

        return text;
    }

    /// <summary>Whether an ability is pressed: its key, or its pad button while the work button is held (Ruling 7).</summary>
    /// <param name="keyPressed">The key went down.</param>
    /// <param name="workHeld">The work button is held.</param>
    /// <param name="padPressed">The pad button went down.</param>
    /// <returns>True when pressed.</returns>
    public static bool Pressed(bool keyPressed, bool workHeld, bool padPressed) => keyPressed || (workHeld && padPressed);

    /// <summary>Whether the backpack keys act: not while the work button is held (Ruling 7).</summary>
    /// <param name="workHeld">The work button is held.</param>
    /// <returns>True when they act.</returns>
    public static bool BackpackKeysAct(bool workHeld) => !workHeld;
}
