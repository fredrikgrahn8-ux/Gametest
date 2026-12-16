using Godot;

namespace Gametest.Client;

/// <summary>Starting a window of the renderer measurement in a given renderer.</summary>
public static class Measure
{
    private const string RenderingMethodArgument = "--rendering-method";

    /// <summary>
    /// Starts a new process of the same executable and project (the arguments before <c>--</c> are carried over,
    /// minus any <c>--rendering-method</c> pair) in <paramref name="renderingMethod"/> (<c>forward_plus</c> or
    /// <c>mobile</c>), with the measurement flag. Returns false if it could not be started.
    /// </summary>
    public static bool Start(string renderingMethod)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(renderingMethod);
        var args = new List<string>();
        var given = OS.GetCmdlineArgs();
        for (var i = 0; i < given.Length; i++)
        {
            var arg = given[i];
            if (arg == "--")
            {
                break;
            }

            if (arg == RenderingMethodArgument)
            {
                i++;
                continue;
            }

            args.Add(arg);
        }

        args.Add(RenderingMethodArgument);
        args.Add(renderingMethod);
        args.Add("--");
        args.Add("--measure-renderer");
        return OS.CreateProcess(OS.GetExecutablePath(), [.. args]) > 0;
    }
}
