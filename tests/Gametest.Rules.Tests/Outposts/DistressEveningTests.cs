using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

// Evenings by chance, as the review of 24 December 2026 ran them: three players fall, call, wake, empty backpacks, close their
// windows and walk over the border, while the ledger is silent or deaf or slow and cell servers fall. The sum is counted after
// every event, and in the end nobody lies there and every cell server and every screen agrees with the ledger.
public class DistressEveningTests
{
    private const int Events = 260;
    private const int OreInAll = 350;

    private static readonly State AtSilo = DistressWorld.AtSilo;

    // The last two lie on either side of the border between the cell servers.
    private static readonly State[] Spots = [AtSilo, AtSilo with { ZCm = AtSilo.ZCm + 150 }, new(-150_150, 40_000, 0), new(-149_850, 40_000, 0)];

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 0)]
    [InlineData(3, 6)]
    [InlineData(4, 15)]
    [InlineData(5, 15)]
    [InlineData(6, 30)]
    public void AnEveningByChanceMakesAndLosesNothing(int seed, int slowTurns) => new Evening(seed, slowTurns).Play();

    private sealed class Evening
    {
        private readonly DistressWorld world = new();
        private readonly Dictionary<int, (LastSeen Last, uint Until)> away = [];
        private uint chance;

        public Evening(int seed, int slowTurns)
        {
            chance = (uint)seed;
            world.Join(1, Spots[0], 200, [1, 2]);
            world.Join(2, Spots[1], 100, [2]);
            world.Join(3, Spots[2], 50, [3]);
            world.Way = slowTurns == 0 ? null : () => Next(slowTurns + 1);
        }

        public void Play()
        {
            for (var i = 0; i < Events; i++)
            {
                OpenWindows(world.Turn);
                var player = 1 + Next(3);
                if (world.Has(player))
                {
                    Something(player);
                }

                world.Run(1 + Next(24));
                world.Holds();
            }

            (world.Silent, world.Unanswered) = (false, false);
            OpenWindows(uint.MaxValue);
            world.Run(2_300);
            world.Holds();
            for (var player = 1; player <= 3; player++)
            {
                AssertAgrees(player);
            }

            Assert.Equal(OreInAll, Enumerable.Range(1, 3).Sum(p => world.Ore(LedgerAccount.Player(p)))
                + world.Book.Things().Where(t => t.Owner == LedgerAccount.Ground).Sum(t => world.Ore("thing:" + t.Asset["crate-".Length..])));
        }

        // The same numbers in the same order on every machine (Numerical Recipes' 32-bit generator, its high bits).
        private int Next(int below)
        {
            chance = unchecked((chance * 1_664_525) + 1_013_904_223);
            return (int)((chance >> 8) % (uint)below);
        }

        private void OpenWindows(uint turn)
        {
            foreach (var (player, back) in away.Where(a => a.Value.Until <= turn).ToList())
            {
                away.Remove(player);
                world.Open(player, back.Last);
            }
        }

        private void Something(int player)
        {
            switch (Next(20))
            {
                case < 5:
                    CloseWindow(player);
                    break;
                case < 9:
                    world.Cell(player).CallForHelp(player);
                    break;
                case < 15:
                    var near = world.ToldTo<BackpackNear>(player).LastOrDefault()?.Backpack ?? 0;
                    world.Empty(player, near != 0 ? near : Backpacks.IdOf(1 + Next(3), 1 + Next(2)));
                    break;
                case 15:
                    world.Book.Book(OutpostWorld.ToTransfer(OutpostBookings.TakeFromLocker(Locker.StockOf(player)[Next(4)].Id, player, world.Turn)));
                    break;
                case 16:
                    world.Silent = !world.Silent;
                    break;
                case 17:
                    world.Unanswered = !world.Unanswered;
                    break;
                case 18:
                    world.Fall(1 + Next(2));
                    world.Run(4);
                    break;
                default:
                    WalkOrWait(player);
                    break;
            }
        }

        // One who lies there comes back as it was; one who stands comes back somewhere else, perhaps down.
        private void CloseWindow(int player)
        {
            var last = world.Close(player);
            if (last.Body != (byte)BodyState.Downed)
            {
                last = new LastSeen(Spots[Next(Spots.Length)], 100, (byte)BodyState.Healthy);
                if (Next(2) == 0)
                {
                    last = last with { Suit = 0, Body = (byte)BodyState.Downed, CalledAt = Next(2) == 0 ? world.Turn : 0 };
                }
            }

            away[player] = (last, world.Turn + 3 + (uint)Next(37));
        }

        private void WalkOrWait(int player)
        {
            var at = world.Place(player);
            if (Math.Abs(at.XCm + 150_000) < 400 && world.IsAwake(player))
            {
                world.Walk(player, at with { XCm = -300_000 - at.XCm });
                return;
            }

            world.Run(150);
        }

        private void AssertAgrees(int player)
        {
            var (cell, account) = (world.Cell(player), LedgerAccount.Player(player));
            Assert.True(world.IsAwake(player), $"player {player} lies there for ever");
            Assert.False(cell.HasPendingThings(player));
            Assert.Equal(world.Ore(account), cell.OreOf(player));
            Assert.Equal(world.Owned(account).Order(), cell.CarriedBy(player).Select(LedgerAssets.Crate).Order());
            Assert.Equal(world.Place(player), world.ClientPlace(player));
            var lies = world.Book.Things().Where(t => t.Owner == LedgerAccount.Ground && LedgerAssets.BackpackOwner(t.Asset) == player).MaxBy(t => t.Placed);
            Assert.Equal(lies is null ? 0 : int.Parse(lies.Asset["crate-".Length..], System.Globalization.CultureInfo.InvariantCulture), world.ToldTo<DistressNow>(player).Last().Backpack);
        }
    }
}
