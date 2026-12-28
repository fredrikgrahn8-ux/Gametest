using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

// Evenings by chance, as DistressEveningTests, in a world where a body stands on when its window is closed: three players close
// their windows at any moment and open them again while the body stands, as it goes, or long after; they fall and are helped up
// with and without a window, while the ledger is silent or deaf or slow and cell servers fall. The sum is counted after every
// event, also when a window closes between a press and the ledger's answer to it; nobody is anywhere twice, everybody comes back where they stood, and in the end no body is left without its window.
public class LeavingEveningTests
{
    private const int Events = 260;
    private const uint LongestAway = 400;

    // Within reach of what is left in it, once it is open.
    private static readonly State AtSilo = new(Silo.XCm - 250, Silo.ZCm, 9_000);

    // The third and the fourth lie on either side of the border between the cell servers, and the last is in town.
    private static readonly State[] Spots = [AtSilo, AtSilo with { ZCm = AtSilo.ZCm + 150 }, new(-150_150, 40_000, 0), new(-149_850, 40_000, 0), OutpostWorld.AtCounter];

    // What the lift left is fetched in the first four; in the last two it does not come to that.
    [Theory]
    [InlineData(1, 0, true)]
    [InlineData(2, 0, true)]
    [InlineData(3, 6, true)]
    [InlineData(4, 15, true)]
    [InlineData(5, 15, false)]
    [InlineData(6, 30, false)]
    public void AnEveningOfClosedWindowsMakesAndLosesNothing(int seed, int slowTurns, bool isFetched) => Assert.Equal(isFetched, new Evening(seed, slowTurns).Play());

    // The same with the box: ore and things are put in the open silo, taken out of it and thrown away at any moment, and half of the
    // windows are closed right after such a press. What came of it is the ledger's to say, and in the end all agree with that.
    [Fact]
    public void EveningsAtTheBoxWithClosedWindowsMakeAndLoseNothing()
    {
        string[] ways = ["box-in-", "box-out-", "stow-ore-", "fetch-ore-", "throw-"];
        var booked = new int[ways.Length];
        foreach (var (seed, slowTurns) in new[] { (7, 0), (8, 0), (9, 6), (10, 6), (11, 15), (12, 15), (13, 30), (14, 30) })
        {
            var evening = new Evening(seed, slowTurns, hasBox: true);
            evening.Play();
            for (var way = 0; way < ways.Length; way++)
            {
                booked[way] += evening.Booked(ways[way]);
            }
        }

        Assert.All(booked, count => Assert.InRange(count, 8, int.MaxValue));
    }

    // The lift leaves 25, and both log out where they stand. What was left lies there when they are gone, and in the next evening
    // one of them takes it, but not before the ledger has said what each has: a press before that is told to wait.
    [Fact]
    public void WhatTheLiftLeftLiesThereWhenBothHaveGoneAndComeBack()
    {
        var world = new DistressWorld(logOut: true);
        world.OpenSilo(450, 525);
        world.Join(1, AtSilo);
        world.Join(2, AtSilo with { ZCm = AtSilo.ZCm + 150 });
        foreach (var player in new[] { 1, 2 })
        {
            world.Cell(player).AskLogOut(player, true);
        }

        world.Run((LogOut.Seconds * 1_000 / TurnClock.TurnMilliseconds) + 2);
        Assert.False(world.Has(1) || world.Has(2));
        world.Run(300);
        Assert.Equal(25, world.Ore(LedgerAccount.Thing(Silo.ThingId)));

        world.OpenWindow(1, world.Turn);
        world.OpenWindow(2, world.Turn);
        world.Run(1);
        Assert.All(world.Opened, o => Assert.True(o.HadGone && Silo.InReach(o.At.XCm, o.At.ZCm)));
        Assert.Equal(new((byte)EmptiedWhat.OneAtATime), world.Fetch(1));
        world.Run((int)Cell.ThingsAskEveryTurns + 1);
        Assert.Null(world.Fetch(1));
        world.Run(60);

        Assert.Equal((475, 525, 0), (world.Cell(1).OreOf(1), world.Cell(2).OreOf(2), world.Cell(1).SiloOre));
        Assert.Equal((475L, 525L, 0L), (world.Ore(LedgerAccount.Player(1)), world.Ore(LedgerAccount.Player(2)), world.Ore(LedgerAccount.Thing(Silo.ThingId))));
        world.Holds();
    }

    private sealed class Evening
    {
        private readonly DistressWorld world = new(logOut: true);

        // Where the body of a closed window stood, while nothing has moved it.
        private readonly Dictionary<int, State> stoodAt = [];
        private uint chance;
        private int opened;

        // Whether the open silo is used as a box as well.
        private readonly bool hasBox;

        public Evening(int seed, int slowTurns, bool hasBox = false)
        {
            chance = (uint)seed;
            this.hasBox = hasBox;
            if (hasBox)
            {
                world.OpenSilo(300, 200);
            }

            world.Join(1, Spots[0], hasBox ? 0 : 200, [1, 2]);
            world.Join(2, Spots[1], hasBox ? 0 : 100, [2]);
            world.Join(3, Spots[2], 50, [3]);
            world.Way = slowTurns == 0 ? null : () => Next(slowTurns + 1);
        }

        // Whether anybody fetched what the lift left.
        public bool Play()
        {
            for (var i = 0; i < Events; i++)
            {
                var player = 1 + Next(3);
                FetchWhatIsLeft();
                if (world.HasWindow(player) && world.Has(player))
                {
                    Something(player);
                }
                else if (world.Has(player) && Next(3) == 0)
                {
                    HitOrHelp(player);
                }

                Run(1 + Next(24));
                world.Holds();
            }

            Assert.Contains(world.Opened, o => o.HadGone);
            Assert.Contains(world.Opened, o => !o.HadGone);
            (world.Silent, world.Unanswered) = (false, false);
            Run((int)LongestAway);
            EndWithoutAWindow();
            return world.Booked("fetch-").Any();
        }

        public int Booked(string way) => world.Booked(way).Count();

        // Every window is closed. One who lies there without having called wakes in three minutes, and goes; and then all come back.
        private void EndWithoutAWindow()
        {
            for (var player = 1; player <= 3; player++)
            {
                stoodAt.Remove(player);
                world.CloseWindow(player);
            }

            Run(2_300);
            world.Holds();
            Assert.All(Enumerable.Range(1, 3), p => Assert.False(world.Has(p), $"the body of player {p} stands for ever"));
            for (var player = 1; player <= 3; player++)
            {
                world.OpenWindow(player, world.Turn);
            }

            Run(100);
            world.Holds();
            for (var player = 1; player <= 3; player++)
            {
                AssertAgrees(player);
            }

            if (hasBox)
            {
                var silo = LedgerAccount.Thing(Silo.ThingId);
                Assert.Equal(world.Ore(silo), world.CellOf(2).SiloOre);
                Assert.All(Enumerable.Range(1, 3), p => Assert.Equal(world.Owned(silo).Length, world.Cell(p).JobOf(p)!.Inside));
            }

            // On the players, sold, still in the silo, thrown away, or in a backpack that lies where its owner fell: there is no more, and no less.
            Assert.Equal(Silo.Ore, Enumerable.Range(1, 3).Sum(p => world.Ore(LedgerAccount.Player(p)))
                + world.Ore(LedgerAccount.Actor(Buyer.Name)) + world.Ore(LedgerAccount.Thing(Silo.ThingId)) + world.Ore(BoxBookings.ThrownAway)
                + world.Book.Things().Where(t => t.Owner == LedgerAccount.Ground).Sum(t => world.Ore("thing:" + t.Asset["crate-".Length..])));
        }

        // The same numbers in the same order on every machine (Numerical Recipes' 32-bit generator, its high bits).
        private int Next(int below)
        {
            chance = unchecked((chance * 1_664_525) + 1_013_904_223);
            return (int)((chance >> 8) % (uint)below);
        }

        private void Run(int turns)
        {
            for (var i = 0; i < turns; i++)
            {
                world.Run(1);
                Assert.All(Enumerable.Range(1, 3), p => Assert.InRange(world.Bodies(p), 0, 1));
                for (; opened < world.Opened.Count; opened++)
                {
                    AssertStandsWhereItStood(world.Opened[opened]);
                }
            }
        }

        // Whoever woke meanwhile did so in town.
        private void AssertStandsWhereItStood((uint Turn, int Player, State At, bool HadGone) window)
        {
            var wakes = DistressSignal.WakesAt(window.Player);
            if (stoodAt.Remove(window.Player, out var stood) && (window.At.XCm, window.At.ZCm) != wakes)
            {
                Assert.Equal(stood, window.At);
            }

            Assert.Equal(window.At, world.ClientPlace(window.Player));
        }

        private void Something(int player)
        {
            var cell = world.Cell(player);
            switch (Next(28))
            {
                case < 7:
                    CloseWindow(player);
                    break;
                case 7:
                    LogOut(player);
                    break;
                case < 10:
                    HitOrHelp(player);
                    break;
                case < 12:
                    cell.CallForHelp(player);
                    break;
                case < 16:
                    var near = world.ToldTo<BackpackNear>(player).LastOrDefault()?.Backpack ?? 0;
                    world.Empty(player, near != 0 ? near : Backpacks.IdOf(1 + Next(3), 1 + Next(2)));
                    break;
                case 16:
                    world.Book.Book(OutpostWorld.ToTransfer(OutpostBookings.TakeFromLocker(Locker.StockOf(player)[Next(4)].Id, player, world.Turn)));
                    break;
                case 17:
                    world.Silent = !world.Silent;
                    break;
                case 18:
                    world.Unanswered = !world.Unanswered;
                    break;
                case 19:
                    world.Fall(1 + Next(2));
                    Run(4);
                    break;
                case < 22:
                    Move(player);
                    break;
                case < 26:
                    Press(player);
                    break;
                default:
                    WalkOrWait(player);
                    break;
            }
        }

        // Whoever stands at the open silo asks for what the lift left there, after every event and by no chance. It says no to most.
        private void FetchWhatIsLeft()
        {
            foreach (var player in Enumerable.Range(1, 3).Where(p => world.Has(p) && world.HasWindow(p) && Silo.InReach(world.Place(p).XCm, world.Place(p).ZCm)))
            {
                if (hasBox)
                {
                    AtTheBox(player);
                    continue;
                }

                world.Press(player, (cell, by) => cell.TryFetchOre(player, by, world.Turn).Booking);
            }
        }

        // Something of the player's goes on its way to the ledger, where it stands where that can be done.
        private void Press(int player)
        {
            var other = 1 + (player % 3);
            if (hasBox && AtTheBox(player))
            {
                return;
            }

            switch (Next(6))
            {
                case 0:
                    world.Press(player, (cell, _) => cell.TryPickUp(player, 0, world.Turn).Booking);
                    break;
                case 1:
                    world.Press(player, (cell, _) => cell.TryPutDown(player, 0, world.Turn).Booking);
                    break;
                case 2:
                    world.Press(player, (cell, _) => cell.TryGive(player, 0, other, world.Turn).Booking);
                    break;
                case 3:
                    world.Press(player, (cell, by) => cell.TrySell(player, by, world.Turn).Booking);
                    break;
                case 4:
                    world.Press(player, (cell, _) => cell.TryMoveLocker(player, Locker.StockOf(player)[Next(4)].Id, true, world.Turn).Booking);
                    break;
                default:
                    world.Lift(player, 100);
                    break;
            }
        }

        // One thing or a square of ore over, or away for good; not where there is no open silo.
        private bool AtTheBox(int player)
        {
            if (!world.HasWindow(player) || !Silo.InReach(world.Place(player).XCm, world.Place(player).ZCm))
            {
                return false;
            }

            world.Beside(player, BesideDo.Open);
            var what = Next(5);
            string[] there = [.. world.Owned(what < 3 ? LedgerAccount.Player(player) : LedgerAccount.Thing(Silo.ThingId)).Order(StringComparer.Ordinal)];

            // Mostly what is there to be moved; now and then any thing at all, and else ore.
            var thing = Next(5) == 0 ? Locker.StockOf(1 + Next(3))[Next(4)].Id
                : Next(3) == 0 || there.Length == 0 ? 0
                : int.Parse(there[Next(there.Length)]["crate-".Length..], System.Globalization.CultureInfo.InvariantCulture);
            switch (what)
            {
                case 0:
                    world.Press(player, (cell, by) => thing == 0 ? cell.TryThrowOreAway(player, 50, by, world.Turn).Booking : cell.TryThrowAway(player, thing, by, world.Turn).Booking);
                    break;
                case < 3:
                    world.Beside(player, BesideDo.In, thing, 50);
                    break;
                default:
                    world.Beside(player, BesideDo.Out, thing);
                    break;
            }

            return true;
        }

        // At any moment, half of them right after a press that the ledger has not answered. A quarter are back in the turn
        // before the body goes, in that turn or the one after.
        private void CloseWindow(int player)
        {
            if (Next(2) == 0)
            {
                Press(player);
                Run(Next(2));
            }

            stoodAt[player] = world.Place(player);
            world.CloseWindow(player);
            var goes = world.Cell(player).SaveOf(player)!.LeavesAt;
            world.OpenWindow(player, goes != 0 && Next(4) == 0 ? goes - 1 + (uint)Next(3) : world.Turn + (uint)Next((int)LongestAway + 1));
        }

        // By the card: it goes in thirty seconds if nothing comes between, and is opened again a while after either way.
        private void LogOut(int player)
        {
            world.Cell(player).AskLogOut(player, true);
            Run(Next(320));
            stoodAt.Remove(player);
            if (world.HasWindow(player))
            {
                world.CloseWindow(player);
            }

            world.OpenWindow(player, world.Turn + (uint)Next(50));
        }

        // One who stands is shot down, and one who lies there is helped up; not while anything of theirs is on its way, since
        // that would be another hand-over than a cell server makes.
        private void HitOrHelp(int player)
        {
            if (world.Cell(player).HasPendingThings(player))
            {
                return;
            }

            var isUp = world.IsAwake(player);
            world.Change(player, h => h with { Suit = isUp ? (byte)0 : (byte)50, Body = (byte)(isUp ? BodyState.Downed : BodyState.Healthy), DownedAt = 0, CalledAt = 0 });
        }

        private void Move(int player)
        {
            if (!world.Cell(player).HasPendingThings(player))
            {
                var spot = Spots[Next(Spots.Length)];
                world.Change(player, h => h with { State = spot });
            }
        }

        private void WalkOrWait(int player)
        {
            var at = world.Place(player);
            if (Math.Abs(at.XCm + 150_000) < 400 && world.IsAwake(player))
            {
                world.Walk(player, at with { XCm = -300_000 - at.XCm });
                return;
            }

            Run(150);
        }

        private void AssertAgrees(int player)
        {
            var (cell, account) = (world.Cell(player), LedgerAccount.Player(player));
            Assert.True(world.IsAwake(player), $"player {player} lies there for ever");
            Assert.True(world.HasWindow(player));
            Assert.False(cell.IsAway(player) || cell.HasPendingThings(player));
            Assert.Equal(world.Ore(account), cell.OreOf(player));
            Assert.Equal(world.Owned(account).Order(), cell.CarriedBy(player).Select(LedgerAssets.Crate).Order());
            Assert.Equal(world.Place(player), world.ClientPlace(player));
            var lies = world.Book.Things().Where(t => t.Owner == LedgerAccount.Ground && LedgerAssets.BackpackOwner(t.Asset) == player).MaxBy(t => t.Placed);
            Assert.Equal(lies is null ? 0 : int.Parse(lies.Asset["crate-".Length..], System.Globalization.CultureInfo.InvariantCulture), world.ToldTo<DistressNow>(player).Last().Backpack);
        }
    }
}
