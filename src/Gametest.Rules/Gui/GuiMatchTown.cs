using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>What the client knows of the outpost, made into what the screen needs: the place in reach, and what there is to do next.</summary>
public static partial class GuiMatch
{
    /// <summary>What the old screen has no lines for, to be shown beside it: the outpost, the comrade who comes along, the call for help with the backpacks, and the way out and back in.</summary>
    /// <param name="state">The whole state.</param>
    /// <returns>That part of it.</returns>
    public static GuiState WithoutOldLines(GuiState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return new()
        {
            Town = state.Town,
            BagOpen = state.Town is { Open: true },
            Ore = state.Ore,
            CellsWh = state.CellsWh,
            Zone = state.Zone,
            Goal = state.Goal,
            NobodyBuys = state.NobodyBuys,
            Unnoticed = state.Unnoticed,
            Heard = state.Heard,
            Evening = state.Evening,
            ComradeSays = state.ComradeSays,
            KeysElsewhere = state.KeysElsewhere,
            IsHeard = state.IsHeard,
            Marked = state.Marked,
            MarkedIsInReach = state.MarkedIsInReach,
            Distress = state.Distress,
            Trial = state.Trial,
            Leaving = state.Leaving,
            Out = state.Out,
            Backpack = state.Backpack,
            OwnBackpack = state.OwnBackpack,
            Word = state.Word is { Kind: WordKind.Deal or WordKind.BuoyCalls or WordKind.BuoysAhead or WordKind.BackpackGone or WordKind.Emptied or WordKind.Woke or WordKind.WholeAgain or WordKind.BackHere } || (state.Word?.Kind == WordKind.Down && WakesOrStandsUp(state)) ? state.Word : null,
        };
    }

    // Whether one who lies there gets up again: by the distress signal, or where one practises.
    private static bool WakesOrStandsUp(GuiState state) => state.Distress is not null || state.Trial is not null;

    private static TownHere? TownOf(ClientSees sees)
    {
        if (!sees.HasOutpost || Outpost.Nearest(sees.XCm, sees.ZCm) is not (not OutpostPlace.None and var place))
        {
            return null;
        }

        var order = OrderOf(sees);
        return new TownHere(place)
        {
            Now = sees.Outpost,
            Order = order,
            TakerPlace = order == OrderIs.Anothers ? PlaceOf(sees, sees.OrderTold!.Taker) : (byte)0,
            Rows = place == OutpostPlace.Locker ? sees.LockerRows : [],
            Open = sees.RowsOpen && place is OutpostPlace.Locker or OutpostPlace.Bank,
        };
    }

    private static byte PlaceOf(ClientSees sees, int playerId) => sees.Others.FirstOrDefault(o => o.Id == playerId)?.Place ?? sees.Places?.Of(playerId) ?? 0;

    private static OrderIs OrderOf(ClientSees sees) => sees.OrderTold?.Taker switch
    {
        null => OrderIs.Unknown,
        OrderNow.NoOne => OrderIs.Free,
        OrderNow.Filled => OrderIs.Filled,
        var taker => taker == sees.PlayerId ? OrderIs.Yours : OrderIs.Anothers,
    };

    private static bool NobodyBuys(ClientSees sees) => sees.Outpost is { } now && now.TreasuryWh < now.PriceWh && OrderOf(sees) == OrderIs.Filled;

    // Only what follows from what was told: nobody is sent to a silo that was last said to be empty, and no one is told to pack
    // what lies in no locker of theirs, or to sell to one who has no cells left. An order that is taken is the same thing to do
    // for whoever took it and for whoever comes along, since anybody may deliver to it. At the silo its own card says what to
    // do, until the ore is out of it.
    private static Goal? GoalOf(ClientSees sees)
    {
        if (!sees.HasOutpost || (JobText.Shows(sees.HasSilo, sees.XCm, sees.ZCm) && !(sees.Ore > 0 && IsLifted(sees.Job))))
        {
            return null;
        }

        return OrderOf(sees) switch
        {
            OrderIs.Unknown => null,
            var order when sees.Ore > 0 => WithOre(order),
            OrderIs.Filled => null,
            _ when IsEmptied(sees) => null,
            OrderIs.Free => At(GoalIs.TakeOrder, OutpostPlace.Board),
            _ when NeedsPacking(sees) => At(GoalIs.Pack, OutpostPlace.Locker),
            _ => sees.HasSilo ? To(GoalIs.Fetch, Silo.XCm, Silo.ZCm) : null,
        };

        // The order pays more than the buyer does, and takes the ore from anybody.
        Goal? WithOre(OrderIs order) => order switch
        {
            OrderIs.Free => At(GoalIs.TakeOrder, OutpostPlace.Board),
            OrderIs.Filled => NobodyBuys(sees) ? null : At(GoalIs.Sell, OutpostPlace.Counter),
            _ => At(GoalIs.Deliver, OutpostPlace.Board),
        };

        Goal At(GoalIs what, OutpostPlace place)
        {
            var spot = Outpost.Of(place);
            return To(what, spot.XCm, spot.ZCm);
        }

        Goal To(GoalIs what, int xCm, int zCm) => new(what, SideOf(sees, xCm, zCm), (int)Math.Round(Math.Sqrt(Squared(sees, xCm, zCm)) / 100));
    }

    // The ledger's word where it is told, in town, and else the silo's own: an open one can have some left.
    private static bool IsEmptied(ClientSees sees) => sees.Outpost is { } now ? now.SiloOre <= 0 : IsLifted(sees.Job) && !(sees.Job is { Carried: not null, Ore: > 0 });

    // Whether the lift is done, also where a broken lock is left to mend.
    internal static bool IsLifted(JobNow? job) => job is not null && (job.Job == (byte)JobKind.Repair || JobText.StepOf(job) >= Silo.Steps.Count);

    // Two tools out of the locker would keep those in the player's own backpack from going along.
    private static bool NeedsPacking(ClientSees sees) => sees.Distress?.Own is null &&
        Outpost.ZoneAt(sees.XCm, sees.ZCm) == Zone.Town && sees.Carried.Count == 0 && sees.LockerRows.Any(r => r.InLocker);
}
