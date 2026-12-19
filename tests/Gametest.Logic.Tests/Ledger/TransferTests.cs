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
    }
}
