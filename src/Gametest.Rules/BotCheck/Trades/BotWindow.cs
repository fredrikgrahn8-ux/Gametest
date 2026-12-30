using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.BotCheck.Trades;

/// <summary>An answer to a press.</summary>
/// <param name="What">Its name: of a <see cref="ToldWhat"/>, an <see cref="EmptiedWhat"/> or a <see cref="ThingRefusal"/>, or of the message.</param>
/// <param name="Refuses">Whether nothing came of the press.</param>
/// <param name="At">When it came.</param>
public sealed record Answer(string What, bool Refuses, DateTimeOffset At);

/// <summary>
/// What one bot's window has been told by the server, the newest of each and nothing else: all that a bot with a trade may
/// decide from. Not thread-safe.
/// </summary>
public sealed class BotWindow
{
    private readonly List<(Protocol.Told What, DateTimeOffset At)> told = [];
    private HashSet<byte> noticing = [];
    private uint? conditionTurn;

    // Whether the newest answer is the refusal of a thing, which is over when what it carries, or where, is another.
    private bool refusesAThing;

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

    /// <summary>The newest answer to a press of its own, for a thing, for ore or at the outpost; null before the first.</summary>
    public Answer? Answer { get; private set; }

    /// <summary>The newest answer to a press for ore of what stands beside the bag, another each time one comes; null before the first.</summary>
    internal Answer? OreAnswer { get; private set; }

    /// <summary>When a thing last came to it, went from it or was moved by it; null before the first.</summary>
    internal DateTimeOffset? ThingsMovedAt { get; private set; }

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
                TakeAnswer(bag, at);
                Bag = bag;
                break;
            case AbilityUsed:
                (Answer, refusesAThing) = (new(nameof(AbilityUsed), false, at), false);
                break;
            case Emptied emptied:
                var what = (EmptiedWhat)emptied.What;
                OreAnswer = new(what.ToString(), what != EmptiedWhat.Took, at);
                (Answer, refusesAThing) = (OreAnswer, false);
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
                TakeAnswer((ToldWhat)answer.What, at);
                break;
            case Positions { You: { } you } positions when conditionTurn is not { } last || positions.Turn > last:
                conditionTurn = positions.Turn;
                TakeCondition(you);
                break;
        }
    }

    // It comes for many reasons, such as a pack that is drawn from: only a thing that came, went or moved is an answer.
    private void TakeAnswer(BackpackNow bag, DateTimeOffset at)
    {
        var isMoved = Bag is not { } had || !IsAlike(bag, had);
        ThingsMovedAt = isMoved ? at : ThingsMovedAt;
        if (bag.Refusal != (byte)ThingRefusal.None)
        {
            (Answer, refusesAThing) = (new(((ThingRefusal)bag.Refusal).ToString(), true, at), true);
        }
        else if (refusesAThing && isMoved)
        {
            (Answer, refusesAThing) = (new(nameof(BackpackNow), false, at), false);
        }
    }

    private static bool IsAlike(BackpackNow one, BackpackNow other) =>
        one.MovingThingId == other.MovingThingId
        && one.Carried.Select(t => t.Id).SequenceEqual(other.Carried.Select(t => t.Id))
        && (one.Places ?? []).SequenceEqual(other.Places ?? []);

    // What another did for it, or the board by itself, is no answer to a press of its own.
    private void TakeAnswer(ToldWhat what, DateTimeOffset at)
    {
        if (what is not (ToldWhat.DeliveredForYou or ToldWhat.OrderIsBack))
        {
            var refuses = what is not (ToldWhat.OrderIsYours or ToldWhat.Delivered or ToldWhat.DeliveredFor or ToldWhat.Sold);
            (Answer, refusesAThing) = (new(what.ToString(), refuses, at), false);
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
