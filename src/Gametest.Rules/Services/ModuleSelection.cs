namespace Gametest.Rules.Services;

/// <summary>
/// What one service host program runs, from its <c>MODULES</c> setting: the world module, some of the service
/// modules, or (no setting) all of them.
/// </summary>
public sealed record ModuleSelection(bool World, IReadOnlyList<IServiceModule> Services)
{
    /// <summary>The name that selects the world module.</summary>
    public const string WorldName = "world";

    /// <summary>
    /// Null or empty text selects everything. Otherwise a comma-separated list of exact, case-sensitive names, each
    /// trimmed of spaces. A bad list returns null and sets <paramref name="refusal"/> to one line naming the bad item.
    /// </summary>
    public static ModuleSelection? Parse(string? text, IReadOnlyList<IServiceModule> all, out string? refusal)
    {
        ArgumentNullException.ThrowIfNull(all);
        refusal = null;
        if (string.IsNullOrEmpty(text))
        {
            return new ModuleSelection(true, all);
        }

        var known = $"known names: {WorldName}, {string.Join(", ", all.Select(m => m.Name))}";
        var world = false;
        var chosen = new List<IServiceModule>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in text.Split(',').Select(i => i.Trim()))
        {
            if (item.Length == 0)
            {
                refusal = $"MODULES has an empty item in \"{text}\"; {known}";
                return null;
            }

            if (!seen.Add(item))
            {
                refusal = $"MODULES names {item} twice; {known}";
                return null;
            }

            if (item == WorldName)
            {
                world = true;
            }
            else if (all.FirstOrDefault(m => m.Name == item) is { } module)
            {
                chosen.Add(module);
            }
            else
            {
                refusal = $"MODULES names {item}, which is not a module; {known}";
                return null;
            }
        }

        return new ModuleSelection(world, chosen);
    }

    /// <summary>The one line the service host prints at start.</summary>
    public string RunLine() =>
        $"service host runs: {string.Join(", ", (World ? [WorldName] : Array.Empty<string>()).Concat(Services.Select(m => m.Name)))}";
}
