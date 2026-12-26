using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>The look that is kept from one start to the next, and who chose it; both windows of a test match go by the same.</summary>
internal static class LookSettings
{
    private const string File = "user://look.cfg";
    private const string Section = "look";
    private const string ByHand = "hand";

    /// <summary>What is kept; null when nothing is, or nothing that can be read.</summary>
    public static LookKept? Load()
    {
        using var kept = new ConfigFile();
        return kept.Load(File) == Error.Ok && LandLooks.Of(kept.GetValue(Section, "is", "").AsString()) is { } look
            ? new(look, kept.GetValue(Section, "chosen_by", "").AsString() == ByHand ? LookBy.Hand : LookBy.Itself)
            : null;
    }

    /// <summary>Keeps it for the next start; nothing is changed by null.</summary>
    public static void Keep(LookKept? choice)
    {
        if (choice is not { } one)
        {
            return;
        }

        using var kept = new ConfigFile();
        kept.SetValue(Section, "is", LandLooks.Word(one.Look));
        kept.SetValue(Section, "chosen_by", one.By == LookBy.Hand ? ByHand : "the game");
        if (kept.Save(File) is var error and not Error.Ok)
        {
            GD.PrintErr($"match: the look could not be kept: {error}");
        }
    }
}
