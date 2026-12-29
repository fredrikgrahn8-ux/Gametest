namespace Gametest.Rules.Tests;

// A window that is back before its body is here waits for it, and is not left outside if the body never comes.
public class KeptBacksTests
{
    private static readonly Func<int, bool> Nobody = _ => false;

    private readonly KeptBacks backs = new(atMostTurns: 50);

    [Fact]
    public void ItIsKeptUntilItIsForgotten()
    {
        backs.Keep(4, 2, 100);
        backs.Keep(3, 7, 100);
        Assert.Equal([(3, 7), (4, 2)], backs.Kept);
        Assert.Equal(7, backs.WindowOf(3));
        Assert.Equal(0, backs.WindowOf(5));

        backs.Forget(3);

        Assert.Equal([(4, 2)], backs.Kept);
    }

    [Fact]
    public void ANewerWindowTakesThePlaceOfAnOlderAndIsWaitedForAnew()
    {
        backs.Keep(4, 2, 100);
        backs.Keep(4, 3, 140);

        Assert.Empty(backs.Late(150, Nobody));
        Assert.Equal([(4, 3)], backs.Late(190, Nobody));
        Assert.Empty(backs.Kept);
    }

    // Whoever knows where the body is waits on: it is on its way to another server, which tells the gateway.
    [Fact]
    public void ItIsNotLateWhileItIsKnownWhereTheBodyIs()
    {
        backs.Keep(4, 2, 100);

        Assert.Empty(backs.Late(149, Nobody));
        Assert.Empty(backs.Late(400, id => id == 4));
        Assert.Empty(backs.Late(449, Nobody));
        Assert.Equal([(4, 2)], backs.Late(450, Nobody));
    }

    // The gateway was told that the body is gone while the word that the window is back was on its way: it is not told twice, for
    // by then the player may be let in again.
    [Fact]
    public void ABodyThatHasJustGoneIsNotWaitedFor()
    {
        backs.Keep(5, 1, 90);
        backs.Went(5, 100);
        Assert.Empty(backs.Kept);
        backs.Keep(5, 2, 101);
        Assert.Empty(backs.Kept);

        backs.Keep(5, 3, 150);
        Assert.Equal([(5, 3)], backs.Kept);
    }

    // The word was the answer to window 2, and the gateway passes it over when window 3 has been opened: that one is waited for, or
    // nobody would ever answer it.
    [Fact]
    public void AWindowNewerThanTheOneThatWasAnsweredIsWaitedFor()
    {
        backs.Went(5, 100, window: 2);
        backs.Keep(5, 2, 101);
        Assert.Empty(backs.Kept);

        backs.Keep(5, 3, 101);

        Assert.Equal([(5, 3)], backs.Kept);
        Assert.Equal([(5, 3)], backs.Late(151, Nobody));
    }
}
