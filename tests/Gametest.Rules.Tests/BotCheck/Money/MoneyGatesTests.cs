using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Rules.BotCheck.Money;

namespace Gametest.Rules.Tests.BotCheck.Money;

// The ways into the world and out of it: a reason, a source or a sink, and the one at the other end, all three together.
// That every booking of the game goes by one of them is in MoneyPageTests, EveryWayAndEndingHasWords.
public class MoneyGatesTests
{
    private const string Silo = "thing:1000000";

    private static readonly (string Asset, string Reason, string From, string To)[] Right =
    [
        (LedgerAssets.Cells, "starting capital", "source:world-capital", "actor:buyer"),
        (LedgerAssets.Cells, "set aside by the foundry", "source:world-capital", "order:1"),
        (LedgerAssets.Cells, "starting kit", "source:starting-kit", "thing:7"),
        (LedgerAssets.Cells, "world charged", "source:world-charged", "thing:7"),
        (LedgerAssets.Cells, "burned", "thing:7", "sink:burned"),
        (LedgerAssets.Cells, "thrown away", "thing:7", "sink:thrown-away"),
        (LedgerAssets.Ore, "thrown away", "player:1", "sink:thrown-away"),
        (LedgerAssets.Ore, "world filled", "source:world-ore", Silo),
        (LedgerAssets.Ore, "lost working fast", Silo, "sink:lost"),
    ];

    // Each of them, and none with another's other end, turned round, or with the other asset.
    [Fact]
    public void EachWayHasItsOwnTwoEnds()
    {
        string[] others = ["player:1", "actor:buyer", "actor:foundry", "order:1", "thing:7", Silo, LedgerAccount.Thing(Backpacks.IdOf(1, 1)), "source:world-ore", "sink:burned", "not an account"];
        foreach (var (asset, reason, from, to) in Right)
        {
            Assert.True(MoneyGates.IsRight(asset, reason, from, to), reason);
            Assert.False(MoneyGates.IsRight(asset == LedgerAssets.Ore ? LedgerAssets.Cells : LedgerAssets.Ore, reason, from, to), reason);
            Assert.False(MoneyGates.IsRight(asset, reason, to, from), $"{reason}, turned round");
            Assert.False(MoneyGates.IsRight(asset, "delivered on the order", from, to), $"{from} to {to}");
            var isIn = from.StartsWith("source:", StringComparison.Ordinal);
            foreach (var other in others.Where(o => o != (isIn ? to : from)))
            {
                Assert.False(isIn ? MoneyGates.IsRight(asset, reason, from, other) : MoneyGates.IsRight(asset, reason, other, to), $"{reason}: {other}");
            }
        }
    }

    // What stays in the world is not asked here: who has it is on the page.
    [Fact]
    public void WhatStaysInTheWorldGoesThroughNoGate() => Assert.True(MoneyGates.IsRight(LedgerAssets.Cells, "whatever", "player:1", "player:2"));
}
