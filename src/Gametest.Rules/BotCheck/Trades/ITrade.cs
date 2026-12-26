using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.BotCheck.Trades;

/// <summary>The legs of an expedition, in order.</summary>
public enum Leg
{
    /// <summary>In the outpost, before it goes.</summary>
    Town,

    /// <summary>On the way out.</summary>
    Out,

    /// <summary>At the work.</summary>
    Work,

    /// <summary>On the way home.</summary>
    Home,

    /// <summary>At home, with what is to be sold.</summary>
    Sell,
}

/// <summary>
/// What a bot lives by: from what its own window has been told, and from nothing else, it decides where to go and what to
/// press. It reads no clock.
/// </summary>
public interface ITrade
{
    /// <summary>The trade's name.</summary>
    string Name { get; }

    /// <summary>The leg it is on.</summary>
    Leg Leg { get; }

    /// <summary>How its expedition ended; null while it goes on.</summary>
    Ending? Ended { get; }

    /// <summary>What to do now. It is asked before each state the bot sends.</summary>
    /// <param name="window">What the bot's window has been told.</param>
    /// <param name="feet">How it goes with the way to the last goal it gave.</param>
    /// <param name="now">The time.</param>
    Deed Decide(BotWindow window, Feet feet, DateTimeOffset now);

    /// <summary>Ends the expedition for what the trade itself does not see, such as a lost connection; one that has ended stays as it is.</summary>
    /// <param name="reason">Why.</param>
    /// <param name="detail">What there is to say beside that.</param>
    void Finish(EndReason reason, string detail);
}

/// <summary>What a trade has its bot do.</summary>
/// <param name="Goal">Where to go, and which way to face there; null to stand.</param>
/// <param name="Pace">How to go.</param>
/// <param name="Lamp">Whether the lamp is wanted on.</param>
/// <param name="Works">Whether the work key is held.</param>
/// <param name="Way">The way to work.</param>
/// <param name="Presses">The messages to send now, once.</param>
public sealed record Deed(State? Goal, Pace Pace, bool Lamp, bool Works, WorkWay Way, IReadOnlyList<IMessage> Presses);

/// <summary>How it goes with the way to the goal a trade gave last.</summary>
/// <param name="At">Where the bot stands.</param>
/// <param name="There">Whether that is the goal.</param>
/// <param name="Stuck">Whether it has come no nearer for as long as a person would try (<see cref="ComradeWalk.GivesUpMs"/>).</param>
public sealed record Feet(State At, bool There, bool Stuck);
