using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>Starting a window of the renderer measurement in a given renderer.</summary>
public static class Measure
{
    private const string RenderingMethodArgument = "--rendering-method";

    /// <summary>
    /// Starts a new process of the same executable and project (the arguments before <c>--</c> are carried over,
    /// minus any <c>--rendering-method</c> argument) in <paramref name="renderingMethod"/> (<c>forward_plus</c> or
    /// <c>mobile</c>), with the measurement flag and the request repeated among the client's arguments (see
    /// <see cref="RendererName.RequestArgument"/>). Returns the process id, or 0 if it could not be started.
    /// </summary>
    public static int Start(string renderingMethod)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(renderingMethod);
        var args = new List<string>(RendererName.WithoutRenderingMethod(OS.GetCmdlineArgs()));
        args.Add(RenderingMethodArgument);
        args.Add(renderingMethod);
        args.Add("--");
        args.Add("--measure-renderer");
        args.Add(RendererName.RequestArgument(renderingMethod));
        return Math.Max(OS.CreateProcess(OS.GetExecutablePath(), [.. args]), 0);
    }
}
