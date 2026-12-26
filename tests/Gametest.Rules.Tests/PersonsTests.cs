namespace Gametest.Rules.Tests;

public class PersonsTests
{
    private static readonly byte[] One = [1, 2, 3];
    private static readonly byte[] Two = [1, 2, 4];

    private readonly Persons persons = new();

    [Fact]
    public void OneWhoComesAgainWithItsKeyIsTheSamePlayer()
    {
        Assert.Equal((1, false, 0L), persons.Come(One, 0));
        Assert.Equal((2, false, 0L), persons.Come(Two, 10));
        persons.Leave(1, 1_000);

        Assert.Equal((1, true, 0L), persons.Come(One, 1_000 + Persons.QuietMs));
        persons.Leave(1, 90_000);
        Assert.Equal((1, true, Persons.QuietMs - 400), persons.Come(One, 90_400));
    }

    [Fact]
    public void AKeyThatIsConnectedNowIsNotLetInTwice()
    {
        persons.Come(One, 0);

        Assert.Equal((2, false, 0L), persons.Come(One, 10));

        // The key stays with the player it was first known for.
        persons.Leave(2, 20);
        persons.Leave(1, 30);
        Assert.Equal((1, true, Persons.QuietMs), persons.Come(One, 30));
    }

    [Fact]
    public void WithoutAKeyEachIsANewPlayer()
    {
        Assert.Equal(1, persons.Come([], 0).PlayerId);
        persons.Leave(1, 10);
        Assert.Equal((2, false, 0L), persons.Come([], 20));
        persons.Leave(9, 30);
    }
}
