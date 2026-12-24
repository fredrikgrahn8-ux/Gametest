namespace Gametest.Rules.Tests;

public class PersonsTests
{
    private static readonly byte[] One = [1, 2, 3];
    private static readonly byte[] Two = [1, 2, 4];

    private readonly Persons persons = new();

    [Fact]
    public void OneWhoComesAgainWithItsKeyIsTheSamePlayer()
    {
        Assert.Equal((1, false, 0L, false), persons.Come(One, 0));
        Assert.Equal((2, false, 0L, false), persons.Come(Two, 10));
        persons.Leave(1, 1_000);

        Assert.Equal((1, true, 0L, false), persons.Come(One, 1_000 + Persons.QuietMs));
        persons.Leave(1, 90_000);
        Assert.Equal((1, true, Persons.QuietMs - 400, false), persons.Come(One, 90_400));
    }

    // Killed and opened at once, or opened twice: the older connection goes, the new one waits, and it is the same player with
    // what is that player's. Never a stranger, and never two.
    [Fact]
    public void AKeyThatIsConnectedNowDropsTheOlderAndWaits()
    {
        persons.Come(One, 0);

        Assert.Equal((1, true, Persons.QuietMs, true), persons.Come(One, 10));
        Assert.Equal((1, true, Persons.QuietMs, true), persons.Come(One, 2_000));

        // The one that is here now leaves as any other does.
        persons.Leave(1, 50_000);
        Assert.Equal((1, true, Persons.QuietMs, false), persons.Come(One, 50_000));
        Assert.Equal((2, false, 0L, false), persons.Come(Two, 50_000));
    }

    [Theory]
    [InlineData(1, "1 second.")]
    [InlineData(1_000, "1 second.")]
    [InlineData(1_001, "2 seconds.")]
    [InlineData(3_000, "3 seconds.")]
    public void TheWindowSaysThatItWaits(int ms, string end)
    {
        var said = AgainText.Waiting(ms);

        Assert.StartsWith("You were here a moment ago. Waiting to let you in again: ", said, StringComparison.Ordinal);
        Assert.EndsWith(": " + end, said, StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutAKeyEachIsANewPlayer()
    {
        Assert.Equal(1, persons.Come([], 0).PlayerId);
        persons.Leave(1, 10);
        Assert.Equal((2, false, 0L, false), persons.Come([], 20));
        persons.Leave(9, 30);
    }
}
