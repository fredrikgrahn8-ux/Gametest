using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>
/// What the window has sent over between the bag and what is open beside it, and has not had the answer to. The server counts what is
/// on its way as in the bag, and the window that has not been told of it cannot: while there is any, nothing is offered or said that hangs on
/// what the bag holds (<see cref="BesideHere.TakesAll"/>, <see cref="BesideHere.Stays"/>). It moves nothing and stops nothing. Not thread-safe.
/// </summary>
public sealed class CrossingLine
{
    /// <summary>How long an answer is waited for, in milliseconds: a server that fell, or handed the player over, gives none.</summary>
    public const long SilentMs = 3_000;

    // The things on their way: into the bag with what they are, and out of it with null.
    private readonly Dictionary<int, CrateRecipe?> things = [];

    // The ore on its way: how much the bag had when it was sent, and whether the word of it has come, which has the bag behind it.
    private (bool IsOut, int Had, bool IsTold)? ore;
    private long sentAtMs = long.MinValue / 2;

    /// <summary>Whether something is on its way.</summary>
    /// <param name="nowMs">The time.</param>
    public bool IsBusy(long nowMs) => (things.Count > 0 || ore is not null) && nowMs - sentAtMs < SilentMs;

    /// <summary>The things on their way into the bag.</summary>
    /// <param name="nowMs">The time.</param>
    public IReadOnlyList<CrateRecipe> ComesOver(long nowMs) => IsBusy(nowMs) ? [.. things.OrderBy(t => t.Key).Select(t => t.Value).OfType<CrateRecipe>()] : [];

    /// <summary>These have been sent.</summary>
    /// <param name="presses">The presses.</param>
    /// <param name="sees">What the client knew then.</param>
    /// <param name="nowMs">The time.</param>
    public void Sent(IReadOnlyList<BesidePress> presses, ClientSees sees, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(presses);
        ArgumentNullException.ThrowIfNull(sees);
        if (!IsBusy(nowMs))
        {
            Clear();
        }

        var there = sees.Beside is { } beside ? GuiMatch.ThingsBeside(beside) : [];
        foreach (var press in presses)
        {
            var isOut = press.Do == (byte)BesideDo.Out;
            if (press.Thing == 0)
            {
                ore = (isOut, sees.Ore, false);
            }
            else
            {
                things[press.Thing] = isOut ? there.FirstOrDefault(t => t.Id == press.Thing)?.Recipe : null;
            }

            sentAtMs = nowMs;
        }
    }

    /// <summary>What came of ore: when it was taken the bag with it comes behind, and else none is on its way.</summary>
    /// <param name="told">What the server tells.</param>
    public void Take(Emptied told)
    {
        ArgumentNullException.ThrowIfNull(told);
        ore = told.What == (byte)EmptiedWhat.Took && ore is { } way ? way with { IsTold = true } : null;
    }

    /// <summary>What the bag holds now: a thing that has come or gone is there, and so is ore. A refusal does not say of what it is, and nothing is waited for after it.</summary>
    /// <param name="now">What the server tells.</param>
    public void Take(BackpackNow now)
    {
        ArgumentNullException.ThrowIfNull(now);
        if (now.Refusal != 0)
        {
            Clear();
            return;
        }

        var carried = (now.Carried ?? []).Select(c => c.Id).ToHashSet();
        foreach (var (id, comes) in things.ToArray())
        {
            if (carried.Contains(id) == comes is not null)
            {
                things.Remove(id);
            }
        }

        if (ore is { } way && (way.IsOut ? way.IsTold : now.Ore < way.Had))
        {
            ore = null;
        }
    }

    private void Clear()
    {
        things.Clear();
        ore = null;
    }
}
