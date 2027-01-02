using System.Globalization;
using System.Text.RegularExpressions;

namespace Gametest.PlayGuide;

/// <summary>The keys the client listens to: the [input] section of client/project.godot, and the keys its code reads by themselves.</summary>
public sealed partial class InputMap
{
    // Godot's codes of the keys that are not a letter or a digit, by the name on the owner's keyboard.
    private static readonly Dictionary<string, int> Named = new(StringComparer.Ordinal)
    {
        ["Esc"] = 4194305,
        ["Tab"] = 4194306,
        ["Shift"] = 4194325,
        ["Ctrl"] = 4194326,
        ["Alt"] = 4194328,
        ["F1"] = 4194332,
        ["F3"] = 4194334,
        ["F4"] = 4194335,
    };

    private readonly HashSet<int> keys = [];
    private readonly HashSet<int> abilities = [];
    private readonly HashSet<int> held = [];

    /// <summary>Reads the input map.</summary>
    /// <param name="project">The text of project.godot.</param>
    /// <param name="code">The text of client code that reads a key by itself, past the input map, as F4 is read in LandView.cs and N in Match.cs.</param>
    public InputMap(string project, string code = "")
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(code);
        keys.UnionWith(KeysInCode().Matches(code).Select(m => Code(m.Groups[1].Value)).Where(c => c > 0));
        var input = project.IndexOf("\n[input]", StringComparison.Ordinal);
        var end = input < 0 ? -1 : project.IndexOf("\n[", input + 1, StringComparison.Ordinal);
        foreach (Match action in Actions().Matches(input < 0 ? string.Empty : project[input..(end < 0 ? project.Length : end)]))
        {
            var codes = PhysicalKeys().Matches(action.Groups["events"].Value)
                .Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)).ToList();
            keys.UnionWith(codes);
            var name = action.Groups["name"].Value;
            if (name == "fire" || name.StartsWith("ability_", StringComparison.Ordinal))
            {
                abilities.UnionWith(codes);
            }

            if (name is "work" or "run" or "creep" || name.StartsWith("move_", StringComparison.Ordinal))
            {
                held.UnionWith(codes);
            }
        }
    }

    /// <summary>Whether the client listens to a key.</summary>
    /// <param name="key">Its name, such as "F", "2" or "F1".</param>
    /// <returns>True when it does.</returns>
    public bool Has(string key) => keys.Contains(Code(key));

    /// <summary>
    /// Whether a key can answer a countdown: the abilities of the tool in hand, and 1, the quiet screen's key for the first
    /// of them. In an open locker or bank, and with a weapon in hand, the same keys do other things (<see cref="PlayStep.Numbers"/>).
    /// </summary>
    /// <param name="key">Its name.</param>
    /// <returns>True when it is.</returns>
    public bool IsAbility(string key) => abilities.Contains(Code(key));

    /// <summary>Whether a key acts for as long as it is held, and not when it is tapped: work, run, creep and the steps.</summary>
    /// <param name="key">Its name.</param>
    /// <returns>True when it does.</returns>
    public bool IsHeld(string key) => held.Contains(Code(key));

    private static int Code(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return Named.TryGetValue(key, out var code) ? code
            : key.Length == 1 && (char.IsAsciiLetterUpper(key[0]) || char.IsAsciiDigit(key[0])) ? key[0] : -1;
    }

    [GeneratedRegex(@"^(?<name>\w+)=\{(?<events>.*?)^\}", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex Actions();

    [GeneratedRegex("\"physical_keycode\":([0-9]+)")]
    private static partial Regex PhysicalKeys();

    [GeneratedRegex(@"PhysicalKeycode: Key\.(\w+)")]
    private static partial Regex KeysInCode();
}
