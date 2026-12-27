using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;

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

    [Fact]
    public void GroundParsesAsItsOwnKindWithNoName()
    {
        Assert.True(LedgerAccount.TryParse("ground", out var account));
        Assert.Equal(AccountKind.Ground, account.Kind);
        Assert.Equal(string.Empty, account.Name);
        Assert.Equal("ground", account.ToString());
        Assert.Equal("ground", LedgerAccount.Ground);
    }

    [Theory]
    [InlineData("ground:")]
    [InlineData("ground:1")]
    [InlineData("Ground")]
    [InlineData("grounds")]
    public void OnlyTheExactWordIsGround(string text) => Assert.False(LedgerAccount.TryParse(text, out _));

    [Fact]
    public void PlayersAndTheGroundAreHoldersAndNothingElseIs()
    {
        Assert.True(new LedgerAccount(AccountKind.Holder, "1").IsHolder);
        Assert.True(new LedgerAccount(AccountKind.Ground, string.Empty).IsHolder);
        Assert.False(new LedgerAccount(AccountKind.Source, "trial-grant").IsHolder);
        Assert.False(new LedgerAccount(AccountKind.Sink, "trial-upkeep").IsHolder);
    }

    [Fact]
    public void TheGroundAndTheWorldPlacedSourceAreNamed()
    {
        Assert.True(LedgerNames.IsNamed(new LedgerAccount(AccountKind.Ground, string.Empty)));
        Assert.True(LedgerNames.IsNamed(new LedgerAccount(AccountKind.Source, "world-placed")));
        Assert.False(LedgerNames.IsNamed(new LedgerAccount(AccountKind.Sink, "world-placed")));
    }

    [Fact]
    public void TheWorldsOreAndTheLostSinkAreNamed()
    {
        Assert.True(LedgerNames.IsNamed(new LedgerAccount(AccountKind.Source, "world-ore")));
        Assert.True(LedgerNames.IsNamed(new LedgerAccount(AccountKind.Sink, "lost")));
        Assert.False(LedgerNames.IsNamed(new LedgerAccount(AccountKind.Sink, "world-ore")));
        Assert.False(LedgerNames.IsNamed(new LedgerAccount(AccountKind.Source, "lost")));
    }

    [Fact]
    public void AThingAccountIsThingColonItsId() => Assert.Equal("thing:7", LedgerAccount.Thing(7));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AThingAccountNeedsAPositiveId(int id) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => LedgerAccount.Thing(id));

    [Fact]
    public void AThingAccountParsesAndPrintsBack()
    {
        Assert.True(LedgerAccount.TryParse("thing:7", out var account));
        Assert.Equal(AccountKind.Thing, account.Kind);
        Assert.Equal("7", account.Name);
        Assert.Equal("thing:7", account.ToString());
    }

    [Theory]
    [InlineData("thing:0")]
    [InlineData("thing:07")]
    [InlineData("thing:")]
    [InlineData("thing:-1")]
    [InlineData("thing:x")]
    [InlineData("thing:2147483648")]
    public void AMalformedThingAccountDoesNotParse(string text) =>
        Assert.False(LedgerAccount.TryParse(text, out _));

    [Fact]
    public void AThingAccountIsAHolder()
    {
        Assert.True(LedgerAccount.TryParse("thing:7", out var account));
        Assert.True(account.IsHolder);
    }

    private static LedgerAccount Read(string text)
    {
        Assert.True(LedgerAccount.TryParse(text, out var account));
        return account;
    }

    [Fact]
    public void TheSiloTakesAThingButNoBackpack()
    {
        var silo = Read(LedgerAccount.Thing(Silo.ThingId));

        Assert.True(silo.IsSilo);
        Assert.False(silo.IsBackpack);
        Assert.True(silo.Takes(LedgerAssets.Ore));
        Assert.True(silo.Takes(LedgerAssets.Crate(7)));
        Assert.False(silo.Takes(LedgerAssets.Crate(Backpacks.IdOf(1, 1))));
        Assert.False(silo.Takes(LedgerAssets.Paper(1)));
    }

    // Neither the things beside the silo's own number, nor another kind of account with the same number.
    [Theory]
    [InlineData("thing:7", false)]
    [InlineData("thing:999999", false)]
    [InlineData("thing:1000001", false)]
    [InlineData("thing:10000000", false)]
    [InlineData("order:1000000", false)]
    [InlineData("player:1000000", true)]
    [InlineData("locker:1000000", true)]
    public void AnotherThingStillTakesNone(string text, bool takesAThing)
    {
        var account = Read(text);

        Assert.False(account.IsSilo);
        Assert.Equal(takesAThing, account.Takes(LedgerAssets.Crate(8)));
    }

    [Fact]
    public void WhatIsThrownAwayGoesToASinkThatIsNamed()
    {
        var gone = Read(LedgerAccount.ThrownAway);

        Assert.Equal((AccountKind.Sink, "thrown-away"), (gone.Kind, gone.Name));
        Assert.True(LedgerNames.IsNamed(gone));
        Assert.False(gone.IsHolder);
        Assert.False(LedgerNames.IsNamed(new LedgerAccount(AccountKind.Source, "thrown-away")));
    }
}
