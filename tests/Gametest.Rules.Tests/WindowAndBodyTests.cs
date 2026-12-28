namespace Gametest.Rules.Tests;

// What the gateway does when a player's window or its body comes, goes or changes server. A row of the table is a state, brought
// about by what brings it about, and what comes of each event in it.
public class WindowAndBodyTests
{
    private const string Nobody = "nobody";
    private const string Asking = "asking the world";
    private const string Joining = "let in, not welcomed";
    private const string Playing = "playing";
    private const string BodyAlone = "body alone";
    private const string BackSoon = "back, not welcomed";
    private const string Gone = "logged out";

    private static WindowAndBody In(string state)
    {
        var player = new WindowAndBody();
        if (state == Nobody)
        {
            return player;
        }

        player.Opened();
        if (state == Asking)
        {
            return player;
        }

        player.Joined();
        if (state == Joining)
        {
            return player;
        }

        Assert.True(player.Delivers(1));
        if (state == Playing)
        {
            return player;
        }

        if (state == Gone)
        {
            Assert.Equal(GatewayDoes.LetGo, player.BodyGone());
            return player;
        }

        Assert.Equal(GatewayDoes.TellLeft, player.Closed(1));
        if (state == BackSoon)
        {
            Assert.Equal(GatewayDoes.TellBack, player.Opened());
        }

        return player;
    }

    private static GatewayDoes Does(WindowAndBody player, string happens)
    {
        switch (happens)
        {
            case "opened":
                return player.Opened();
            case "closed":
                return player.Closed(player.Window);
            case "moved":
                return player.BodyMoved();
            case "gone":
                return player.BodyGone();
            default:
                player.Joined();
                return GatewayDoes.Nothing;
        }
    }

    // state, event, what is to be done, and then whether there is a window and a body
    [Theory]
    [InlineData(Nobody, "opened", GatewayDoes.AskWorld, true, false)]
    [InlineData(Nobody, "closed", GatewayDoes.Nothing, false, false)]
    [InlineData(Nobody, "moved", GatewayDoes.TellLeft, false, true)]
    [InlineData(Nobody, "gone", GatewayDoes.Nothing, false, false)]
    [InlineData(Nobody, "joined", GatewayDoes.Nothing, false, true)]
    [InlineData(Asking, "opened", GatewayDoes.AskWorld, true, false)]
    [InlineData(Asking, "closed", GatewayDoes.Nothing, false, false)]
    [InlineData(Asking, "moved", GatewayDoes.TellBack, true, true)]
    [InlineData(Asking, "gone", GatewayDoes.Nothing, true, false)]
    [InlineData(Asking, "joined", GatewayDoes.Nothing, true, true)]
    [InlineData(Joining, "opened", GatewayDoes.TellBack, true, true)]
    [InlineData(Joining, "closed", GatewayDoes.TellLeft, false, true)]
    [InlineData(Joining, "moved", GatewayDoes.TellBack, true, true)]
    [InlineData(Joining, "gone", GatewayDoes.AskWorld, true, false)]
    [InlineData(Joining, "joined", GatewayDoes.Nothing, true, true)]
    [InlineData(Playing, "opened", GatewayDoes.TellBack, true, true)]
    [InlineData(Playing, "closed", GatewayDoes.TellLeft, false, true)]
    [InlineData(Playing, "moved", GatewayDoes.Nothing, true, true)]
    [InlineData(Playing, "gone", GatewayDoes.LetGo, false, false)]
    [InlineData(Playing, "joined", GatewayDoes.Nothing, true, true)]
    [InlineData(BodyAlone, "opened", GatewayDoes.TellBack, true, true)]
    [InlineData(BodyAlone, "closed", GatewayDoes.Nothing, false, true)]
    [InlineData(BodyAlone, "moved", GatewayDoes.TellLeft, false, true)]
    [InlineData(BodyAlone, "gone", GatewayDoes.Nothing, false, false)]
    [InlineData(BodyAlone, "joined", GatewayDoes.Nothing, false, true)]
    [InlineData(BackSoon, "opened", GatewayDoes.TellBack, true, true)]
    [InlineData(BackSoon, "closed", GatewayDoes.TellLeft, false, true)]
    [InlineData(BackSoon, "moved", GatewayDoes.TellBack, true, true)]
    [InlineData(BackSoon, "gone", GatewayDoes.AskWorld, true, false)]
    [InlineData(BackSoon, "joined", GatewayDoes.Nothing, true, true)]
    [InlineData(Gone, "opened", GatewayDoes.AskWorld, true, false)]
    [InlineData(Gone, "closed", GatewayDoes.Nothing, false, false)]
    [InlineData(Gone, "moved", GatewayDoes.TellLeft, false, true)]
    [InlineData(Gone, "gone", GatewayDoes.Nothing, false, false)]
    [InlineData(Gone, "joined", GatewayDoes.Nothing, false, true)]
    public void EachStateAnswersEachEvent(string state, string happens, GatewayDoes does, bool hasWindow, bool hasBody)
    {
        var player = In(state);

        Assert.Equal(does, Does(player, happens));

        Assert.Equal((hasWindow, hasBody), (player.HasWindow, player.HasBody));
    }

    [Fact]
    public void EachWindowHasANumberOfItsOwn()
    {
        var player = new WindowAndBody();
        Assert.Equal(0, player.Window);

        player.Opened();
        Assert.Equal(1, player.Window);
        player.Closed(1);
        Assert.Equal(1, player.Window);
        player.Opened();
        player.Opened();
        Assert.Equal(3, player.Window);
    }

    // The library may say long after that the connection of a window that was let go is over.
    [Theory]
    [InlineData(Playing)]
    [InlineData(Asking)]
    [InlineData(BackSoon)]
    public void AnOlderWindowThatClosesChangesNothing(string state)
    {
        var player = In(state);
        var older = player.Window;
        player.Opened();

        Assert.Equal(GatewayDoes.Nothing, player.Closed(older));

        Assert.True(player.HasWindow);
        Assert.Equal(GatewayDoes.Nothing, player.Closed(0));
        Assert.True(player.HasWindow);
    }

    [Fact]
    public void GoneWhileOneWaitsAsksTheWorldOnce()
    {
        var player = In(BackSoon);

        Assert.Equal(GatewayDoes.AskWorld, player.BodyGone());
        Assert.Equal(GatewayDoes.Nothing, player.BodyGone());
        Assert.False(player.HasBody);

        // Let in, and the body of before is said to be gone once more, about the window that asked for it: it is this one's no more.
        player.Joined();
        Assert.True(player.Delivers(player.Window));
        Assert.Equal(GatewayDoes.Nothing, player.BodyGone(player.Window));
        Assert.True(player.HasBody);
    }

    // A server that knows of no body for a window that is back says so with the window's number, and it holds for that window alone.
    [Fact]
    public void NoBodyForThatWindowIsNoWordOfAnother()
    {
        var player = In(BackSoon);
        player.Opened();

        Assert.Equal(GatewayDoes.Nothing, player.BodyGone(player.Window - 1));
        Assert.True(player.HasBody);
        Assert.Equal(GatewayDoes.AskWorld, player.BodyGone(player.Window));
        Assert.False(player.HasBody);
    }

    [Fact]
    public void ABodyThatMovesWhileNobodySitsThereIsToldOf()
    {
        var player = In(BodyAlone);

        Assert.Equal(GatewayDoes.TellLeft, player.BodyMoved());
        Assert.Equal(GatewayDoes.TellLeft, player.BodyMoved());

        player.Opened();
        Assert.Equal(GatewayDoes.TellBack, player.BodyMoved());
        Assert.True(player.Delivers(player.Window));
        Assert.Equal(GatewayDoes.Nothing, player.BodyMoved());
    }

    [Fact]
    public void NothingIsDeliveredBeforeTheOwnWelcome()
    {
        var player = new WindowAndBody();
        Assert.False(player.Delivers(0));
        player.Opened();
        Assert.False(player.Delivers(0));
        player.Joined();
        Assert.False(player.Delivers(0));
        Assert.True(player.Delivers(1));
        Assert.True(player.Delivers(0));
        Assert.False(player.Delivers(1));
        Assert.True(player.Delivers(0));

        // The next window hears neither what was for the one before, nor its welcome if that comes late.
        player.Opened();
        Assert.False(player.Delivers(0));
        Assert.False(player.Delivers(1));
        Assert.False(player.Delivers(0));
        Assert.True(player.Delivers(2));
        Assert.True(player.Delivers(0));

        player.Closed(2);
        Assert.False(player.Delivers(0));
        Assert.False(player.Delivers(2));
    }
}
