namespace Gametest.Rules.Tests;

public class LookChoiceTests
{
    [Fact]
    public void AStartIsRichUntilThePicturesHaveBeenSlowForSomeTime()
    {
        var choice = new LookChoice([], null);

        Assert.Equal((LandLook.Rich, LookBy.Nobody), (choice.Look, choice.By));
        Assert.Null(choice.ToKeep);
        Assert.InRange(SecondsUntilPlainer(choice, 0.1), 14, 16);
        Assert.Equal((LandLook.Middle, LookBy.Itself), (choice.Look, choice.By));
        Assert.Equal(new LookKept(LandLook.Middle, LookBy.Itself), choice.ToKeep);
    }

    [Theory]
    [InlineData(0.016)]
    [InlineData(1 / 30.0)]
    public void ThirtyPicturesASecondAreEnough(double took) => Assert.Equal(-1, SecondsUntilPlainer(new LookChoice([], null), took));

    [Fact]
    public void ALittleSlowerIsTooSlow() => Assert.NotEqual(-1, SecondsUntilPlainer(new LookChoice([], null), 0.036));

    [Fact]
    public void OneLongHaltDoesNotDecide()
    {
        var choice = new LookChoice([], null);
        for (var i = 0; i < 900; i++)
        {
            Assert.False(choice.Drawn(i % 300 == 299 ? 4 : 0.02, counts: true));
        }
    }

    [Fact]
    public void WhatIsDrawnWhileItLoadsOrBehindAnotherWindowIsNotMeasured()
    {
        var choice = new LookChoice([], null);
        for (var i = 0; i < 1_000; i++)
        {
            // Fourteen seconds at a time, and each time it begins again.
            Assert.False(choice.Drawn(0.1, counts: i % 140 != 0));
        }
    }

    [Theory]
    [InlineData("--look=rich")]
    [InlineData("--timeline=a.json --look=rich")]
    public void WhatTheStartLineAsksForStands(string args)
    {
        var choice = new LookChoice(args.Split(' '), new(LandLook.Cheap, LookBy.Hand));

        Assert.Equal((LandLook.Rich, LookBy.Hand), (choice.Look, choice.By));
        Assert.Equal(-1, SecondsUntilPlainer(choice, 0.2));
    }

    [Fact]
    public void AMatchThatIsPlayedByATimelineKeepsTheOldLookWhateverIsKept()
    {
        var choice = new LookChoice(["--timeline=a.json"], new(LandLook.Middle, LookBy.Hand));

        Assert.Equal(LandLook.Old, choice.Look);
        Assert.Equal(-1, SecondsUntilPlainer(choice, 0.2));
        Assert.Null(choice.ToKeep);
    }

    [Fact]
    public void TheKeyBringsRichBackAtOnceAndThenItStays()
    {
        var choice = new LookChoice([], null);
        SecondsUntilPlainer(choice, 0.1);

        Assert.Equal(LandLook.Rich, choice.Press());
        Assert.Equal(-1, SecondsUntilPlainer(choice, 0.1));
        Assert.Equal(new LookKept(LandLook.Rich, LookBy.Hand), choice.ToKeep);
    }

    [Fact]
    public void ByHandTheKeyGoesRoundAmongThree()
    {
        var choice = new LookChoice([], null);

        Assert.Equal([LandLook.Middle, LandLook.Cheap, LandLook.Rich, LandLook.Middle], new[] { choice.Press(), choice.Press(), choice.Press(), choice.Press() });
    }

    [Fact]
    public void TheOldLookIsWhereItIsAskedForAndTheKeyGoesOnFromItAndNeverBack()
    {
        var choice = new LookChoice(["--look=old"], new(LandLook.Middle, LookBy.Hand));

        Assert.Equal((LandLook.Old, LookBy.Hand), (choice.Look, choice.By));
        Assert.Null(choice.ToKeep);
        Assert.Equal(-1, SecondsUntilPlainer(choice, 0.2));
        Assert.Equal(LandLook.Rich, choice.Press());
        Assert.Equal(new LookKept(LandLook.Rich, LookBy.Hand), choice.ToKeep);
        for (var i = 0; i < 6; i++)
        {
            Assert.NotEqual(LandLook.Old, choice.Press());
        }
    }

    [Theory]
    [InlineData(LookBy.Hand)]
    [InlineData(LookBy.Itself)]
    public void AnOldLookThatWasKeptCountsAsNothingKept(LookBy by)
    {
        var choice = new LookChoice([], new(LandLook.Old, by));

        Assert.Equal((LandLook.Rich, LookBy.Nobody), (choice.Look, choice.By));
        Assert.False(choice.TakeKept(new(LandLook.Old, by)));
        Assert.InRange(SecondsUntilPlainer(choice, 0.1), 14, 16);
    }

    [Fact]
    public void TheNextStartIsAsItWasLeft()
    {
        Assert.Equal(LandLook.Middle, new LookChoice([], new(LandLook.Middle, LookBy.Itself)).Look);

        var rich = new LookChoice([], new(LandLook.Rich, LookBy.Hand));
        Assert.Equal(LandLook.Rich, rich.Look);
        Assert.Equal(-1, SecondsUntilPlainer(rich, 0.1));
    }

    [Fact]
    public void AWindowFollowsWhatTheOtherHasKeptUnlessItsOwnPlayerHasChosen()
    {
        var follows = new LookChoice([], null);
        Assert.False(follows.TakeKept(null));
        Assert.True(follows.TakeKept(new(LandLook.Middle, LookBy.Itself)));
        Assert.False(follows.TakeKept(new(LandLook.Middle, LookBy.Itself)));
        Assert.Equal(LandLook.Middle, follows.Look);

        var chosen = new LookChoice(["--look=rich"], null);
        Assert.False(chosen.TakeKept(new(LandLook.Middle, LookBy.Hand)));
        Assert.Equal(LandLook.Rich, chosen.Look);
    }

    [Fact]
    public void AWindowGoesOnFollowingThePlayerOfTheOtherOne()
    {
        var follows = new LookChoice([], new(LandLook.Rich, LookBy.Hand));

        Assert.True(follows.TakeKept(new(LandLook.Middle, LookBy.Hand)));
        Assert.True(follows.TakeKept(new(LandLook.Cheap, LookBy.Hand)));
        follows.Press();
        Assert.False(follows.TakeKept(new(LandLook.Middle, LookBy.Hand)));
    }

    [Fact]
    public void ACardInTheProcessorBeginsInTheMiddle()
    {
        var choice = new LookChoice([], null, isBuiltIn: true);

        Assert.Equal((LandLook.Middle, LookBy.Nobody), (choice.Look, choice.By));
        Assert.Null(choice.ToKeep);
        Assert.Equal(-1, SecondsUntilPlainer(choice, 1 / 30.0));
        Assert.Equal(LandLook.Middle, new LookChoice([], new(LandLook.Old, LookBy.Hand), isBuiltIn: true).Look);
    }

    [Theory]
    [InlineData("--look=rich", LandLook.Rich)]
    [InlineData("--look=cheap", LandLook.Cheap)]
    [InlineData("--timeline=a.json", LandLook.Old)]
    public void WhatIsAskedForStandsOnACardInTheProcessorToo(string args, LandLook look)
    {
        var choice = new LookChoice([args], new(LandLook.Middle, LookBy.Hand), isBuiltIn: true);

        Assert.Equal((look, LookBy.Hand), (choice.Look, choice.By));
        Assert.Equal(-1, SecondsUntilPlainer(choice, 0.2));
    }

    [Theory]
    [InlineData(LandLook.Rich, LookBy.Hand)]
    [InlineData(LandLook.Cheap, LookBy.Hand)]
    [InlineData(LandLook.Middle, LookBy.Itself)]
    public void WhatIsKeptStandsOnACardInTheProcessorToo(LandLook look, LookBy by)
    {
        var choice = new LookChoice([], new(look, by), isBuiltIn: true);

        Assert.Equal((look, by), (choice.Look, choice.By));
        Assert.Equal(-1, SecondsUntilPlainer(choice, 0.2));
    }

    [Fact]
    public void FromTheMiddleTheGameGoesOverOnceTooAndTheKeyGoesBack()
    {
        var choice = new LookChoice([], null, isBuiltIn: true);

        Assert.InRange(SecondsUntilPlainer(choice, 0.1), 14, 16);
        Assert.Equal(new LookKept(LandLook.Cheap, LookBy.Itself), choice.ToKeep);
        Assert.Equal(-1, SecondsUntilPlainer(choice, 0.1));
        Assert.Equal([LandLook.Middle, LandLook.Cheap, LandLook.Rich, LandLook.Middle], new[] { choice.Press(), choice.Press(), choice.Press(), choice.Press() });
        Assert.Equal(-1, SecondsUntilPlainer(choice, 0.1));
    }

    [Theory]
    [InlineData(true, LandLook.Middle)]
    [InlineData(false, LandLook.Rich)]
    public void WithTwoWindowsOnOneCardTheGameNeverGoesOverByItself(bool isBuiltIn, LandLook look)
    {
        var choice = new LookChoice([], null, isBuiltIn, sharesCard: true);

        Assert.Equal(-1, SecondsUntilPlainer(choice, 0.2));
        Assert.Equal((look, LookBy.Nobody), (choice.Look, choice.By));
        Assert.Null(choice.ToKeep);
    }

    [Fact]
    public void WithTwoWindowsTheKeyGoesRoundAsItDoes()
    {
        var choice = new LookChoice([], null, isBuiltIn: true, sharesCard: true);
        SecondsUntilPlainer(choice, 0.2);

        Assert.Equal([LandLook.Cheap, LandLook.Rich, LandLook.Middle], new[] { choice.Press(), choice.Press(), choice.Press() });
        Assert.Equal(new LookKept(LandLook.Middle, LookBy.Hand), choice.ToKeep);
    }

    [Theory]
    [InlineData(LookBy.Hand, LandLook.Rich)]
    [InlineData(LookBy.Itself, LandLook.Middle)]
    public void WithTwoWindowsWhatWasKeptIsTakenWhoeverChoseIt(LookBy by, LandLook next)
    {
        var choice = new LookChoice([], new(LandLook.Cheap, by), isBuiltIn: true, sharesCard: true);

        Assert.Equal((LandLook.Cheap, by), (choice.Look, choice.By));
        Assert.Equal(next, choice.Press());

        var follows = new LookChoice([], null, isBuiltIn: true, sharesCard: true);
        Assert.True(follows.TakeKept(new(LandLook.Cheap, by)));
        Assert.Equal(LandLook.Cheap, follows.Look);
    }

    // How long a minute's pictures, each as slow, go on before the game goes over; -1 when it does not.
    private static double SecondsUntilPlainer(LookChoice choice, double took)
    {
        for (var at = took; at < 60; at += took)
        {
            if (choice.Drawn(took, counts: true))
            {
                return at;
            }
        }

        return -1;
    }
}
