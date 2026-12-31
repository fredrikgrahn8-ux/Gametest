using Gametest.Rules.BotCheck.Money;

namespace Gametest.Rules.Tests.BotCheck.Money;

// What the page is asked for, and the time it shows.
public class MoneyRunTests
{
    private static readonly string[] Asked = ["--registry", "Host=x", "--page", "out", "--diary", "d.jsonl"];

    [Fact]
    public void WhatIsAskedIsRead()
    {
        var plain = MoneyAsk.Of(Asked)!;
        Assert.Equal(("Host=x", "out", "d.jsonl", false, false), (plain.Registry, plain.Folder, plain.Diary, plain.Run.IsAlone, plain.Run.IsTampered));
        Assert.Empty(plain.Run.Faults);

        var all = MoneyAsk.Of(["--alone", "--fault", "sent-past", .. Asked, "--tampered", "--fault", "stopped", "--fault", "not-still", "--fault", "nothing-taken"])!;
        Assert.Equal((true, true), (all.Run.IsAlone, all.Run.IsTampered));
        Assert.Equal([MoneyFault.SentPast, MoneyFault.Stopped, MoneyFault.NotStill, MoneyFault.NothingTaken], all.Run.Faults);
    }

    // A fault that is not understood may not be passed over: the page would be green.
    [Theory]
    [InlineData("--fault")]
    [InlineData("--fault", "tired")]
    [InlineData("--fault", "0")]
    [InlineData("--fault", "SentPast")]
    [InlineData("--fault", "--alone")]
    [InlineData("--page", "elsewhere")]
    [InlineData("--slow")]
    [InlineData("more")]
    public void WhatIsNotUnderstoodIsRefused(params string[] more)
    {
        Assert.NotNull(MoneyAsk.Of(Asked));
        Assert.Null(MoneyAsk.Of([.. Asked, .. more]));
        Assert.Null(MoneyAsk.Of([.. more, .. Asked]));
    }

    [Fact]
    public void NothingThatIsNeededMayBeLeftOut()
    {
        for (var i = 0; i < Asked.Length; i += 2)
        {
            Assert.NotNull(MoneyAsk.Of(Asked));
            Assert.Null(MoneyAsk.Of([.. Asked[..i], .. Asked[(i + 2)..]]));
            Assert.Null(MoneyAsk.Of([.. Asked[..(i + 1)], string.Empty, .. Asked[(i + 2)..]]));
        }
    }

    // Winter, summer, and an evening in UTC that is the next year in Sweden.
    [Theory]
    [InlineData("2026-12-26T18:42:00Z", "2026-12-26T19:42:00+01:00")]
    [InlineData("2027-07-01T18:42:00Z", "2027-07-01T20:42:00+02:00")]
    [InlineData("2026-12-31T23:30:00Z", "2027-01-01T00:30:00+01:00")]
    public void TheTimeIsSwedish(string now, string shown)
    {
        var (at, isUtc) = MoneyClock.Of(DateTimeOffset.Parse(now, null));

        Assert.True(DateTimeOffset.Parse(shown, null).EqualsExact(at), at.ToString("O"));
        Assert.False(isUtc);
    }

    [Fact]
    public void WithoutTheTimeZonesItIsUtcAndSaysSo()
    {
        var (at, isUtc) = MoneyClock.Of(MoneyRows.T, "Europe/Nowhere");

        Assert.True(new DateTimeOffset(2026, 12, 26, 18, 42, 0, TimeSpan.Zero).EqualsExact(at), at.ToString("O"));
        Assert.True(isUtc);
    }
}
