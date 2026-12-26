using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.BotCheck.Trades;

/// <summary>
/// What one bot's window has been told by the server, the newest of each and nothing else: all that a bot with a trade may
/// decide from. Not thread-safe.
/// </summary>
public sealed class BotWindow
{
    private readonly List<(Protocol.Told What, DateTimeOffset At)> told = [];
    private HashSet<byte> noticing = [];
    private uint? conditionTurn;

    /// <summary>The answer to its login; null before it is let in.</summary>
    public Welcome? Welcome { get; private set; }

    /// <summary>What it carries, and why its last press for a thing was refused, if it was.</summary>
    public BackpackNow? Bag { get; private set; }

    /// <summary>What lies in its locker.</summary>
    public LockerNow? Locker { get; private set; }

    /// <summary>The buyer's price, cells and store, and the silo's ore as it is told in town.</summary>
    public OutpostNow? Outpost { get; private set; }

    /// <summary>The foundry's order, however it was told of it.</summary>
    public OrderNow? Order { get; private set; }

    /// <summary>How its work at the silo stands.</summary>
    public JobNow? Job { get; private set; }

    /// <summary>Every answer to a press at the outpost, and when it came.</summary>
    public IReadOnlyList<(Told What, DateTimeOffset At)> Told => told;

    /// <summary>How many times the server refused a step and put it back; an honest walker is never put back.</summary>
    public int PutBacks { get; private set; }

    /// <summary>How many times a sensor went from not noticing it to noticing it.</summary>
    public int Heard { get; private set; }

    /// <summary>Whether it lies down.</summary>
    public bool Down { get; private set; }

    /// <summary>Where the server last put it or welcomed it; null before the welcome.</summary>
    public State? At { get; private set; }

    /// <summary>When it was welcomed.</summary>
    internal DateTimeOffset WelcomedAt { get; private set; }

    /// <summary>Takes a message from the server.</summary>
    /// <param name="message">The message; one that no trade has a use for changes nothing.</param>
    /// <param name="at">When it came.</param>
    public void Take(IMessage message, DateTimeOffset at)
    {
        switch (message)
        {
            case Welcome welcome:
                (Welcome, WelcomedAt, At) = (welcome, at, welcome.Place);
                break;
            case PutBack back:
                PutBacks++;
                At = back.State;
                break;
            case BackpackNow bag:
                Bag = bag;
                break;
            case LockerNow locker:
                Locker = locker;
                break;
            case OutpostNow outpost:
                Outpost = outpost;
                Order = outpost.Order ?? Order;
                break;
            case OrderNow order:
                Order = order;
                break;
            case JobNow job:
                Job = job;
                break;
            case Protocol.Told answer:
                told.Add((answer, at));
                break;
            case Positions { You: { } you } positions when conditionTurn is not { } last || positions.Turn > last:
                conditionTurn = positions.Turn;
                TakeCondition(you);
                break;
        }
    }

    // They come unreliably: one that comes late is of a turn before, and is not taken.
    private void TakeCondition(You you)
    {
        Down = you.Body == (byte)BodyState.Downed;
        HashSet<byte> now = [.. (you.Sensors ?? []).Where(s => s.Channels != 0).Select(s => s.SensorId)];
        Heard += now.Count(id => !noticing.Contains(id));
        noticing = now;
    }
}
