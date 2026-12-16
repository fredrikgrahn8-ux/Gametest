namespace Gametest.Rules;

/// <summary>
/// The renderer measurement's words: Godot's rendering methods by name, the renderer a measurement window was
/// asked to start in, and the line that says whether Godot runs that renderer or fell back to another.
/// </summary>
public static class RendererName
{
    private const string Argument = "--rendering-method";
    private const string ArgumentWithValue = Argument + "=";
    private const string UserArgumentsStart = "--";
    private const string RequestPrefix = "--requested-renderer=";

    /// <summary>forward_plus → Forward+, mobile → Mobile, gl_compatibility → Compatibility, anything else as given.</summary>
    public static string Name(string method) => method switch
    {
        "forward_plus" => "Forward+",
        "mobile" => "Mobile",
        "gl_compatibility" => "Compatibility",
        _ => method,
    };

    /// <summary>
    /// The label line: the actual renderer with its rendering driver (vulkan, d3d12, opengl3), and the requested
    /// renderer if Godot fell back from it.
    /// </summary>
    public static string Describe(string? requested, string actual, string driver) =>
        FellBack(requested, actual)
            ? $"Renderer: {Name(actual)} ({driver}) — requested {Name(requested!)}, Godot fell back"
            : $"Renderer: {Name(actual)} ({driver})";

    /// <summary>The same for the window title, shorter.</summary>
    public static string ForTitle(string? requested, string actual) =>
        FellBack(requested, actual) ? $"{Name(actual)}, fell back from {Name(requested!)}" : Name(actual);

    /// <summary>
    /// The client argument (after <c>--</c>) that tells a measurement window which method it was started in.
    /// Godot keeps <c>--rendering-method</c> to itself (it is not in <c>OS.GetCmdlineArgs()</c>), so the
    /// request is passed again among the client's own arguments.
    /// </summary>
    public static string RequestArgument(string method) => RequestPrefix + method;

    /// <summary>The method named by <see cref="RequestArgument"/> among the client's arguments; null if none.</summary>
    public static string? Requested(IReadOnlyList<string> userArguments)
    {
        ArgumentNullException.ThrowIfNull(userArguments);
        string? requested = null;
        foreach (var arg in userArguments)
        {
            if (arg.StartsWith(RequestPrefix, StringComparison.Ordinal) && arg.Length > RequestPrefix.Length)
            {
                requested = arg[RequestPrefix.Length..];
            }
        }

        return requested;
    }

    /// <summary>The engine's arguments before <c>--</c>, without any rendering-method argument in either form.</summary>
    public static IReadOnlyList<string> WithoutRenderingMethod(IReadOnlyList<string> engineArguments)
    {
        ArgumentNullException.ThrowIfNull(engineArguments);
        var kept = new List<string>();
        for (var i = 0; i < engineArguments.Count; i++)
        {
            var arg = engineArguments[i];
            if (arg == UserArgumentsStart)
            {
                break;
            }

            if (arg == Argument)
            {
                i++;
            }
            else if (!arg.StartsWith(ArgumentWithValue, StringComparison.Ordinal))
            {
                kept.Add(arg);
            }
        }

        return kept;
    }

    private static bool FellBack(string? requested, string actual) =>
        !string.IsNullOrEmpty(requested) && requested != actual;
}
