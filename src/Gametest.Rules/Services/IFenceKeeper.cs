using System.Globalization;

namespace Gametest.Rules.Services;

/// <summary>A service module that refuses what a cell server sends under an old fencing number (concept 16.10).</summary>
public interface IFenceKeeper
{
    /// <summary>The module's own record of each cell server's newest fencing number.</summary>
    FenceBook Fences { get; }

    /// <summary>The name the module's refusals are logged under: <c>ledger</c> or <c>saving</c>.</summary>
    string FenceName { get; }
}

/// <summary>
/// A module's fence book and the log of its refusals, each logged once per server and number (the AI's first figure of
/// 20 December 2026).
/// </summary>
public sealed class FenceGuard(string name, TextWriter? log)
{
    private readonly HashSet<(int Server, long Fence)> logged = [];

    /// <summary>The name the refusals are logged under.</summary>
    public string Name { get; } = name;

    /// <summary>Writes one line to the module's log, when it has one.</summary>
    /// <param name="line">The line, without the end of line.</param>
    public void Say(string line) => log?.WriteLine(line);

    /// <summary>The fence book, fed from the partition map.</summary>
    public FenceBook Fences { get; } = new();

    /// <summary>
    /// Whether a message from the server under the number is from its running instance; when not, logs
    /// <c>&lt;name&gt;: refused &lt;what&gt; of cell server &lt;server&gt;: fencing number &lt;fence&gt; is old</c> once.
    /// </summary>
    public bool Admits(int server, long fence, string what)
    {
        if (Fences.Accepts(server, fence))
        {
            return true;
        }

        bool first;
        lock (logged)
        {
            first = logged.Add((server, fence));
        }

        if (first)
        {
            log?.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{Name}: refused {what} of cell server {server}: fencing number {fence} is old"));
        }

        return false;
    }
}
