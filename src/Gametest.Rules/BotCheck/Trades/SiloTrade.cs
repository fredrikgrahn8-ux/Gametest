using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.BotCheck.Trades;

/// <summary>
/// The trade with the silo's ore (step E8): the foundry's order from the board, two things each from the locker, the silo
/// opened by two, half of its ore each, home, and the ore to the order and the buyer. It knows what its own window was told and its own part, and
/// nothing of what the other does. What it asks for at each place is in <c>SiloTrade.Legs.cs</c>; here is when it gives up.
/// <list type="table">
/// <listheader><term>Limit</term><description>Value, and what comes of it</description></listheader>
/// <item><term>A thing it needs</term><description>30 s: <see cref="EndReason.NoTool"/></description></item>
/// <item><term>A second hand at the lift</term><description>120 s: home, then <see cref="EndReason.NoSecondHand"/></description></item>
/// <item><term>Ore out of the open silo</term><description>30 s: home, then <see cref="EndReason.WorkStopped"/>; at once when none is left</description></item>
/// <item><term>A leg</term><description>twice its expected time and 30 s: at the silo home, then <see cref="EndReason.WorkStopped"/>; else <see cref="EndReason.OutOfTime"/></description></item>
/// <item><term>The evening</term><description>20 minutes: <see cref="EndReason.OutOfTime"/>; at the silo it stops while there is time to walk home</description></item>
/// </list>
/// An ending names the refusal, when the last press of the leg was refused.
/// The figures are the plan's of 26 December 2026. One that is ended stands where it is.
/// </summary>
/// <param name="part">Its part of the two.</param>
/// <param name="habit">How it plays the evening.</param>
/// <param name="alone">Whether nobody comes along: then it is the taker, and carries both tools and no pack for the lamp.</param>
public sealed partial class SiloTrade(Part part, Habit habit, bool alone = false) : ITrade
{
    private static readonly TimeSpan WaitsForAThing = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan WaitsForAHand = TimeSpan.FromSeconds(120);
    private static readonly TimeSpan AnEvening = TimeSpan.FromMinutes(20);

    // One press at a time: the next when something came of it, or after so long; and after a refusal always so long.
    private static readonly TimeSpan AsksAgainAfter = TimeSpan.FromSeconds(1);

    private readonly bool isTaker = alone || part == Part.Taker;

    // Why it goes home before it has what it came for: its ending, once it is there.
    private Ending? cause;

    private DateTimeOffset? began;
    private DateTimeOffset legBegan;
    private TimeSpan legLimit;

    // The goal it gave last, which its feet are told of.
    private State? goal;

    // The last press, and how many answers there were before it.
    private IMessage? pressed;
    private DateTimeOffset pressedAt;
    private int toldBefore;

    // The answers counted into the ore.
    private int counted;

    // What it was asked by last; null before it is let in.
    private BotWindow? told;

    /// <inheritdoc/>
    public string Name => "the silo's ore";

    /// <inheritdoc/>
    public Leg Leg { get; private set; } = Leg.Town;

    /// <inheritdoc/>
    public Ending? Ended { get; private set; }

    /// <summary>The ore it took out of the silo.</summary>
    public int OreLifted { get; private set; }

    /// <summary>The ore it delivered on the order, whoever was paid for it.</summary>
    public int OreDelivered { get; private set; }

    /// <summary>The ore the buyer took.</summary>
    public int OreSold { get; private set; }

    /// <inheritdoc/>
    public void Finish(EndReason reason, string detail)
    {
        // What was told since it was last asked belongs to the evening too.
        if (told is not null && Ended is null)
        {
            CountOre(told);
        }

        var words = reason switch
        {
            EndReason.OutOfTime => $"{detail}; {StepsDone}, and {(told?.Answer is { } last ? $"the last answer was {last.What}" : "no press was answered")}",
            EndReason.Lost when pressed is not null && !IsAnswered => $"{detail}; its {pressed.GetType().Name} was not answered",
            _ => WithRefusal(detail),
        };
        Ended ??= new(reason, Leg, cause is null ? words : $"{words}; before that {cause.Reason} ({cause.Leg}): {cause.Detail}");
    }

    /// <inheritdoc/>
    public Deed Decide(BotWindow window, Feet feet, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(feet);
        if (began is null)
        {
            began = now;
            Begin(Leg.Town, Seconds(feet.At, Board, Pace.Walk) + Seconds(Board, AtLocker, Pace.Walk) + PressesSeconds, now);
        }

        told = window;
        CountOre(window);
        GiveUpInTime(window, feet, now);
        var stands = new Deed(null, Pace.Still, false, false, habit.Way, []);
        var deed = Ended is null ? OnTheLeg(window, feet, now) : stands;
        return Ended is null ? deed : stands;
    }

    private Deed OnTheLeg(BotWindow window, Feet feet, DateTimeOffset now) => Leg switch
    {
        Leg.Town => InTown(window, feet, now),
        Leg.Out => OnTheWayOut(window, feet, now),
        Leg.Work => AtTheSilo(window, feet, now),
        Leg.Home => OnTheWayHome(window, feet, now),
        _ => Selling(window, feet, now),
    };

    private void GiveUpInTime(BotWindow window, Feet feet, DateTimeOffset now)
    {
        if (window.Down)
        {
            Finish(EndReason.Down, $"it went down at {Place(feet.At)}");
        }
        else if (now - began >= AnEvening)
        {
            Finish(EndReason.OutOfTime, Text($"the evening is {AnEvening.TotalMinutes} minutes"));
        }
        else if (feet.Stuck)
        {
            Finish(EndReason.NoWay, $"it came no nearer to {Place(goal ?? feet.At)} from {Place(feet.At)}");
        }
        else if (now - legBegan >= legLimit)
        {
            var over = Text($"it took more than {legLimit.TotalSeconds:0} s");
            if (Leg == Leg.Work)
            {
                GoHomeFor(EndReason.WorkStopped, $"{over}, and {StepsDone}", now);
            }
            else
            {
                Finish(EndReason.OutOfTime, over);
            }
        }
    }

    private string StepsDone => Text($"{told?.Job?.StepsDone ?? 0} of {Silo.Steps.Count} steps were done");

    // Whether an answer has come since the last press. That a thing was moved is answered by what it carries.
    private bool IsAnswered => told?.Answer?.At >= pressedAt || (pressed is MoveLocker or PlaceThing && told?.ThingsMovedAt >= pressedAt);

    // A refusal of an earlier leg has nothing to do with this one.
    private string WithRefusal(string detail) =>
        told?.Answer is { Refuses: true } refused && refused.At >= legBegan ? $"{detail}; the last press was refused: {refused.What}" : detail;

    private void Begin(Leg leg, double expectedSeconds, DateTimeOffset now) =>
        (Leg, legBegan, legLimit, waitsSince) = (leg, now, TimeSpan.FromSeconds((2 * expectedSeconds) + 30), null);

    // It walks home first, with what it has, and ends there.
    private void GoHomeFor(EndReason reason, string detail, DateTimeOffset now)
    {
        cause = new(reason, Leg, WithRefusal(detail));
        BeginHome(now);
    }

    private void CountOre(BotWindow window)
    {
        for (; counted < window.Told.Count; counted++)
        {
            var answer = window.Told[counted].What;
            OreDelivered += (ToldWhat)answer.What is ToldWhat.Delivered or ToldWhat.DeliveredFor ? answer.Ore : 0;
            OreSold += (ToldWhat)answer.What == ToldWhat.Sold ? answer.Ore : 0;
        }
    }

    // The message, when it is time to press for it. To ask twice does no harm: the server does one thing at a time, and what it
    // has done already it does not do again. Ore out of the open silo is the exception, a part is given each time: of that it asks
    // once (AtTheOpenSilo).
    private IReadOnlyList<IMessage> Press(BotWindow window, IMessage message, DateTimeOffset now)
    {
        var isRefused = window.Answer is { Refuses: true } refused && now - refused.At < AsksAgainAfter;
        if (isRefused || (message.Equals(pressed) && now - pressedAt < AsksAgainAfter && !HasBrought(window)))
        {
            return [];
        }

        (pressed, pressedAt, toldBefore) = (message, now, window.Told.Count);
        return [message];
    }

    // Whether the last press sold or delivered some: there may be more.
    private bool HasBrought(BotWindow window) =>
        window.Told.Skip(toldBefore).Any(t => (ToldWhat)t.What.What is ToldWhat.Sold or ToldWhat.Delivered or ToldWhat.DeliveredFor);

    private Deed Go(State to, Pace pace, IReadOnlyList<IMessage>? presses = null, bool lamp = false, bool works = false)
    {
        goal = to;
        return new(to, pace, lamp, works, habit.Way, presses ?? []);
    }

    private bool IsAt(State place, Feet feet) => feet.There && goal == place;

    private static double Seconds(State from, State to, Pace pace) =>
        Math.Sqrt(Math.Pow(from.XCm - to.XCm, 2) + Math.Pow(from.ZCm - to.ZCm, 2)) * 1000 / (FootSpeeds.Of(pace) * CarriedLoad.SlowestSpeedPermille);

    private static string Place(State at) => Text($"{at.XCm / 100}, {at.ZCm / 100} m");

    private static string Text(FormattableString words) => words.ToString(CultureInfo.InvariantCulture);
}
