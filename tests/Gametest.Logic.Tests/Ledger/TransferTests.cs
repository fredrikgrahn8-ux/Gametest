using Gametest.Logic.Ledger;

namespace Gametest.Logic.Tests.Ledger;

public class TransferTests
{
    private static Transfer Make(
        string key = "k1",
        string from = "source:trial-grant",
        string to = "player:1",
        long amount = 10,
        string reason = "grant") => new(key, from, to, amount, reason);

    [Fact]
    public void AValidTransferIsBooked() => Assert.Equal(BookOutcome.Booked, Transfer.Check(Make()));

    [Theory]
    [InlineData(0, BookOutcome.Invalid)]
    [InlineData(1, BookOutcome.Booked)]
    [InlineData(1_000_000, BookOutcome.Booked)]
    [InlineData(1_000_001, BookOutcome.Invalid)]
    [InlineData(-5, BookOutcome.Invalid)]
    public void TheAmountIsOneToAMillion(long amount, BookOutcome expected) =>
        Assert.Equal(expected, Transfer.Check(Make(amount: amount)));

    [Theory]
    [InlineData(1, BookOutcome.Booked)]
    [InlineData(96, BookOutcome.Booked)]
    [InlineData(97, BookOutcome.Invalid)]
    [InlineData(0, BookOutcome.Invalid)]
    public void TheKeyIsOneToNinetySixCharacters(int length, BookOutcome expected) =>
        Assert.Equal(expected, Transfer.Check(Make(key: new string('a', length))));

    [Theory]
    [InlineData("a-b:c.d9", BookOutcome.Booked)]
    [InlineData("A", BookOutcome.Invalid)]
    [InlineData("a b", BookOutcome.Invalid)]
    [InlineData("a_b", BookOutcome.Invalid)]
    [InlineData("a/b", BookOutcome.Invalid)]
    public void TheKeyUsesOnlyItsAlphabet(string key, BookOutcome expected) =>
        Assert.Equal(expected, Transfer.Check(Make(key: key)));

    [Fact]
    public void ANullKeyIsInvalid() => Assert.Equal(BookOutcome.Invalid, Transfer.Check(Make(key: null!)));

    [Theory]
    [InlineData(0, BookOutcome.Booked)]
    [InlineData(64, BookOutcome.Booked)]
    [InlineData(65, BookOutcome.Invalid)]
    public void TheReasonIsUpToSixtyFourCharacters(int length, BookOutcome expected) =>
        Assert.Equal(expected, Transfer.Check(Make(reason: new string('r', length))));

    [Fact]
    public void ANullReasonIsInvalid() => Assert.Equal(BookOutcome.Invalid, Transfer.Check(Make(reason: null!)));

    [Fact]
    public void FromAndToMustDiffer() =>
        Assert.Equal(BookOutcome.Invalid, Transfer.Check(Make(from: "player:1", to: "player:1")));

    [Fact]
    public void ASinkCannotGive() =>
        Assert.Equal(BookOutcome.Invalid, Transfer.Check(Make(from: "sink:trial-upkeep", to: "player:1")));

    [Fact]
    public void ASourceCannotReceive() =>
        Assert.Equal(BookOutcome.Invalid, Transfer.Check(Make(from: "player:1", to: "source:trial-grant")));

    [Fact]
    public void ASourceMayPayASinkDirectly() =>
        Assert.Equal(BookOutcome.Booked, Transfer.Check(Make(from: "source:trial-grant", to: "sink:trial-upkeep")));

    [Fact]
    public void AHolderCanPayAHolderAndASink()
    {
        Assert.Equal(BookOutcome.Booked, Transfer.Check(Make(from: "player:1", to: "player:2")));
        Assert.Equal(BookOutcome.Booked, Transfer.Check(Make(from: "player:1", to: "sink:trial-upkeep")));
    }

    [Theory]
    [InlineData("source:free-money", "player:1")]
    [InlineData("source:trial-grant", "sink:bottomless")]
    [InlineData("bank:1", "player:1")]
    [InlineData("player:1", "player:x")]
    [InlineData("player:1", "")]
    public void AnUnnamedOrMalformedAccountIsUnknown(string from, string to) =>
        Assert.Equal(BookOutcome.UnknownAccount, Transfer.Check(Make(from: from, to: to)));

    [Fact]
    public void AnInvalidFieldIsReportedBeforeAnUnknownAccount() =>
        Assert.Equal(BookOutcome.Invalid, Transfer.Check(Make(from: "bank:1", amount: 0)));

    [Fact]
    public void ANullTransferThrows() => Assert.Throws<ArgumentNullException>(() => Transfer.Check(null!));

    [Fact]
    public void TheOutcomesHaveTheirWireValues()
    {
        Assert.Equal(0, (byte)BookOutcome.Booked);
        Assert.Equal(1, (byte)BookOutcome.Duplicate);
        Assert.Equal(2, (byte)BookOutcome.Invalid);
        Assert.Equal(3, (byte)BookOutcome.UnknownAccount);
        Assert.Equal(4, (byte)BookOutcome.Lacking);
        Assert.Equal(6, (byte)BookOutcome.Changed);
    }

    private static Transfer Thing(string from = "source:world-placed", string to = "ground", long amount = 1, string asset = "crate-1") =>
        new("place-crate-1", from, to, amount, "place", asset);

    [Fact]
    public void TheAssetIsCellsUnlessSaid() => Assert.Equal("cells", Make().Asset);

    [Theory]
    [InlineData("cells", BookOutcome.Booked)]
    [InlineData("crate-1", BookOutcome.Booked)]
    [InlineData("crate-2147483647", BookOutcome.Booked)]
    [InlineData("crate-2147483648", BookOutcome.Invalid)]
    [InlineData("crate-0", BookOutcome.Invalid)]
    [InlineData("crate-01", BookOutcome.Invalid)]
    [InlineData("crate--1", BookOutcome.Invalid)]
    [InlineData("crate-+1", BookOutcome.Invalid)]
    [InlineData("crate-", BookOutcome.Invalid)]
    [InlineData("crate-1a", BookOutcome.Invalid)]
    [InlineData("crate-١", BookOutcome.Invalid)]
    [InlineData("Cells", BookOutcome.Invalid)]
    [InlineData("cell", BookOutcome.Invalid)]
    [InlineData("crate1", BookOutcome.Invalid)]
    [InlineData("box-1", BookOutcome.Invalid)]
    [InlineData("", BookOutcome.Invalid)]
    public void TheAssetIsCellsOrACrateWithACanonicalPositiveId(string asset, BookOutcome expected) =>
        Assert.Equal(expected, Transfer.Check(asset == "cells" ? Make(amount: 1) with { Asset = asset } : Thing(asset: asset)));

    [Fact]
    public void ANullAssetIsInvalid() => Assert.Equal(BookOutcome.Invalid, Transfer.Check(Make() with { Asset = null! }));

    [Theory]
    [InlineData(0, BookOutcome.Invalid)]
    [InlineData(1, BookOutcome.Booked)]
    [InlineData(2, BookOutcome.Invalid)]
    public void AThingMovesExactlyOne(long amount, BookOutcome expected) =>
        Assert.Equal(expected, Transfer.Check(Thing(amount: amount)));

    [Fact]
    public void ABadAssetIsReportedBeforeAnUnknownAccount() =>
        Assert.Equal(BookOutcome.Invalid, Transfer.Check(Thing(from: "bank:1", asset: "crate-0")));

    [Theory]
    [InlineData("source:world-placed", "ground")]
    [InlineData("ground", "player:1")]
    [InlineData("player:1", "ground")]
    [InlineData("player:1", "player:2")]
    [InlineData("ground", "sink:trial-upkeep")]
    public void AThingMovesBetweenTheGroundPlayersSourcesAndSinks(string from, string to) =>
        Assert.Equal(BookOutcome.Booked, Transfer.Check(Thing(from: from, to: to)));

    [Theory]
    [InlineData("source:trial-grant", "ground")]
    [InlineData("ground", "player:1")]
    [InlineData("player:1", "ground")]
    [InlineData("ground", "sink:trial-upkeep")]
    public void TheGroundHoldsNoCells(string from, string to) =>
        Assert.Equal(BookOutcome.Invalid, Transfer.Check(Make(from: from, to: to)));

    [Fact]
    public void TheGroundCannotGiveToItself() =>
        Assert.Equal(BookOutcome.Invalid, Transfer.Check(Thing(from: "ground", to: "ground")));

    [Fact]
    public void ACrateAssetIsWrittenWithItsId()
    {
        Assert.Equal("crate-7", LedgerAssets.Crate(7));
        Assert.True(LedgerAssets.IsThing("crate-7"));
        Assert.False(LedgerAssets.IsThing("cells"));
        Assert.False(LedgerAssets.IsThing(null));
        Assert.Throws<ArgumentOutOfRangeException>(() => LedgerAssets.Crate(0));
    }

    [Fact]
    public void TheWorldChargesAThingAccountWithCells() =>
        Assert.Equal(BookOutcome.Booked, Transfer.Check(Make(from: "source:world-charged", to: "thing:7", amount: 10_000)));

    [Theory]
    [InlineData("ground", "thing:7")]
    [InlineData("thing:7", "player:1")]
    public void ACrateNeverMovesFromOrToAThingAccount(string from, string to) =>
        Assert.Equal(BookOutcome.Invalid, Transfer.Check(new Transfer("k1", from, to, 1, "thing", "crate-7")));

    [Fact]
    public void AMisspeltChargeSourceIsUnknown() =>
        Assert.Equal(BookOutcome.UnknownAccount, Transfer.Check(Make(from: "source:world-chargd", to: "thing:7")));

    [Fact]
    public void AThingAccountMayGiveCellsToAPlayer() =>
        Assert.Equal(BookOutcome.Booked, Transfer.Check(Make(from: "thing:7", to: "player:1", amount: 5)));

    [Fact]
    public void ACellsTransferFromAThingToTheBurnedSinkIsBooked() =>
        Assert.Equal(BookOutcome.Booked, Transfer.Check(Make(from: "thing:7", to: "sink:burned", amount: 5)));

    [Fact]
    public void AMisspeltBurnedSinkIsUnknown() =>
        Assert.Equal(BookOutcome.UnknownAccount, Transfer.Check(Make(from: "thing:7", to: "sink:burnt", amount: 5)));

    [Fact]
    public void ACrateFromAPlayerToTheBurnedSinkIsBooked() =>
        Assert.Equal(BookOutcome.Booked, Transfer.Check(new Transfer("k1", "player:1", "sink:burned", 1, "x", "crate-7")));

    [Fact]
    public void OreGoesBetweenASourceAThingAndASink()
    {
        Assert.Equal(BookOutcome.Booked, Transfer.Check(new("o1", "source:world-ore", "thing:1000000", 1000, "fill", "ore")));
        Assert.Equal(BookOutcome.Booked, Transfer.Check(new("o2", "thing:1000000", "sink:lost", 100, "lost", "ore")));
        Assert.Equal(BookOutcome.Booked, Transfer.Check(new("o3", "thing:1000000", "player:1", 100, "take", "ore")));
    }

    [Fact]
    public void OreNeverLiesOnTheGround()
    {
        Assert.Equal(BookOutcome.Invalid, Transfer.Check(new("o1", "player:1", "ground", 5, "drop", "ore")));
        Assert.Equal(BookOutcome.Invalid, Transfer.Check(new("o2", "ground", "player:1", 5, "take", "ore")));
    }

    [Fact]
    public void MoreThanOneOreMoves()
    {
        Assert.Equal(BookOutcome.Booked, Transfer.Check(new("o1", "source:world-ore", "player:1", 100, "fill", "ore")));
        Assert.Equal(BookOutcome.Invalid, Transfer.Check(new("c1", "player:1", "player:2", 2, "crate", "crate-1")));
        Assert.Equal(BookOutcome.Booked, Transfer.Check(new("c2", "player:1", "player:2", 1, "crate", "crate-1")));
    }
}
