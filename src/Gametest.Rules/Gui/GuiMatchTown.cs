using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>What the client knows of the outpost, made into what the screen needs: the place in reach, and what there is to do next.</summary>
public static partial class GuiMatch
{
    /// <summary>What the old screen has no lines for, to be shown beside it: the outpost, and the comrade who comes along.</summary>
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
            Evening = state.Evening,
            ComradeSays = state.ComradeSays,
            KeysElsewhere = state.KeysElsewhere,
            Word = state.Word is { Kind: WordKind.Deal or WordKind.BuoyCalls } word ? word : null,
        };
    }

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
            TakerPlace = order == OrderIs.Anothers ? sees.Others.FirstOrDefault(o => o.Id == sees.Outpost!.Order!.Taker)?.Place ?? 0 : (byte)0,
            Rows = place == OutpostPlace.Locker ? sees.LockerRows : [],
            Open = sees.RowsOpen && place is OutpostPlace.Locker or OutpostPlace.Bank,
        };
    }

    private static OrderIs OrderOf(ClientSees sees) => sees.Outpost?.Order?.Taker switch
    {
        null => OrderIs.Unknown,
        OrderNow.NoOne => OrderIs.Free,
        OrderNow.Filled => OrderIs.Filled,
        var taker => taker == sees.PlayerId ? OrderIs.Yours : OrderIs.Anothers,
    };

    private static bool NobodyBuys(ClientSees sees) => sees.Outpost is { } now && now.TreasuryWh < now.PriceWh && OrderOf(sees) != OrderIs.Yours;

    // Only what follows from what was told: nobody is sent to a silo that the ledger last said was empty, and no one is told to pack
    // what lies in no locker of theirs, or to sell to one who has no cells left. At the silo its own card says what to do.
    private static Goal? GoalOf(ClientSees sees)
    {
        if (!sees.HasOutpost || sees.Outpost is not { } now || JobText.Shows(sees.HasSilo, sees.XCm, sees.ZCm))
        {
            return null;
        }

        var (order, inTown) = (OrderOf(sees), Outpost.ZoneAt(sees.XCm, sees.ZCm) == Zone.Town);
        return (order, sees.Ore) switch
        {
            (OrderIs.Yours, > 0) => At(GoalIs.Deliver, OutpostPlace.Board),
            (_, > 0) when !NobodyBuys(sees) => At(GoalIs.Sell, OutpostPlace.Counter),
            (OrderIs.Free, _) when now.SiloOre > 0 => At(GoalIs.TakeOrder, OutpostPlace.Board),
            (OrderIs.Yours, _) when inTown && sees.Carried.Count == 0 && sees.LockerRows.Any(r => r.InLocker) => At(GoalIs.Pack, OutpostPlace.Locker),
            (OrderIs.Yours, _) when sees.HasSilo && now.SiloOre > 0 => To(GoalIs.Fetch, Silo.XCm, Silo.ZCm),
            _ => null,
        };

        Goal At(GoalIs what, OutpostPlace place)
        {
            var spot = Outpost.Of(place);
            return To(what, spot.XCm, spot.ZCm);
        }

        Goal To(GoalIs what, int xCm, int zCm) => new(what, SideOf(sees, xCm, zCm), (int)Math.Round(Math.Sqrt(Squared(sees, xCm, zCm)) / 100));
    }
}
