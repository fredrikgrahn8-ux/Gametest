using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

/// <summary>
/// A player's window, as far as the server's judgement of its steps goes: it walks, sends where it is each client turn, glides to
/// where a put-back says, with no turn counted meanwhile, and stands still from when it is told that it is down until it is told
/// that it is not. Whoever stands up in a trial is there at once and faces as it is told, as in client/Match.Trial.cs. What it sends and what it is told is on its way for the same time, unless it is said to be late. Also used by Gametest.Services.Tests.
/// </summary>
/// <param name="at">Where it stands to begin with.</param>
/// <param name="delayMs">How long a message is on its way, either way.</param>
/// <param name="lateMs">How much longer the next state that it sends is on its way; null when none is late.</param>
internal sealed class SimulatedClient(State at, long delayMs, Func<long>? lateMs = null)
{
    /// <summary>The looks a second, which are its physics ticks too.</summary>
    public const int LooksPerSecond = 60;

    // By when they are there; of two that are there at once, in the order they were sent in.
    private readonly PriorityQueue<IMessage, (long At, int Number)> toIt = new();
    private readonly PriorityQueue<PlayerState, (long At, int Number)> fromIt = new();
    private readonly ClientTurns turns = new(1, ClientTurns.TicksPerTurnAt(LooksPerSecond, Gametest.Rules.Protocol.Protocol.ClientTurnsPerSecond));
    private readonly PutBackGlide glide = new();
    private double xCm = at.XCm;
    private double zCm = at.ZCm;
    private short heading = at.HeadingCentiDegrees;
    private bool bodyIsDown;
    private bool isDown;
    private int numbers;
    private uint newestWorld;

    /// <summary>Which way and how fast its player walks, in centimetres a second; it does so whenever it can.</summary>
    public (int XCm, int ZCm) Walks { get; set; }

    /// <summary>Where it is.</summary>
    public State Place => new((int)Math.Round(xCm), (int)Math.Round(zCm), heading);

    /// <summary>What it has sent, by its turns.</summary>
    public Dictionary<uint, State> Sent { get; } = [];

    /// <summary>What it knows of a fall where one practises.</summary>
    public TrialFacts Trial { get; } = new();

    /// <summary>Whether it was last told that it can only walk.</summary>
    public bool OnlyWalks { get; private set; }

    /// <summary>When it was put back.</summary>
    public List<long> PutBackAtMs { get; } = [];

    /// <summary>Something is told to it now, and is there after the delay, or so much later. An older world state that comes after a newer says nothing.</summary>
    public void Tell(IMessage message, long nowMs, long lateMs = 0) => toIt.Enqueue(message, (nowMs + delayMs + lateMs, numbers++));

    /// <summary>What has come from it to the server by now, in order.</summary>
    public IEnumerable<PlayerState> Arrived(long nowMs)
    {
        while (fromIt.TryPeek(out _, out var next) && next.At <= nowMs)
        {
            yield return fromIt.Dequeue();
        }
    }

    /// <summary>One look: it takes what has come, moves, and sends where it is when it is time.</summary>
    public void Look(long nowMs)
    {
        while (toIt.TryPeek(out _, out var next) && next.At <= nowMs)
        {
            Take(toIt.Dequeue(), nowMs);
        }

        if (glide.At(nowMs) is { } back)
        {
            (xCm, zCm) = (back.XCm, back.ZCm);
        }
        else if (!isDown)
        {
            xCm += Walks.XCm / (double)LooksPerSecond;
            zCm += Walks.ZCm / (double)LooksPerSecond;
        }

        if (turns.Tick(glide.Target is not null) is { } turn)
        {
            Sent[turn] = Place;
            fromIt.Enqueue(new PlayerState(turn, Place), (nowMs + delayMs + (lateMs?.Invoke() ?? 0), numbers++));
        }
    }

    private void Take(IMessage message, long nowMs)
    {
        Trial.Take(message, nowMs);
        if (message is WorldState { You: { } you } world)
        {
            if (world.Turn < newestWorld)
            {
                return;
            }

            newestWorld = world.Turn;
            bodyIsDown = you.Body == (byte)BodyState.Downed;
            OnlyWalks = you.OnlyWalksTurns > 0;
        }
        else if (message is PutBack back && !glide.IsOld(back, nowMs))
        {
            var isNewPlace = Trial.TakesNewPlace(nowMs);
            glide.Take(back, xCm, zCm, nowMs, isNewPlace, turns.Next);
            if (isNewPlace)
            {
                heading = back.State.HeadingCentiDegrees;
                turns.SendNext();
            }

            PutBackAtMs.Add(nowMs);
        }

        isDown = Trial.Lies(bodyIsDown);
    }
}
