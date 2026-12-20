namespace Gametest.Logic.Things;

/// <summary>
/// The table of the tools' abilities: the first draft, the AI's; approved as a draft by the owner on 20 December 2026;
/// not in the concept.
/// <list type="table">
/// <listheader><term>Tool (kind)</term><description>Slot 1 (key 2) / Slot 2 (key 3) / Answers</description></listheader>
/// <item><term>Breaching tool (<see cref="ThingKind.Tool"/>, 3)</term><description>Freeze the Counter / Read the Lock / the lock's countdown to an alarm</description></item>
/// <item><term>Cutting torch (<see cref="ThingKind.Torch"/>, 5)</term><description>Cool the Cut / Brace / pressure rising; a casing that binds</description></item>
/// </list>
/// </summary>
public static class ToolAbilities
{
    /// <summary>The abilities every tool has.</summary>
    public const int PerTool = 2;

    private static readonly ToolAbility[] ToolSet = [ToolAbility.FreezeTheCounter, ToolAbility.ReadTheLock];

    private static readonly ToolAbility[] TorchSet = [ToolAbility.CoolTheCut, ToolAbility.Brace];

    /// <summary>The abilities of a kind, in slot order: two for a tool, none for the rest.</summary>
    public static IReadOnlyList<ToolAbility> Of(ThingKind kind) => kind switch
    {
        ThingKind.Tool => ToolSet,
        ThingKind.Torch => TorchSet,
        _ => [],
    };

    /// <summary>The ability in slot 1 or 2 of a kind; any other slot, or a kind without abilities, gives none.</summary>
    public static ToolAbility InSlot(ThingKind kind, byte slot)
    {
        var abilities = Of(kind);
        return slot >= 1 && slot <= abilities.Count ? abilities[slot - 1] : ToolAbility.None;
    }

    /// <summary>The tool that has an ability.</summary>
    /// <param name="ability">The ability.</param>
    /// <returns><see cref="ThingKind.Tool"/> for the breaching tool's two, <see cref="ThingKind.Torch"/> for the torch's.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="ability"/> is none or not an ability.</exception>
    public static ThingKind ToolOf(ToolAbility ability) => ability switch
    {
        ToolAbility.FreezeTheCounter or ToolAbility.ReadTheLock => ThingKind.Tool,
        ToolAbility.CoolTheCut or ToolAbility.Brace => ThingKind.Torch,
        _ => throw new ArgumentOutOfRangeException(nameof(ability), ability, "not an ability of a tool"),
    };

    /// <summary>Whether a kind has abilities.</summary>
    public static bool HasAbilities(ThingKind kind) => Of(kind).Count > 0;
}
