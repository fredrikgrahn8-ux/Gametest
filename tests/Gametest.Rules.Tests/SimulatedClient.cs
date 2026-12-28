using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

/// <summary>
/// A player's window, as far as the server's judgement of its steps goes: it walks, sends where it is each client turn, glides to
/// where a put-back says, with no turn counted meanwhile, and stands still from when it is told that it is down until it is told
/// that it is not. Whoever stands up in a trial is there at once and faces as it is told, as in client/Match.Trial.cs. What it sends and what it is told is on its way for the same time. Also used by Gametest.Services.Tests.
/// </summary>
/// <param name="at">Where it stands to begin with.</param>
/// <param name="delayMs">How long a message is on its way, either way.</param>
internal sealed class SimulatedClient(State at, long delayMs)
{
    /// <summary>The looks a second, which are its physics ticks too.</summary>
    public const int LooksPerSecond = 60;

    private readonly Queue<(long At, IMessage Message)> toIt = [];
    private readonly Queue<(long At, PlayerState State)> fromIt = [];
    private readonly ClientTurns turns = new(1, ClientTurns.TicksPerTurnAt(LooksPerSecond, Gametest.Rules.Protocol.Protocol.ClientTurnsPerSecond));
    private readonly PutBackGlide glide = new();
    private double xCm = at.XCm;
    private double zCm = at.ZCm;
    private short heading = at.HeadingCentiDegrees;
    private bool bodyIsDown;
    private bool isDown;

    /// <summary>Which way and how fast its player walks, in centimetres a second; it does so whenever it can.</summary>
    public (int XCm, int ZCm) Walks { get; set; }

    /// <summary>Where it is.</summary>
    public State Place => new((int)Math.Round(xCm), (int)Math.Round(zCm), heading);

    /// <summary>What it has sent, by its turns.</summary>
    public Dictionary<uint, State> Sent { get; } = [];

    /// <summary>What it knows of a fall where one practises.</summary>
    public TrialFacts Trial { get; } = new();

    /// <summary>When it was put back.</summary>
    public List<long> PutBackAtMs { get; } = [];

    /// <summary>Something is told to it now, and is there after the delay.</summary>
    public void Tell(IMessage message, long nowMs) => toIt.Enqueue((nowMs + delayMs, message));

    /// <summary>What has come from it to the server by now, in order.</summary>
    public IEnumerable<PlayerState> Arrived(long nowMs)
    {
        while (fromIt.TryPeek(out var next) && next.At <= nowMs)
        {
            yield return fromIt.Dequeue().State;
        }
    }

    /// <summary>One look: it takes what has come, moves, and sends where it is when it is time.</summary>
    public void Look(long nowMs)
    {
        while (toIt.TryPeek(out var next) && next.At <= nowMs)
        {
            Take(toIt.Dequeue().Message, nowMs);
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
            fromIt.Enqueue((nowMs + delayMs, new PlayerState(turn, Place)));
        }
    }

    private void Take(IMessage message, long nowMs)
    {
        Trial.Take(message, nowMs);
        if (message is WorldState { You: { } you })
        {
            bodyIsDown = you.Body == (byte)BodyState.Downed;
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
