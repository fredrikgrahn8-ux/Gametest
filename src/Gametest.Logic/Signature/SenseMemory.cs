namespace Gametest.Logic;

/// <summary>What one sensor still holds of one body: a noticed channel stays in the verdict for a while.</summary>
public sealed class SenseMemory
{
    /// <summary>A channel stays in the verdict until this many turns have passed since it was last noticed.</summary>
    public const int MemoryTurns = 20;

    private static readonly Channels[] All = [Channels.Heat, Channels.Sound, Channels.Vibration, Channels.Light];

    private readonly long[] lastNoticed = [-1, -1, -1, -1];

    /// <summary>
    /// Notes the channels noticed at a decision and returns every channel noticed within the last
    /// <see cref="MemoryTurns"/> turns, this decision included. A channel never noticed is never returned.
    /// </summary>
    /// <param name="turn">The turn of the decision; it does not go back.</param>
    /// <param name="noticedNow">The channels the sensor notices at this turn.</param>
    /// <returns>The channels still held.</returns>
    public Channels Decide(uint turn, Channels noticedNow)
    {
        var held = Channels.None;
        for (var i = 0; i < All.Length; i++)
        {
            if (noticedNow.HasFlag(All[i]))
            {
                lastNoticed[i] = turn;
            }

            if (lastNoticed[i] >= 0 && turn - lastNoticed[i] < MemoryTurns)
            {
                held |= All[i];
            }
        }

        return held;
    }
}
