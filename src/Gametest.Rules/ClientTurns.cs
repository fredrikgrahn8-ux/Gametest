namespace Gametest.Rules;

/// <summary>
/// The client's turn counter, counted in physics ticks so that it counts time: a client turn passes every
/// <see cref="TicksPerTurn"/> ticks, and a state is sent with the turn it is at. A frame that runs several ticks (a
/// hitch) advances the turn by as many whole turns as the ticks make, so a step over a hitch is credited with the time
/// it took. While held (the player not yet standing, or gliding back) ticks do not count and nothing is sent. The first
/// state goes out with the turn given at the start. Not thread-safe.
/// </summary>
public sealed class ClientTurns
{
    private int ticks;

    /// <summary>Starts at <paramref name="first"/>, the Welcome's turn, with a turn every <paramref name="ticksPerTurn"/> ticks.</summary>
    public ClientTurns(uint first, int ticksPerTurn)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ticksPerTurn);
        Next = first;
        TicksPerTurn = ticksPerTurn;
    }

    /// <summary>The physics ticks that make one client turn.</summary>
    public int TicksPerTurn { get; }

    /// <summary>The turn the next state is sent with.</summary>
    public uint Next { get; private set; }

    /// <summary>
    /// The ticks a client turn takes at <paramref name="ticksPerSecond"/> physics ticks a second and
    /// <paramref name="turnsPerSecond"/> client turns a second; the tick rate must be a whole multiple of the turn rate.
    /// </summary>
    public static int TicksPerTurnAt(int ticksPerSecond, int turnsPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(turnsPerSecond);
        if (ticksPerSecond < turnsPerSecond || ticksPerSecond % turnsPerSecond != 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ticksPerSecond), ticksPerSecond, $"must be a whole multiple of {turnsPerSecond}");
        }

        return ticksPerSecond / turnsPerSecond;
    }

    /// <summary>
    /// The next tick that is not held completes a turn, however few have gone since the last. So the first that is heard of a body in a
    /// new place is that it is there, and not a step it has already taken from it.
    /// </summary>
    public void SendNext() => ticks = TicksPerTurn - 1;

    /// <summary>One physics tick: the turn to send a state with when this tick completes a turn, else null. Held, nothing counts.</summary>
    public uint? Tick(bool held)
    {
        if (held)
        {
            return null;
        }

        if (++ticks < TicksPerTurn)
        {
            return null;
        }

        ticks = 0;
        return Next++;
    }
}
