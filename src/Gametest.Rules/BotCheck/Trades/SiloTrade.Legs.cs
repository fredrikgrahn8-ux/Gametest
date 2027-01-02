using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.BotCheck.Trades;

// The legs one by one: where it stands, and what it presses there.
public sealed partial class SiloTrade
{
    // What the presses of a leg are expected to take together, a second for each and some to spare.
    private const double PressesSeconds = 15;

    // The taker delivers its own first, and the helper what is short after that: it waits until no more has come for so long.
    private static readonly TimeSpan StoodStill = TimeSpan.FromSeconds(3);

    private static readonly State Board = At(OutpostPlace.Board);
    private static readonly State AtLocker = At(OutpostPlace.Locker);
    private static readonly State Counter = At(OutpostPlace.Counter);

    // The steps done as a bit each, the first the lowest: all four, and all but the last.
    private static readonly int AllSteps = (1 << Silo.Steps.Count) - 1;
    private static readonly int AllButTheLift = AllSteps >> 1;

    private readonly State atSilo = alone || part == Part.Taker
        ? new(Silo.XCm - 250, Silo.ZCm, 9_000)
        : new(Silo.XCm + 250, Silo.ZCm, -9_000);

    private readonly ThingKind[] takesAlong = alone ? [ThingKind.Tool, ThingKind.Torch]
        : [part == Part.Taker ? ThingKind.Tool : ThingKind.Torch, ThingKind.Pack];

    // Since when it has waited for the thing or the hand it needs now; null when it waits for neither.
    private DateTimeOffset? waitsSince;

    // The ore it had with it when it came to the silo.
    private int oreBefore;

    // The ore in the silo while the lift was under way, of which each of the two takes half, whoever comes first; below 1 while
    // none was told of. Since when it stands open, and whether it has opened the box.
    private int oreAtLift;
    private DateTimeOffset? openSince;
    private bool hasOpened;

    // Whether it has asked for its half, and the newest answer about ore before that: another one is the answer to its press.
    private bool hasAsked;
    private Answer? answerBefore;

    // What was delivered on the order when it last looked, since when, and whether it has begun to deliver itself.
    private int delivered;
    private DateTimeOffset deliveredAt;
    private bool delivers;

    // The feet a metre east of the place's middle, facing it.
    private static State At(OutpostPlace place) => new(Outpost.Of(place).XCm + 100, Outpost.Of(place).ZCm, -9_000);

    private Deed InTown(BotWindow window, Feet feet, DateTimeOffset now)
    {
        var hasOrder = !isTaker || window.Order?.Taker == window.Welcome!.PlayerId;
        var place = hasOrder ? AtLocker : Board;
        if (!IsAt(place, feet))
        {
            return Go(place, Pace.Walk);
        }

        // Before the ledger has told of the order it has told of nothing.
        if (window.Outpost is { SiloOre: 0, Order: not null })
        {
            Finish(EndReason.SiloIsEmpty, "the board says that there is no ore in the silo");
            return Go(place, Pace.Walk);
        }

        return hasOrder ? AtTheLocker(window, now) : AtTheBoard(window, now);
    }

    private Deed AtTheBoard(BotWindow window, DateTimeOffset now)
    {
        if (window.Order is { Taker: not OrderNow.NoOne } order)
        {
            Finish(EndReason.OrderIsAnothers, order.Taker == OrderNow.Filled ? "it is filled" : Text($"player {order.Taker} has it"));
        }

        return Go(Board, Pace.Walk, window.Order is null ? [] : Press(window, new TakeOrder(), now));
    }

    private Deed AtTheLocker(BotWindow window, DateTimeOffset now)
    {
        ThingKind[] missing = [.. takesAlong.Where(t => Carried(window, t) is null)];
        if (missing.Length == 0)
        {
            Begin(Leg.Out, Seconds(AtLocker, atSilo, habit.Out), now);
            return Go(atSilo, habit.Out);
        }

        if (HasWaited(WaitsForAThing, now))
        {
            Finish(EndReason.NoTool, Text($"the locker did not give out {missing[0]} in {WaitsForAThing.TotalSeconds} s"));
        }

        return Go(AtLocker, Pace.Walk, IdOf(missing[0], window.Locker?.Things) is { } id ? Press(window, new MoveLocker(id, true), now) : []);
    }

    private Deed OnTheWayOut(BotWindow window, Feet feet, DateTimeOffset now)
    {
        if (IsAt(atSilo, feet))
        {
            // All four steps in one hand: the other may come late, or not at all.
            oreBefore = window.Bag?.Ore ?? 0;
            Begin(Leg.Work, Silo.TotalSeconds(habit.Way), now);
            var untilHome = AnEvening - (now - began!.Value) - TimeSpan.FromSeconds(HomeSeconds + PressesSeconds);
            legLimit = legLimit < untilHome ? legLimit : untilHome;
        }

        return Go(atSilo, habit.Out);
    }

    private Deed AtTheSilo(BotWindow window, Feet feet, DateTimeOffset now)
    {
        var job = window.Job;
        var done = job?.DoneSteps ?? 0;
        if (done == AllSteps)
        {
            return AtTheOpenSilo(window, job!, now);
        }

        oreAtLift = done == AllButTheLift ? job!.Ore : 0;

        // Alone it answers the casing first, and changes tool for the lock.
        var tool = !isTaker || (alone && (done & 1) == 0) ? ThingKind.Torch : ThingKind.Tool;
        if (InHand(window, tool) is not { } held)
        {
            return TakeInHand(window, tool, now);
        }

        if (job is not { Pause: (byte)JobPause.SecondHand })
        {
            waitsSince = null;
        }
        else if (HasWaited(WaitsForAHand, now))
        {
            GoHomeFor(EndReason.NoSecondHand, Text($"it waited {WaitsForAHand.TotalSeconds} s at the lift, and no one lifted with it"), now);
            return HomeWards(window);
        }

        var isAsked = job is { DisturbancePhase: (byte)DisturbancePhase.Counting } && Answers(tool, (DisturbanceKind)job.Disturbance);
        return Go(atSilo, habit.Out, isAsked ? Press(window, new UseAbility(held, 1), now) : [], works: feet.There);
    }

    // It opens the box and takes its half out of it, once: what it carries tells when it has come. With no answer the half
    // is on its way, or the press was not heard, and it cannot tell which: to ask again could bring another half, so only a refusal of
    // the press makes it ask again.
    private Deed AtTheOpenSilo(BotWindow window, JobNow job, DateTimeOffset now)
    {
        openSince ??= now;
        OreLifted = Math.Max(0, (job.Carried ?? 0) - oreBefore);
        if (OreLifted > 0)
        {
            BeginHome(now);
            return HomeWards(window);
        }

        if (job.Ore == 0 || now - openSince >= WaitsForAThing)
        {
            GoHomeFor(
                EndReason.WorkStopped,
                job.Ore == 0
                    ? "the silo was emptied, and nothing of it came here"
                    : Text($"the silo stood open, and nothing of it came here in {WaitsForAThing.TotalSeconds} s"),
                now);
            return HomeWards(window);
        }

        oreAtLift = oreAtLift < 1 ? job.Ore : oreAtLift;
        if (!hasOpened)
        {
            var opens = Press(window, AtTheBox(BesideDo.Open), now);
            hasOpened = opens.Count > 0;
            return Go(atSilo, habit.Out, opens);
        }

        // Half of what it was never told of is 0, which would ask for all.
        var isRefused = window.OreAnswer is { Refuses: true } answer && !ReferenceEquals(answer, answerBefore);
        if (oreAtLift < 1 || (hasAsked && !isRefused))
        {
            return Go(atSilo, habit.Out);
        }

        var asks = Press(window, AtTheBox(BesideDo.Out, Silo.HalfOf(oreAtLift)), now);
        if (asks.Count > 0)
        {
            (hasAsked, answerBefore) = (true, window.OreAnswer);
        }

        return Go(atSilo, habit.Out, asks);
    }

    private static BesidePress AtTheBox(BesideDo what, int ore = 0) => new((byte)what, (byte)BesideKind.Silo, 0, 0, ore);

    private Deed TakeInHand(BotWindow window, ThingKind tool, DateTimeOffset now)
    {
        if (HasWaited(WaitsForAThing, now))
        {
            Finish(EndReason.NoTool, Text($"{tool} did not come in the hand in {WaitsForAThing.TotalSeconds} s"));
        }

        var asks = Carried(window, tool) is { } id && window.Bag!.MovingThingId == 0 ? new PlaceThing(id, (byte)GearPlace.Tool) : null;
        return Go(atSilo, habit.Out, asks is null ? [] : Press(window, asks, now));
    }

    private double HomeSeconds => Seconds(atSilo, Board, habit.Home);

    private void BeginHome(DateTimeOffset now) => Begin(Leg.Home, HomeSeconds, now);

    private Deed OnTheWayHome(BotWindow window, Feet feet, DateTimeOffset now)
    {
        if (!IsAt(Board, feet))
        {
            return HomeWards(window);
        }

        if (cause is not null)
        {
            Ended = cause;
            return HomeWards(window);
        }

        (delivered, deliveredAt) = (window.Order?.Delivered ?? 0, now);
        Begin(Leg.Sell, Seconds(Board, Counter, Pace.Walk) + PressesSeconds, now);
        return Go(Board, Pace.Walk);
    }

    private Deed HomeWards(BotWindow window) => Go(Board, habit.Home, lamp: Carried(window, ThingKind.Pack) is not null);

    // First the order, as long as it is taken and wants ore; then the buyer.
    private Deed Selling(BotWindow window, Feet feet, DateTimeOffset now)
    {
        var isOut = pressed is SellOre && window.Told.Skip(toldBefore).Any(t => t.What.What == (byte)ToldWhat.BuyerIsOut);
        if (isOut || window.Bag is not { Ore: > 0 })
        {
            var left = window.Bag?.Ore ?? 0;
            Finish(
                OreDelivered + OreSold > 0 ? EndReason.Paid : EndReason.NobodyBuys,
                Text($"{OreDelivered} delivered, {OreSold} sold, {left} left"));
            return Go(Counter, Pace.Walk);
        }

        if (window.Order is not { Taker: > OrderNow.NoOne } order)
        {
            return Go(Counter, Pace.Walk, IsAt(Counter, feet) ? Press(window, new SellOre(), now) : []);
        }

        if (order.Delivered != delivered)
        {
            (delivered, deliveredAt) = (order.Delivered, now);
        }

        var isOwn = order.Taker == window.Welcome!.PlayerId;
        delivers |= isOwn || now - deliveredAt >= StoodStill;
        return Go(Board, Pace.Walk, delivers && IsAt(Board, feet) ? Press(window, new DeliverOre(isOwn ? 0 : order.Taker), now) : []);
    }

    private bool HasWaited(TimeSpan limit, DateTimeOffset now) => now - (waitsSince ??= now) >= limit;

    // Whether the first ability of the tool is what answers it.
    private static bool Answers(ThingKind tool, DisturbanceKind kind) =>
        Disturbances.Of(Silo.Numbers).Any(d => d.Kind == kind && d.Answer == ToolAbilities.InSlot(tool, 1));

    private static int? Carried(BotWindow window, ThingKind kind) => IdOf(kind, window.Bag?.Carried);

    private static int? IdOf(ThingKind kind, IEnumerable<ThingSeen>? things) =>
        things?.Where(t => CellThings.KindOf(t.Recipe.ToRecipe()) == kind).Select(t => (int?)t.Id).FirstOrDefault();

    private static int? InHand(BotWindow window, ThingKind tool) =>
        Carried(window, tool) is { } id && window.Bag is { Places: { } places } bag && bag.MovingThingId != id
        && places.ElementAtOrDefault(Array.FindIndex(bag.Carried, t => t.Id == id)) == (byte)GearPlace.Tool ? id : null;
}
