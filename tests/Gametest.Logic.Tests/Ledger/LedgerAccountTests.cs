using Gametest.Logic.Ledger;

namespace Gametest.Logic.Tests.Ledger;

public class LedgerAccountTests
{
    [Theory]
    [InlineData("player:0", AccountKind.Holder, "0")]
    [InlineData("player:42", AccountKind.Holder, "42")]
    [InlineData("source:trial-grant", AccountKind.Source, "trial-grant")]
    [InlineData("sink:trial-upkeep", AccountKind.Sink, "trial-upkeep")]
    public void AllThreeKindsParseAndPrintBack(string text, AccountKind kind, string name)
    {
        Assert.True(LedgerAccount.TryParse(text, out var account));
        Assert.Equal(kind, account.Kind);
        Assert.Equal(name, account.Name);
        Assert.Equal(text, account.ToString());
    }

    [Theory]
    [InlineData("player:-1")]
    [InlineData("player:x")]
    [InlineData("player:")]
    [InlineData("player:007")]
    [InlineData("player:+1")]
    [InlineData("player:99999999999")]
    [InlineData("source:")]
    [InlineData("sink:")]
    [InlineData("source:Grant")]
    [InlineData("sink:a b")]
    [InlineData("bank:1")]
    [InlineData("")]
    [InlineData("player")]
    public void BadTextDoesNotParse(string text)
    {
        Assert.False(LedgerAccount.TryParse(text, out var account));
        Assert.Equal(default, account);
    }

    [Fact]
    public void NullDoesNotParse() => Assert.False(LedgerAccount.TryParse(null, out _));

    [Fact]
    public void APlayerAccountIsWrittenWithItsId() => Assert.Equal("player:7", LedgerAccount.Player(7));

    [Fact]
    public void OnlyTheListedSourcesAndSinksAreNamed()
    {
        Assert.True(LedgerNames.IsNamed(new LedgerAccount(AccountKind.Holder, "1")));
        Assert.True(LedgerNames.IsNamed(new LedgerAccount(AccountKind.Source, "trial-grant")));
        Assert.True(LedgerNames.IsNamed(new LedgerAccount(AccountKind.Sink, "trial-upkeep")));
        Assert.False(LedgerNames.IsNamed(new LedgerAccount(AccountKind.Source, "free-money")));
        Assert.False(LedgerNames.IsNamed(new LedgerAccount(AccountKind.Sink, "trial-grant")));
        Assert.False(LedgerNames.IsNamed(new LedgerAccount(AccountKind.Source, "trial-upkeep")));
    }
}
