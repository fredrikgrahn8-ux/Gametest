using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Fights;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Fights;

namespace Gametest.Rules.Tests.Gui;

// The quiet screen in a world with a fight: key 1 is Controlled Burst, and nothing is said that is not so there.
public class GuiFightTests
{
    private const FightAbility Burst = FightAbility.ControlledBurst;
    private static readonly SuitNow Whole = new(100, BodyState.Healthy);
    private static readonly FightFigures Ours = FightFile.Parse(OurFight.Json); // a pause of a second
    private static readonly GuiItem Marked = new(GuiKind.Target, GuiPlace.AtTarget, string.Empty, string.Empty, [], null, null);

    // Player 2 stands ten metres off, and is marked unless it is said otherwise.
    private static ClientSees Sees(FightKeys? fight, long nowMs = 10_000) => new()
    {
        NowMs = nowMs,
        WorldAtMs = nowMs,
        E = EHeld.No,
        Fight = fight,
        Suit = Whole,
        TargetId = 7,
        AimPercent = 72,
        Others = [new(7, 2, 1_000, 0)],
    };

    private static FightKeys Shot(long atMs)
    {
        var keys = new FightKeys(Ours);
        Assert.NotNull(keys.Press(Burst, FightRefusal.None, atMs));
        keys.Take(atMs);
        return keys;
    }

    private static string All(IEnumerable<GuiItem> items) => string.Join('\n', items.Select(i => string.Join(' ', [i.Title, .. i.Facts, i.Why ?? string.Empty, i.Aside, i.Action])));

    private static IEnumerable<IReadOnlyList<GuiItem>> EveryWay(GuiState state) =>
        [GuiNow.Of(state, Learned.Nothing, false), GuiNow.Of(state, GuiNow.LearnedOf(state), false), GuiNow.Of(state, Learned.Nothing, true)];

    private static string Said(GuiState state, GuiKind kind) => Assert.Single(GuiNow.Of(state, Learned.Nothing, false), i => i.Kind == kind) is var item ? string.Join(" / ", (string[])[item.Title, .. item.Facts]) : "";

    [Fact]
    public void TheKeyIsNamedAndDarkForThePause()
    {
        // The first of the weapon's two; the other is TheCardOfTwoSaysWhatItDoes.
        AbilityNow First(ClientSees sees) => GuiMatch.StateOf(sees).InHand is [var one, _] ? one : throw new InvalidOperationException("not two");
        GuiItem One(FightKeys keys, long nowMs) => Assert.Single(GuiNow.Of(GuiMatch.StateOf(Sees(keys, nowMs)), Learned.Nothing, false), i => i is { Kind: GuiKind.Ability, Key: "1" });
        AbilityNow At(FightKeys keys, long nowMs) => First(Sees(keys, nowMs));
        Assert.Equal(new("Controlled Burst", "Hits hardest when your aim is at 100 %.", 0) { Harm = "21, 20 % more or less by chance" }, At(new(Ours), 10_000));

        var keys = Shot(10_000);
        Assert.Equal((1, 1, 0), (At(keys, 10_000).ReadyInSeconds, At(keys, 10_999).ReadyInSeconds, At(keys, 11_000).ReadyInSeconds));
        var dark = One(keys, 10_500);
        Assert.Equal(("1", "Controlled Burst", "ready in 1 s", false, false), (dark.Key, dark.Title, dark.Facts[0], dark.Ready, dark.Now));
        var lit = One(keys, 11_000);
        Assert.Equal((true, true), (lit.Ready, lit.Now));

        // Longer for one who has just come back, and just after 1 stopped a countdown, as with today's shot.
        Assert.Equal(12, First(Sees(keys, 11_000) with { Leaving = new(null, null, 0, 12) }).ReadyInSeconds);
        Assert.Equal(12, GuiMatch.StateOf(Sees(keys, 11_000) with { Leaving = new(null, null, 0, 12) }).InHand[1].ReadyInSeconds);
        Assert.Equal(1, First(Sees(keys, 11_000) with { OneSpentAtMs = 10_500 }).ReadyInSeconds);
        Assert.Equal(0, GuiMatch.StateOf(Sees(keys, 11_000) with { OneSpentAtMs = 10_500 }).InHand[1].ReadyInSeconds);
    }

    // It is there whether anybody is marked or not, so that the key can say that nobody is; but only where 1 is nothing else's.
    [Fact]
    public void OneIsTheBurstWhereItIsNothingElse()
    {
        var alone = Sees(new(Ours)) with { TargetId = 0 };
        ThingCarried tool = new(1, GearThings.TestTool, GearPlace.Tool);
        (bool, string?) Of(ClientSees sees) => GuiMatch.StateOf(sees) is { InHand: [var first, ..] } state ? (state.OneIsBurst, first.Name) : (GuiMatch.StateOf(sees).OneIsBurst, null);
        Assert.Equal((true, "Controlled Burst"), Of(alone));
        Assert.Equal((true, "Controlled Burst"), Of(alone with { TargetId = 7, Carried = [tool] }));
        Assert.Equal((false, "Stop the countdown"), Of(alone with { Carried = [tool] }));

        // Nor for one who lies there, nor while the server is silent.
        Assert.Equal((false, null), Of(alone with { Suit = new(0, BodyState.Downed) }));
        Assert.Equal((false, null), Of(alone with { Suit = new(0, BodyState.Downed), TargetId = 7 }));
        Assert.Equal((false, null), Of(alone with { Word = new(WordKind.Silent, 3) }));

        // Without a fight 1 is nothing where nobody is marked.
        Assert.Equal((false, null), Of(alone with { Fight = null }));
        Assert.Equal((false, "Aimed shot"), Of(alone with { Fight = null, TargetId = 7 }));

        // The key does as the screen says. Behind the camera is still marked, and in the open bag 1 is no shot.
        NumbersPressed One(bool burst, params GuiItem[] items) => new NumberKeys().Look(true, false, false, false, items, 10_000, burst);
        Assert.Equal(new NumbersPressed(0, true), One(true));
        Assert.Equal(new NumbersPressed(0, true), One(true, Marked));
        Assert.Equal(default, One(false));
        Assert.Equal(default, One(true, new GuiItem(GuiKind.Bag, GuiPlace.Bag, "B", string.Empty, [], null, null)));
        Assert.Equal(new NumbersPressed(0, false), One(true, new GuiItem(GuiKind.Countdown, GuiPlace.BottomMiddle, "1", string.Empty, [], null, null)));
        Assert.Equal(default, new NumberKeys().Look(false, false, true, false, [], 10_000, burst: true));

        // 3 beside 2 is still the tool's second, as it is beside 1.
        Assert.Equal(new NumbersPressed(0, false, Covers: true), new NumberKeys().Look(false, true, true, false, [], 10_000, burst: true));
        Assert.Equal(new NumbersPressed(2, false, Covers: true), new NumberKeys().Look(false, true, true, true, [Marked], 10_000, burst: true));
        Assert.Equal(new NumbersPressed(2, true), new NumberKeys().Look(true, false, true, true, [Marked], 10_000, burst: true));
    }

    // The bag is open, and it is asked whether a square of ore is to be thrown away: that stands until it is clicked, and 1 fires at nobody meanwhile.
    [Theory]
    [InlineData(0, false)]
    [InlineData(0, true)]
    [InlineData(7, false)]
    [InlineData(7, true)]
    public void AQuestionIsNoPlaceForAShot(int marked, bool more)
    {
        var sees = Sees(new(Ours)) with { TargetId = marked, BagOpen = true, Ore = 25, Slots = [new(0, null, [], 25)], AskedSpot = 0 };
        var state = GuiMatch.StateOf(sees);
        Assert.True(state.OneIsBurst);
        var items = GuiNow.Of(state, Learned.Nothing, more);
        Assert.Contains(items, i => i.Title == "Throw it away for good?");
        Assert.Equal(default, new NumberKeys().Look(true, false, false, false, items, sees.NowMs, state.OneIsBurst));

        // When it is answered and the bag is shut the key is the burst's again.
        var shut = GuiMatch.StateOf(sees with { BagOpen = false, AskedSpot = null });
        Assert.True(new NumberKeys().Look(true, false, false, false, GuiNow.Of(shut, Learned.Nothing, more), sees.NowMs, shut.OneIsBurst).Fires);
    }

    // Beside a countdown that 1 stops, the key is that one's.
    [Fact]
    public void WhatCountsHasOneInAFightToo()
    {
        var sees = Sees(new(Ours)) with
        {
            HasSilo = true,
            XCm = Silo.XCm - 100,
            ZCm = Silo.ZCm,
            Others = [new(7, 2, Silo.XCm, -90_000)],
            Carried = [new(1, GearThings.TestTool, GearPlace.Tool)],
            Job = new JobNow(1, 170, true, 0, (byte)WorkWay.Fast, Disturbance: (byte)DisturbanceKind.LockCountdown, DisturbancePhase: (byte)DisturbancePhase.Counting, Step: 1, DoneSteps: 1),
        };
        var state = GuiMatch.StateOf(sees);
        Assert.Equal((false, "Stop the countdown"), (state.OneIsBurst, state.InHand[0].Name));
    }

    // A hit takes what it takes, and how many more there is room for nobody can say.
    [Fact]
    public void NothingInAFightCountsHitsLeft()
    {
        foreach (var body in Enum.GetValues<BodyState>())
        {
            for (var suit = 0; suit <= 100; suit++)
            {
                foreach (var word in new Word?[] { null, new(WordKind.Hit, 8), body == BodyState.Downed ? new(WordKind.Down) : null })
                {
                    foreach (var items in EveryWay(new() { InFight = true, Suit = new(suit, body), Word = word }))
                    {
                        Assert.DoesNotContain("more hit", All(items), StringComparison.OrdinalIgnoreCase);
                        Assert.DoesNotContain("two more", All(items), StringComparison.OrdinalIgnoreCase);
                    }
                }
            }
        }
    }

    [Fact]
    public void TheSuitsWordsAreTheSentences()
    {
        (string Said, string? Why) Of(int suit, BodyState body, bool more = false)
        {
            var item = Assert.Single(GuiNow.Of(new() { InFight = true, Suit = new(suit, body) }, Learned.Nothing, more), i => i.Kind == GuiKind.Self);
            return (string.Join(" / ", (string[])[item.Title, .. item.Facts]), item.Why);
        }

        const string Holds = "It takes the hits. When it is spent, the body takes them.";
        Assert.Equal(("Suit 100 %", Holds), Of(100, BodyState.Healthy, more: true));
        Assert.Equal(("Suit 74 %", Holds), Of(74, BodyState.Healthy));
        Assert.Equal(("Suit 0 % / damaged", "It is spent. The body takes the hits."), Of(0, BodyState.Damaged));
        Assert.Equal(("Suit 0 % / downed", "You cannot move or work."), Of(0, BodyState.Downed));

        // One may come in hurt under a suit that still holds.
        Assert.Equal(("Suit 40 % / damaged", Holds), Of(40, BodyState.Damaged));

        // Once it is known the state is still said, and nothing beside it.
        var state = new GuiState { InFight = true, Suit = new(0, BodyState.Damaged) };
        Assert.Equal(["damaged"], Assert.Single(GuiNow.Of(state, GuiNow.LearnedOf(state), false)).Facts);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    public void NoFigureOfAHitIsShown(int percent)
    {
        Assert.All(EveryWay(new() { InFight = true, Word = new(WordKind.Hit, percent) }), Assert.Empty);
        Assert.Equal("Hit", PerceptionText.HitLine((byte)percent, inFight: true));
        Assert.Equal("", PerceptionText.HitLine(0, inFight: true));
    }

    [Fact]
    public void TheFallenReadsWhichShotItWas()
    {
        string Of(TrialHit what, byte by)
        {
            var trial = new TrialFacts();
            trial.Take(new TrialNow((byte)TrialState.Down, 60, (byte)what, by), 10_000);
            return Said(GuiMatch.StateOf(Sees(new(Ours)) with { Trial = trial, Suit = new(0, BodyState.Downed) }), GuiKind.Word);
        }

        Assert.Equal("You are down / a controlled burst from Player 1 / you stand up in 6 s", Of(TrialHit.ControlledBurst, 1));
        Assert.Equal("You are down / a controlled burst / you stand up in 6 s", Of(TrialHit.ControlledBurst, 0));
        Assert.Equal("You are down / an aimed shot from Player 1 / you stand up in 6 s", Of(TrialHit.AimedShot, 1));
    }

    // Only what the player can do something about is said; for the others the dark key says it.
    [Fact]
    public void AShotThatDidNotGoSaysWhyWhereThereIsSomethingToDo()
    {
        Assert.Equal("Not while you run", GuiWords.NotFired(FightRefusal.Runs));
        Assert.Equal("Nobody is marked", GuiWords.NotFired(FightRefusal.NobodyMarked));
        Assert.Equal("Not while you work", GuiWords.NotFired(FightRefusal.HandsBusy));

        // And of an aim: ARefusedAimSaysWhatToDo.
        Assert.All(Enum.GetValues<FightRefusal>().Except([FightRefusal.Runs, FightRefusal.NobodyMarked, FightRefusal.HandsBusy, FightRefusal.Moves, FightRefusal.Broke, FightRefusal.Stopped]), w => Assert.Null(GuiWords.NotFired(w)));

        var says = new GameSays();
        PressShown Not(FightRefusal why) => new(1, Burst, false, why);
        says.Take(Not(FightRefusal.Runs), 0);
        Assert.Equal("Not while you run", Said(new() { InFight = true, Word = says.Now(0) }, GuiKind.Word));
        Assert.Null(says.Now(3_000));
        says.Take(Not(FightRefusal.Pause), 4_000);
        says.Take(Not(FightRefusal.None), 4_000);
        Assert.Null(says.Now(4_000));

        // Also while something stands that is said for long, as after a trial, and after a hit (AHitDoesNotCoverWhatOneMustRead).
        says.Say(new(WordKind.WholeAgain), 5_000);
        says.Take(Not(FightRefusal.Runs), 5_100);
        Assert.Equal(WordKind.NotFired, says.Now(5_100)!.Kind);
        says.TakeHit(8, inFight: true, 8_200);
        says.Take(Not(FightRefusal.Runs), 8_300);
        Assert.Equal(WordKind.NotFired, says.Now(8_300)!.Kind);
    }

    // What is said is so for as long as it is said: a shot that goes, and one who is marked, take the word away.
    [Fact]
    public void WhatIsNoLongerSoIsNotSaid()
    {
        var says = new GameSays();
        var (nobody, went) = (new PressShown(0, Burst, false, FightRefusal.NobodyMarked), new PressShown(1, Burst, true, FightRefusal.None));
        says.Take(nobody, 0);
        says.LookAtMark(isMarked: false, 10);
        Assert.Equal((WordKind.NotFired, (int)FightRefusal.NobodyMarked), (says.Now(10)!.Kind, says.Now(10)!.Number));
        says.LookAtMark(isMarked: true, 20);
        Assert.Null(says.Now(20));

        says.Take(new PressShown(0, Burst, false, FightRefusal.Runs), 100);
        says.LookAtMark(isMarked: true, 110);
        Assert.NotNull(says.Now(110));
        says.Take(went, 120);
        Assert.Null(says.Now(120));

        // Another word is not theirs to take.
        says.Say(new(WordKind.Hit, 8), 200);
        says.LookAtMark(isMarked: true, 210);
        says.Take(went, 210);
        Assert.Equal(WordKind.Hit, says.Now(210)!.Kind);
    }

    // Player 2, who stands ten metres off, takes aim at the own player; nobody is marked unless it is said.
    private static ClientSees Aimed(double? seconds, int marked = 0) => Sees(new(Ours)) with { TargetId = marked, Others = [new(7, 2, 1_000, 0) { TakesAimSeconds = seconds }] };

    private static GuiItem? Danger(GuiState state, bool more = false) => GuiNow.Of(state, Learned.Nothing, more).SingleOrDefault(i => i.Kind == GuiKind.Notice);

    [Fact]
    public void WhoTakesAimIsNamedWithTheTimeLeft()
    {
        foreach (var (seconds, said) in new[] { (1.2, "1.2 s"), (1.0, "1.0 s"), (0.549, "0.5 s"), (0.1, "0.1 s") })
        {
            var line = Danger(GuiMatch.StateOf(Aimed(seconds)))!;
            Assert.Equal(("Player 2 takes aim", said, GuiPlace.Danger, (string?)null), (line.Title, Assert.Single(line.Facts), line.Place, line.Why));
        }

        Assert.Null(Danger(GuiMatch.StateOf(Aimed(null))));
        Assert.Equal("Another player takes aim", Danger(GuiMatch.StateOf(Aimed(1) with { Others = [new(7, 0, 1_000, 0) { TakesAimSeconds = 1 }] }))!.Title);

        // Of two it is the one whose shot goes first, and never one who lies there. A silent server tells of nobody.
        OtherSeen first = new(8, 3, 0, 1_000) { TakesAimSeconds = 0.4 };
        Assert.Equal("Player 3 takes aim", Danger(GuiMatch.StateOf(Aimed(1) with { Others = [.. Aimed(1).Others, first] }))!.Title);
        Assert.Equal("Player 2 takes aim", Danger(GuiMatch.StateOf(Aimed(1) with { Others = [.. Aimed(1).Others, first with { LiesDown = true }] }))!.Title);
        Assert.Null(Danger(GuiMatch.StateOf(Aimed(1) with { Word = new(WordKind.Silent, 3) })));

        // The helmet that tells where a lock comes from tells it of this too, by the side.
        Assert.Equal(GuiSide.Right, Danger(GuiMatch.StateOf(Aimed(1) with { Helmet = HelmetKind.Sensor }))!.Side);
        Assert.Null(Danger(GuiMatch.StateOf(Aimed(1)))!.Side);

        // Wiring: at this player, for as long as it is on (AimTold), and the screen is made anew at once when that begins and ends.
        var (gui, fight) = (Client("MatchGui.cs"), Client("Match.Fight.cs"));
        Assert.Contains("TakesAimSeconds = o.AimsAtYou ? AimSecondsOf(o.PlayerId, (long)now) : null,", gui, StringComparison.Ordinal);
        var left = Body(fight, "private double? AimSecondsOf(int playerId, long now)");
        Assert.Contains("connection?.IsUp == true", left, StringComparison.Ordinal);
        Assert.Contains("AimTold.SecondsLeft(aim.GoesAt, aim.ToldIn, now - aim.AtMs)", left, StringComparison.Ordinal);
        Assert.Contains("screenAtMs = 0;", Body(fight, "private void TakeAim(Other told, long now)"), StringComparison.Ordinal);
    }

    // The screen has room for three things. With all that can be there at once in a fight, this is one of them.
    [Fact]
    public void TakesAimIsNeverTheOneThatWaits()
    {
        AimedAt aims = new(100, null) { TakesAim = (2, 1.0) };
        var words = new Word?[] { null, new(WordKind.NotFired, (int)FightRefusal.Runs), new(WordKind.WholeAgain), new(WordKind.Trouble), new(WordKind.Fault) };
        foreach (var word in words)
        {
            foreach (var counts in new[] { false, true })
            {
                foreach (var isMarked in new[] { false, true })
                {
                    foreach (var isElsewhere in new[] { false, true })
                    {
                        foreach (var isBagOpen in new[] { false, true })
                        {
                            GuiState state = new()
                            {
                                InFight = true,
                                AimedAt = aims,
                                Word = word,
                                Target = isMarked ? new(2, 72) : null,
                                Suit = new(40, BodyState.Damaged) { OnlyWalks = true },
                                KeysElsewhere = isElsewhere,
                                BagOpen = isBagOpen,
                                PaceChanged = true,
                                Walks = true,
                                Countdown = counts ? new(DisturbanceKind.LockCountdown, 8) : null,
                                Silo = counts ? new(1, WorkWay.Fast, Silo.Ore) { Working = true, SecondsDone = 17 } : null,
                                InHand = [GuiWords.ControlledBurst(0), GuiWords.CoveringFire(0, 2)],
                            };
                            foreach (var learned in new[] { Learned.Nothing, GuiNow.LearnedOf(state) })
                            {
                                var items = GuiNow.Of(state, learned, false);
                                Assert.Single(items, i => i.Title == "Player 2 takes aim");
                                Assert.InRange(GuiNow.Things(items), 1, 3);

                                // The own suit stands too in a fight, but beside a countdown and the mark, where it waits as it always did.
                                // A window without the keys says so all the time, and fires at nobody: there the mark waits.
                                // Only the open bag beside a countdown leaves no room for that too.
                                Assert.Equal(isElsewhere && !(counts && isBagOpen), items.Any(i => i.Title == GuiWords.KeysElsewhere));
                                Assert.Equal(!isBagOpen && !(counts && (isMarked || isElsewhere)), items.Any(i => i.Title == "Suit 40 %"));
                                Assert.Equal(isMarked && !isBagOpen && !isElsewhere, items.Any(i => i.Kind == GuiKind.Target));
                            }
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void ItStandsInPlaceOfTheWarningAndDoesNotRest()
    {
        ClientSees both = Aimed(1) with { Others = [new(7, 2, 1_000, 0, AimPercent: 80) { TakesAimSeconds = 1 }] };
        foreach (var stands in new[] { true, false })
        {
            foreach (var more in new[] { true, false })
            {
                Assert.Equal("Player 2 takes aim", Danger(GuiMatch.StateOf(both with { AimWarningStands = stands }), more)!.Title);
            }
        }

        // When it is over the warning is what it was: it stands for what is left of its time, or it rests.
        var over = both with { Others = [both.Others[0] with { TakesAimSeconds = null }] };
        Assert.Equal(GuiWords.AimsAtYou, Danger(GuiMatch.StateOf(over with { AimWarningStands = true }))!.Title);
        Assert.Null(Danger(GuiMatch.StateOf(over with { AimWarningStands = false })));

        // Nor is it any of the warning's: who takes aim without a lock that the helmet warns of begins none.
        Assert.Empty(GuiMatch.Aiming(Aimed(1)));
    }

    [Fact]
    public void AFightBeginsWhenOneTakesAim()
    {
        Assert.False(GuiMatch.StateOf(Aimed(null)).FightIsOn);
        var state = GuiMatch.StateOf(Aimed(1));
        Assert.True(state.FightIsOn);
        Assert.Equal("Suit 100 %", Said(state, GuiKind.Self));
    }

    [Fact]
    public void TheSuitsLineSaysThatOneOnlyWalks()
    {
        GuiItem[] Self(SuitNow suit, bool inFight = true) => [.. GuiNow.Of(new() { InFight = inFight, Suit = suit }, Learned.Nothing, false).Where(i => i.Kind == GuiKind.Self)];
        var line = Assert.Single(Self(new(74, BodyState.Healthy) { OnlyWalks = true }));
        Assert.Equal(("Suit 74 %", "you can only walk"), (line.Title, Assert.Single(line.Facts)));
        Assert.Equal(["damaged", "you can only walk"], Assert.Single(Self(new(0, BodyState.Damaged) { OnlyWalks = true })).Facts);
        Assert.Empty(Assert.Single(Self(new(74, BodyState.Healthy))).Facts);

        // It does nothing to one who lies there, and there is none of it without a fight.
        Assert.Equal(["downed"], Assert.Single(Self(new(0, BodyState.Downed) { OnlyWalks = true })).Facts);
        Assert.Empty(Assert.Single(Self(new(74, BodyState.Healthy) { OnlyWalks = true }, inFight: false)).Facts);
        Assert.Contains("with { OnlyWalks = OnlyWalks } : null,", Client("MatchGui.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void TheCardOfTwoSaysWhatItDoes()
    {
        var keys = new FightKeys(Ours);
        AbilityNow Two(ClientSees sees) => GuiMatch.StateOf(sees).InHand[1];
        const string does = "Stand still to aim. Whoever it hits can only walk for 1.5 seconds.";
        Assert.Equal(new("Covering Fire", does, 0) { Harm = "100, 20 % more or less by chance" }, Two(Sees(keys)));
        var card = GuiNow.Of(GuiMatch.StateOf(Sees(keys)), Learned.Nothing, true).Where(i => i.Kind == GuiKind.Ability).ToList()[1];
        Assert.Equal(("2", "Covering Fire", does), (card.Key, card.Title, card.Why));
        Assert.Equal(["ready", "100, 20 % more or less by chance"], card.Facts);

        // Each key is dark for its own time: after a burst for the pause, and after an aim 2 for as long as it recovers.
        Assert.Equal((1, 1), (GuiMatch.StateOf(Sees(Shot(10_000), 10_500)).InHand[0].ReadyInSeconds, Two(Sees(Shot(10_000), 10_500)).ReadyInSeconds));
        Assert.NotNull(keys.Press(FightAbility.CoveringFire, FightRefusal.None, 10_000));
        keys.Take(10_000);
        Assert.Equal((2, 6), (GuiMatch.StateOf(Sees(keys, 10_000)).InHand[0].ReadyInSeconds, Two(Sees(keys, 10_000)).ReadyInSeconds));

        // The seconds are the file's, and a file without them promises none.
        Assert.Equal("Stand still to aim. Whoever it hits can only walk for 3 seconds.", GuiWords.CoveringFire(0, 3).Does);
        Assert.Equal("Stand still to aim. Whoever it hits can only walk for 1 second.", GuiWords.CoveringFire(0, 1).Does);
        Assert.Equal("Stand still to aim. Whoever it hits can only walk for 1 second.", GuiWords.CoveringFire(0, 1.04).Does);
        Assert.Equal("Stand still to aim.", GuiWords.CoveringFire(0, 0).Does);

        // What it does not do is said nowhere.
        Assert.All(
            GuiStates.All.Concat(GuiStates.InTheMatch).SelectMany(m => EveryWay(m.State)),
            items => Assert.DoesNotContain("spoils", All(items), StringComparison.OrdinalIgnoreCase));
        Assert.All(GuiWords.Carbine(0, 0), a => Assert.DoesNotContain("spoils", a.Does, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ARefusedAimSaysWhatToDo()
    {
        const FightAbility cover = FightAbility.CoveringFire;
        foreach (var (why, said) in new[] { (FightRefusal.Moves, "Stand still to aim"), (FightRefusal.Broke, "You moved"), (FightRefusal.Stopped, "No clear shot") })
        {
            var says = new GameSays();
            says.Take(new PressShown(4, cover, false, why), 0);
            Assert.Equal(said, Said(new() { InFight = true, Word = says.Now(0) }, GuiKind.Word));
            says.Take(new PressShown(5, cover, true, FightRefusal.None), 200);
            Assert.Null(says.Now(200));
        }
    }

    [Fact]
    public void AFallByItIsNamed()
    {
        Assert.Equal("covering fire from Player 1", GuiWords.HitBy(TrialHit.CoveringFire, 1));
        Assert.Equal("covering fire", GuiWords.HitBy(TrialHit.CoveringFire, 0));
        Assert.All(Enum.GetValues<TrialHit>().Except([TrialHit.Unknown]), h => Assert.NotNull(GuiWords.HitBy(h, 1)));
    }

    // It is dark for whoever is marked, by its name as before, and no time is said: nobody knows when the work is let go. With Alt it says why.
    [Theory]
    [InlineData(true, "1", "Controlled Burst")]
    [InlineData(true, "2", "Covering Fire")]
    [InlineData(false, "1", "Aimed shot")]
    public void AtWorkTheKeyIsDarkAndCountsNothing(bool inFight, string key, string name)
    {
        var free = Sees(inFight ? new(Ours) : null);
        GuiItem Key(ClientSees sees, bool more) => Assert.Single(GuiNow.Of(GuiMatch.StateOf(sees), Learned.Nothing, more), i => i.Kind == GuiKind.Ability && i.Key == key);

        var (lit, dark) = (Key(free, false), Key(free with { HandsBusy = true }, false));
        Assert.Equal((true, key == "1"), (lit.Ready, lit.Now)); // of two that are ready the first is the one to press now
        Assert.Equal((false, false), (dark.Ready, dark.Now));
        Assert.Equal((key, name), (dark.Key, dark.Title));
        Assert.Equal((lit.Key, lit.Title), (dark.Key, dark.Title));
        Assert.Empty(dark.Facts);

        var (more, why) = (Key(free, true), Key(free with { HandsBusy = true }, true));
        Assert.Equal("ready", more.Facts[0]);
        Assert.False(why.Ready);

        // And nothing more: what a shot does, and how hard, is said again when the hands are free. Two keys beside the card of the work have no room for it.
        Assert.Equal((inFight ? 2 : 1, true), (more.Facts.Count, more.Why is not null)); // how hard the aimed shot hits is said nowhere
        Assert.Equal(["Not while you work"], why.Facts);
        Assert.Null(why.Why);

        // In the pause the time stands, at work too.
        var pause = free with { HandsBusy = true, Leaving = new(null, null, 0, 2) };
        foreach (var item in new[] { Key(pause, false), Key(pause, true) })
        {
            Assert.Equal(("ready in 2 s", false), (item.Facts[0], item.Ready));
        }
    }

    // It is a tool's own then, and that is what one works with.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AToolsOwnAbilityIsNotDarkAtWork(bool inFight)
    {
        foreach (var recipe in new[] { GearThings.CuttingTorch, GearThings.TestTool })
        {
            var state = GuiMatch.StateOf(Sees(inFight ? new(Ours) : null) with { TargetId = 0, HandsBusy = true, Carried = [new(1, recipe, GearPlace.Tool)] });
            Assert.Equal(GuiWords.AbilitiesOf(CellThings.KindOf(recipe)), state.InHand);
            Assert.NotEmpty(state.InHand);
            Assert.All(GuiNow.Of(state, Learned.Nothing, true).Where(i => i.Kind == GuiKind.Ability), i => Assert.Equal((true, "ready"), (i.Ready, i.Facts[0])));
        }
    }

    // The card of the work, the word and the mark are the three, and the key gives way.
    [Fact]
    public void AtWorkTheWordHasRoom()
    {
        var scene = Assert.Single(GuiStates.InAFight, s => s.Name == "in a fight, refused at work");
        Assert.Equal([true, true], scene.State.InHand.Select(a => a.HandsBusy));
        foreach (var learned in new[] { Learned.Nothing, GuiNow.LearnedOf(scene.State) })
        {
            var items = GuiNow.Of(scene.State, learned, false);
            Assert.Equal("Not while you work", Assert.Single(items, i => i.Kind == GuiKind.Word).Title);
            Assert.Single(items, i => i.Kind == GuiKind.Card);
            Assert.Single(items, i => i.Kind == GuiKind.Target);
            Assert.InRange(GuiNow.Things(items), 3, GuiNow.ThingsAtMost);
        }
    }

    // Whoever is hit at work presses 1 to answer, and it is then that they must read that the work is to be let go: so it takes the place of whatever passes.
    // The key is not on the screen meanwhile and cannot say it. The next hit is said again, and what else a fight says of a shot waits for the hit, as before.
    [Fact]
    public void WhoeverIsHitAtWorkIsToldThatTheHandsAreBusy()
    {
        PressShown Not(FightRefusal why) => new(0, Burst, false, why);
        foreach (var stands in new Word[] { new(WordKind.Hit, 8), new(WordKind.OreTaken, 100), new(WordKind.NotByItself, (int)SafelyReason.Heard, Silo.Steps[0]) })
        {
            var says = new GameSays();
            says.Say(stands, 0);
            says.Take(Not(FightRefusal.HandsBusy), 100);
            Assert.Equal((WordKind.NotFired, (int)FightRefusal.HandsBusy), (says.Now(100)!.Kind, says.Now(100)!.Number));
            Assert.Equal("Not while you work", Said(new() { Word = says.Now(100) }, GuiKind.Word));
            says.TakeHit(8, inFight: false, 200);
            Assert.Equal(WordKind.Hit, says.Now(200)!.Kind);

            foreach (var other in new[] { FightRefusal.Runs, FightRefusal.NobodyMarked })
            {
                var before = new GameSays();
                before.Say(stands, 0);
                before.Take(Not(other), 100);
                Assert.Equal(stands, before.Now(100));
            }
        }

        // What lasts stands over it: for one who lies there the hands are not why.
        var lies = new GameSays();
        lies.Say(new(WordKind.Down), 0);
        lies.Take(Not(FightRefusal.HandsBusy), 100);
        Assert.Equal(WordKind.Down, lies.Now(100)!.Kind);
    }

    [Fact]
    public void TheWordGoesWhenTheHandsAreFree()
    {
        var says = new GameSays();
        says.Take(new PressShown(0, Burst, false, FightRefusal.HandsBusy), 0);
        says.LookAtHands(areBusy: true, 10);
        says.LookAtMark(isMarked: true, 10);
        Assert.Equal((WordKind.NotFired, (int)FightRefusal.HandsBusy), (says.Now(10)!.Kind, says.Now(10)!.Number));
        says.LookAtHands(areBusy: false, 20);
        Assert.Null(says.Now(20));

        // The word for the run, and any other, is not its to take.
        says.Take(new PressShown(0, Burst, false, FightRefusal.Runs), 100);
        says.LookAtHands(areBusy: false, 110);
        Assert.Equal((int)FightRefusal.Runs, says.Now(110)!.Number);
        says.Say(new(WordKind.Hit, (int)FightRefusal.HandsBusy), 5_000);
        says.LookAtHands(areBusy: false, 5_010);
        Assert.Equal(WordKind.Hit, says.Now(5_010)!.Kind);
    }

    // Wiring. What goes out is what FightKeys gives; the sound counts what it shows and not today's three seconds; and today's words of the town come first.
    [Fact]
    public void EachShownPressSoundsOnce()
    {
        var keys = new FightKeys(Ours with { PauseTurns = 12 });
        var (sent, sounded) = (new List<byte>(), new List<byte>());
        foreach (var at in new[] { 0, 1_200 })
        {
            sent.Add(Assert.IsType<PressAbility>(keys.Press(Burst, FightRefusal.None, at)).Number);
            for (var ms = at; ms < at + 1_000; ms += 100)
            {
                sounded.AddRange(keys.Take(ms).Where(s => s.Went).Select(s => s.Number));
            }
        }

        Assert.Equal([1, 2], sent);
        Assert.Equal(sent, sounded);

        var (fight, gui, sound) = (Client("Match.Fight.cs"), Client("MatchGui.cs"), Client("Match.Sound.cs"));
        Assert.Contains("foreach (var shown in fight.Take(now))", fight, StringComparison.Ordinal);
        Assert.Contains("shotsShown += shown.Went ? 1 : 0;", fight, StringComparison.Ordinal);
        Assert.Contains("connection?.SendReliable(press);", fight, StringComparison.Ordinal);
        var fires = Body(gui, "private void Fire(ulong now)");
        Assert.InRange(fires.IndexOf("PressBurst((long)now)", StringComparison.Ordinal), fires.IndexOf("outpost.RefusesShot(", StringComparison.Ordinal), fires.IndexOf("SendShot(", StringComparison.Ordinal));
        Assert.Single(gui.Split('\n'), l => l.Contains("shotsAsked++", StringComparison.Ordinal));
        Assert.Contains("shotsAsked++", Body(gui, "private void SendShot(long now)"), StringComparison.Ordinal);
        var tally = Body(sound, "private void TakeShot(Match match, double seconds)");
        Assert.InRange(tally.IndexOf("Moved(ref shown, match.shotsShown)", StringComparison.Ordinal), 1, tally.IndexOf("Moved(ref asked, match.shotsAsked)", StringComparison.Ordinal));
    }

    // Wiring: what comes of a press is looked at once a picture, after the keys; the answer, the screen and the key are the fight's too.
    [Fact]
    public void TheMatchAsksTheFightWhereItMust()
    {
        var (match, gui) = (Client("Match.cs"), Client("MatchGui.cs"));
        Assert.Contains("\n        NumberKeys(now);\n        LookAtFight((long)now);\n", match, StringComparison.Ordinal);
        Assert.Contains("case PressAnswer answer:\n                fight?.Answer(answer, (long)Time.GetTicksMsec());", match, StringComparison.Ordinal);
        Assert.Contains("PerceptionText.HitLine(you.HitDamage, fight is not null)", match, StringComparison.Ordinal);
        Assert.Contains("Items, (long)now, screenState.OneIsBurst);", gui, StringComparison.Ordinal);
        Assert.Contains("\n        Fight = fight,\n", gui, StringComparison.Ordinal);
        Assert.Contains("says.LookAtMark(markHeld.Target is not null, now);", Client("Match.Fight.cs"), StringComparison.Ordinal);
    }

    // Wiring: what the client can see for itself, in the order that the server asks it, and how fast it goes as the server measures it.
    [Fact]
    public void WhatTheClientKnowsIsAskedAsTheServerAsksIt()
    {
        var known = Client("Match.Fight.cs");
        known = known[known.IndexOf("private FightRefusal WhyNot(long now) =>", StringComparison.Ordinal)..];
        known = known[..known.IndexOf(';', StringComparison.Ordinal)];
        Assert.Equal(
            "!leaving.MayShoot(serverTurn) ? FightRefusal.Pause : downed ? FightRefusal.Down : HandsAreBusy ? FightRefusal.HandsBusy : Signature.MovementFromSpeed((int)Math.Round(OwnSpeed() * 100)) == Movement.Running ? FightRefusal.Runs : !markHeld.Holds(now) ? FightRefusal.NobodyMarked : FightRefusal.None",
            string.Join(' ', known.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[5..]));
        Assert.DoesNotContain("keys.IsDown", known, StringComparison.Ordinal);
    }

    // Wiring: a file that cannot be read is a fault, and nobody goes on into the world as if there were no fight.
    [Fact]
    public void AFightThatCannotBeReadIsAFault()
    {
        var match = Client("Match.cs");
        Assert.Contains("if (TakesFight(w.Fight))\n                {\n                    OnWelcome(w);", match, StringComparison.Ordinal);
        var takes = Body(Client("Match.Fight.cs"), "private bool TakesFight(string? json)");
        Assert.Contains("catch (InvalidDataException", takes, StringComparison.Ordinal);
        Assert.Contains("SayFault(", takes, StringComparison.Ordinal);
        Assert.Contains("fight = json is null ? null : new FightKeys(FightFile.Parse(json));", takes, StringComparison.Ordinal);

        // The word of it stands alone then, since nothing looks for a server any more.
        var says = new GameSays();
        says.Look(new Link(Up: false, Welcomed: false, GroundReady: true, Standing: false, Faulty: true, SilentMs: 0), 0);
        Assert.Equal(WordKind.Fault, says.Now(0)!.Kind);
    }

    private static GuiItem? SuitOf(SuitNow suit, bool inFight = true, bool more = false) =>
        GuiNow.Of(new() { InFight = inFight, Suit = suit }, Learned.Nothing, more).SingleOrDefault(i => i.Kind == GuiKind.Self);

    [Fact]
    public void ThePieceThatWentIsPaleForHalfASecond()
    {
        var line = new SuitLine();
        SuitNow now = new(0, BodyState.Healthy);
        void Told(int suit, long nowMs) => line.Take(now = new(suit, BodyState.Healthy), nowMs);
        (float?, float?) At(long nowMs) => SuitOf(now with { Stood = line.Stood(nowMs) }) is { } item ? (item.Progress, item.Pale) : default;

        Told(74, 0);
        Assert.Equal((0.74f, null), At(0));
        Told(66, 1_000);
        Assert.Equal((0.66f, 0.74f), At(1_000));
        Told(66, 1_100);
        Assert.Equal((0.66f, 0.74f), At(1_499));
        Assert.Equal((0.66f, null), At(1_500));

        // Another meanwhile: from where it stood before the first, and each piece for its own half second.
        Told(58, 2_000);
        Told(50, 2_300);
        Assert.Equal((0.5f, 0.66f), At(2_300));
        Assert.Equal((0.5f, 0.66f), At(2_499));
        Assert.Equal((0.5f, 0.58f), At(2_500));
        Assert.Equal((0.5f, 0.58f), At(2_799));
        Assert.Equal((0.5f, null), At(2_800));

        // The one that spends it takes a piece too. After that there is none left to take.
        Told(8, 3_000);
        Told(0, 4_000);
        Assert.Equal((0f, 0.08f), At(4_000));
        Told(0, 5_000);
        Assert.Equal((0f, null), At(5_000));
    }

    // It runs out towards what is left, in its half second.
    [Fact]
    public void ThePalePieceDrawsTogether()
    {
        var line = new SuitLine();
        SuitNow now = new(0, BodyState.Healthy);
        void Told(int suit, long nowMs) => line.Take(now = new(suit, BodyState.Healthy), nowMs);
        float? At(long nowMs) => SuitOf(now with { Stood = line.Stood(nowMs), Reaches = line.Reaches(nowMs) })?.PaleNow;

        Told(74, 0);
        Assert.Null(At(0));
        Told(66, 1_000);
        Assert.Equal(0.74f, At(1_000)!.Value, 4);
        Assert.Equal(0.70f, At(1_250)!.Value, 4);
        Assert.InRange(At(1_499)!.Value, 0.66f, 0.6602f);
        Assert.Null(At(1_500));

        // Another meanwhile: the one that reaches farthest is what is seen, and it does not jump when the first is over.
        Told(58, 2_000);
        Told(50, 2_300);
        Assert.Equal(0.58f, At(2_300)!.Value, 4);
        Assert.Equal(0.5f + (0.08f * 0.602f), At(2_499)!.Value, 4);
        Assert.Equal(0.5f + (0.08f * 0.6f), At(2_500)!.Value, 4);
        Assert.Null(At(2_800));

        // The bench has a moment alone, and shows it whole. No other world has any of it.
        Assert.Equal(0.74f, SuitOf(Whole with { Suit = 66, Stood = 74 })!.PaleNow);
        Assert.Null(SuitOf(Whole with { Suit = 66, Stood = 74, Reaches = 70 }, inFight: false)!.PaleNow);
    }

    // How it is drawn, on a line of 200 points that is 5 thick: where it begins and ends, and how much higher than the line it is on each side.
    [Theory]
    [InlineData(0, 132, 148)]
    [InlineData(250, 132, 140)]
    [InlineData(499, 132, 132)]
    public void ThePalePieceIsNoHandle(long sinceMs, float from, float to)
    {
        var line = new SuitLine();
        line.Take(new(74, BodyState.Healthy), 0);
        line.Take(new(66, BodyState.Healthy), 1_000);
        var now = 1_000 + sinceMs;
        var item = SuitOf(Whole with { Suit = 66, Stood = line.Stood(now), Reaches = line.Reaches(now) })!;
        var piece = SuitLine.PieceOf(200, 5, item.Progress!.Value, item.Pale, item.PaleNow);
        Assert.Equal((from, to), (piece.From, piece.To));
        Assert.InRange((5 + (2 * piece.Over)) / 5, 1, 1.5f);
        Assert.Equal(to > from, piece.Over > 0);
    }

    [Fact]
    public void AGrazeInASmallWindowHasALeastLengthThatRunsOutToo()
    {
        // One percent of 100 points is one point: it begins at the line's own thickness.
        Assert.Equal((50, 54, 1), SuitLine.PieceOf(100, 4, 0.5f, 0.51f, 0.51f));
        Assert.Equal((50, 52, 1), SuitLine.PieceOf(100, 4, 0.5f, 0.51f, 0.505f));

        // Never out of the line, nor beside it when nothing went, and a thin line has it no higher than itself.
        Assert.Equal((99, 100, 1), SuitLine.PieceOf(100, 4, 0.99f, 1, 1));
        Assert.Equal((50, 50, 0), SuitLine.PieceOf(100, 4, 0.5f, null, null));
        Assert.Equal((50, 60, 0), SuitLine.PieceOf(100, 2, 0.5f, 0.6f, 0.6f));

        // Wiring: the client draws it as is said here, and tells the screen how far it reaches.
        Assert.Contains("SuitLine.PieceOf(box.Size.X, box.Size.Y, share, pale, paleNow)", Client("Gui/GuiLayout.cs"), StringComparison.Ordinal);
        Assert.Contains("left, item.Pale, item.PaleNow);", Client("Gui/GuiLayoutParty.cs"), StringComparison.Ordinal);
        Assert.Contains("Stood = ownSuit.Stood((long)now), Reaches = ownSuit.Reaches((long)now)", Client("MatchGui.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void AMendedSuitAndANewLifeShowNothingPale()
    {
        // A window that begins with a worn suit has lost nothing before anybody's eyes.
        var line = new SuitLine();
        line.Take(new(40, BodyState.Damaged), 0);
        Assert.Null(line.Stood(0));

        // It rises, also to less than it stood at first.
        line.Take(new(20, BodyState.Damaged), 1_000);
        Assert.Equal(40, line.Stood(1_000));
        line.Take(new(30, BodyState.Damaged), 1_100);
        Assert.Null(line.Stood(1_100));
        line.Take(new(25, BodyState.Damaged), 1_200);
        Assert.Equal(30, line.Stood(1_200));

        // One who stands up has another suit, whatever is left of it.
        line.Take(new(0, BodyState.Downed), 2_000);
        Assert.Equal(25, line.Stood(2_000));
        line.Take(new(0, BodyState.Healthy), 2_100);
        Assert.Null(line.Stood(2_100));
        line.Take(new(10, BodyState.Downed), 3_000);
        line.Take(new(5, BodyState.Healthy), 3_100);
        Assert.Null(line.Stood(3_100));
    }

    // It is the line that tells it, to one who knows the screen and to one who does not, with no word beside; and in no other world.
    [Fact]
    public void ThePalePieceStandsOnItsOwn()
    {
        var hit = Whole with { Suit = 66, Stood = 74 };
        var state = GuiMatch.StateOf(Sees(new(Ours)) with { Suit = hit });
        Assert.All(EveryWay(state), items => Assert.Equal(0.74f, items.Single(i => i.Title == "Suit 66 %").Pale));
        Assert.All(EveryWay(state), items => Assert.DoesNotContain(items, i => i.Kind == GuiKind.Word));
        Assert.Equal("Suit 66 %", Said(state, GuiKind.Self));

        Assert.All(EveryWay(GuiMatch.StateOf(Sees(null) with { Suit = hit })), items => Assert.All(items, i => Assert.Null(i.Pale)));
        Assert.Null(SuitOf(Whole with { Suit = 66 })!.Pale);
        Assert.Null(SuitOf(Whole with { Suit = 66, Stood = 60 })!.Pale);
    }

    [Fact]
    public void TheCardSaysWhatChanceDoesInWords()
    {
        var burst = Ours.Abilities[Burst];
        string Of(int tenths, int perMille) => GuiWords.HarmOf(burst with { HarmTenths = tenths }, Ours with { HarmVariesPerMille = perMille });
        Assert.Equal("21, a third more or less by chance", Of(210, 330));
        Assert.Equal("21, a third more or less by chance", Of(210, 300));
        Assert.Equal("21, a third more or less by chance", Of(210, 360));
        Assert.Equal("21, 29 % more or less by chance", Of(210, 290));
        Assert.Equal("21, 37 % more or less by chance", Of(210, 370));
        Assert.Equal("21.5, 36.5 % more or less by chance", Of(215, 365));
        Assert.Equal("21", Of(210, 0));

        // From the figures that the server told, with Alt alone, in the pause too.
        GuiItem Card(FightKeys keys, long nowMs, bool more) => GuiNow.Of(GuiMatch.StateOf(Sees(keys, nowMs)), Learned.Nothing, more).Single(i => i is { Kind: GuiKind.Ability, Key: "1" });
        Assert.Equal(["ready", "21, 20 % more or less by chance"], Card(new(Ours), 10_000, true).Facts);
        Assert.Equal(["ready in 1 s", "21, 20 % more or less by chance"], Card(Shot(10_000), 10_500, true).Facts);
        Assert.Empty(Card(new(Ours), 10_000, false).Facts);
        Assert.Equal("Hits hardest when your aim is at 100 %.", Card(new(Ours), 10_000, true).Why);
        Assert.DoesNotContain("by chance", All(GuiNow.Of(GuiMatch.StateOf(Sees(null)), Learned.Nothing, true)), StringComparison.Ordinal);
    }

    // A hit each second for as long as they stand: they are read for as long as without one, and the hit has no word of its own.
    [Fact]
    public void AHitDoesNotCoverWhatOneMustRead()
    {
        var (hit, calm) = (new GameSays(), new GameSays());
        var refused = new PressShown(0, Burst, false, FightRefusal.Runs);
        for (var ms = 0; ms < 20_000; ms += 100)
        {
            if (ms % 1_000 == 0)
            {
                hit.TakeHit(1, inFight: true, ms);
            }

            foreach (var says in new[] { hit, calm })
            {
                switch (ms)
                {
                    case 500 or 5_000:
                        says.Take(refused, ms);
                        break;
                    case 10_100:
                        says.Say(new(WordKind.BagAtWork), ms);
                        break;
                }
            }

            Assert.Equal(calm.Now(ms), hit.Now(ms));
        }

        // But whoever is hit is not whole any more.
        hit.Say(new(WordKind.WholeAgain), 20_000);
        hit.TakeHit(1, inFight: true, 20_100);
        Assert.Null(hit.Now(20_100));

        // Why a shot did not go does not stand in the place of that one is down, also before more is told of the fall; in no other world is that changed.
        string Fallen(FightKeys? fight, Word? word) => Said(GuiMatch.StateOf(Sees(fight) with { Suit = new(0, BodyState.Downed), Word = word }), GuiKind.Word);
        Assert.Equal("You are down", Fallen(new(Ours), null));
        Assert.Equal("You are down", Fallen(new(Ours), new(WordKind.NotFired, (int)FightRefusal.Runs)));
        Assert.Equal("You are down", Fallen(new(Ours), new(WordKind.Hit, 1)));
        Assert.StartsWith("The server is silent", Fallen(new(Ours), new(WordKind.Silent, 5)), StringComparison.Ordinal);
        Assert.Equal("You are hit / suit −1 %", Fallen(null, new(WordKind.Hit, 1)));
    }

    // Wiring: every condition that the server tells of is looked at, and the screen is told what has just gone.
    [Fact]
    public void TheMatchFollowsTheOwnSuit()
    {
        var takes = Body(Client("Match.cs"), "private void ShowYou(You you)");
        Assert.Contains("ownSuit.Take(new SuitNow(you.Suit, (BodyState)you.Body), (long)Time.GetTicksMsec());", takes, StringComparison.Ordinal);
        Assert.Contains("new SuitNow(you.Suit, (BodyState)you.Body) { Stood = ownSuit.Stood((long)now), Reaches = ownSuit.Reaches((long)now) }", Client("MatchGui.cs"), StringComparison.Ordinal);
    }

    // He whom I have marked stands thirty metres off, sees me and aims at me too: a duel.
    private static ClientSees Duel(bool warns, int suit = 100) => Sees(new(Ours)) with
    {
        Others = [new(7, 2, 3_000, 0, Perception.Seen, 60)],
        AimWarningStands = warns,
        Suit = new(suit, BodyState.Healthy),
    };

    private static IReadOnlyList<GuiItem> Shown(ClientSees sees, bool more = false) => GuiNow.Of(GuiMatch.StateOf(sees), Learned.Nothing, more);

    [Fact]
    public void InADuelMyOwnSuitIsAlwaysThere()
    {
        foreach (var suit in new[] { 100, 40 })
        {
            foreach (var sees in new[] { Duel(true, suit), Duel(false, suit), Duel(true, suit) with { TargetId = 0 }, Duel(false, suit) with { TargetId = 0 }, Duel(true, suit) with { Others = [new(7, 2, 3_000, 0)] } })
            {
                foreach (var word in new Word?[] { null, new(WordKind.NotFired, (int)FightRefusal.Runs), new(WordKind.WholeAgain), new(WordKind.Hit, 8) })
                {
                    foreach (var items in EveryWay(GuiMatch.StateOf(sees with { Word = word })).SkipLast(1))
                    {
                        Assert.Equal($"Suit {suit} %", Assert.Single(items, i => i.Kind == GuiKind.Self).Title);
                        Assert.InRange(GuiNow.Things(items), 1, GuiNow.ThingsAtMost);
                    }
                }
            }
        }

        // The piece that went is there wherever the line is, to one who has just lost it.
        Assert.Equal(0.74f, Shown(Duel(true) with { Suit = Whole with { Suit = 66, Stood = 74 } }).Single(i => i.Kind == GuiKind.Self).Pale);
    }

    [Fact]
    public void TheWarningHasTheKeysPlaceAndGivesItBack()
    {
        IReadOnlyList<GuiItem> Of(ClientSees sees, params GuiKind[] kinds)
        {
            var items = Shown(sees);
            Assert.Equal(kinds, items.Select(i => i.Kind));
            var state = GuiMatch.StateOf(sees);
            Assert.True(new NumberKeys().Look(true, false, false, false, items, 10_000, state.OneIsBurst).Fires);
            return items;
        }

        // What is said is first, then whoever is marked, the suit, that they aim, and the key.
        Assert.Equal("Someone aims at you", Of(Duel(true), GuiKind.Target, GuiKind.Self, GuiKind.Notice, GuiKind.Dots)[2].Title);
        Assert.True(Of(Duel(false), GuiKind.Target, GuiKind.Self, GuiKind.Ability, GuiKind.Ability)[2].Now);
        Of(Duel(true) with { Word = new(WordKind.NotFired, (int)FightRefusal.Runs) }, GuiKind.Word, GuiKind.Target, GuiKind.Self, GuiKind.Dots);
        Of(Duel(false) with { Word = new(WordKind.NotFired, (int)FightRefusal.Runs) }, GuiKind.Word, GuiKind.Target, GuiKind.Self, GuiKind.Dots);
    }

    // Who notices comes before a shot that is heard, as everywhere; neither has the place of the key while somebody is marked.
    [Fact]
    public void WhatStoodBehindTheWarningComesWhenThereIsRoom()
    {
        var sees = Duel(true) with { TargetId = 0, ShotHeard = new((byte)LoudKind.Shot, 0, 60) };
        string Behind(ClientSees s) => Said(GuiMatch.StateOf(s), GuiKind.Notice);
        Assert.Equal("Someone aims at you", Behind(sees));
        Assert.StartsWith("Player 2 sees you", Behind(sees with { AimWarningStands = false }), StringComparison.Ordinal);
        Assert.StartsWith("You hear a shot", Behind(sees with { AimWarningStands = false, Others = [new(7, 2, 3_000, 0, null, 60)] }), StringComparison.Ordinal);
        Assert.DoesNotContain(Shown(sees with { AimWarningStands = false, TargetId = 7 }), i => i.Kind == GuiKind.Notice);
    }

    [Fact]
    public void WithAltTheWarningIsToldAsLongAsAnybodyAims()
    {
        foreach (var warns in new[] { true, false })
        {
            var warning = Assert.Single(Shown(Duel(warns), more: true), i => i.Kind == GuiKind.Notice);
            Assert.Equal(("Someone aims at you", GuiWords.AimsAtYouWhy), (warning.Title, warning.Why));
            Assert.Equal(warns, Shown(Duel(warns)).Any(i => i.Title == "Someone aims at you"));
        }

        Assert.DoesNotContain(Shown(Duel(false) with { Others = [new(7, 2, 3_000, 0)] }, more: true), i => i.Title == "Someone aims at you");
    }

    // The suit's line, the flinch, the flash and the sound tell it.
    [Fact]
    public void AHitTakesNoPlaceOfItsOwn()
    {
        var hit = new Word(WordKind.Hit, 8);
        Assert.All(EveryWay(GuiMatch.StateOf(Duel(false, 66) with { Word = hit })), items => Assert.DoesNotContain(items, i => i.Kind == GuiKind.Word));
        Assert.Equal([GuiKind.Target, GuiKind.Self, GuiKind.Ability, GuiKind.Ability], Shown(Duel(false, 66) with { Word = hit }).Select(i => i.Kind));
        Assert.Equal("You are hit / suit −8 %", Said(GuiMatch.StateOf(Duel(false, 66) with { Word = hit, Fight = null }), GuiKind.Word));

        var says = new GameSays();
        says.TakeHit(8, inFight: false, 0);
        Assert.Equal(hit, says.Now(0));
        Assert.Contains("says.TakeHit(you.HitDamage, fight is not null, (long)hitLineAtMs);", Body(Client("Match.cs"), "private void ShowYou(You you)"), StringComparison.Ordinal);
    }

    [Fact]
    public void AWholeSuitIsNotToldWhereNobodyFights()
    {
        var alone = Sees(new(Ours)) with { TargetId = 0 };
        Assert.DoesNotContain(Shown(alone), i => i.Kind == GuiKind.Self);
        Assert.Equal("Suit 100 %", Shown(alone, more: true).First(i => i.Kind == GuiKind.Self).Title);

        // Nor in the open bag, nor to one who lies there and gets up again.
        Assert.DoesNotContain(Shown(Duel(true) with { BagOpen = true }), i => i.Kind == GuiKind.Self);
        var trial = new TrialFacts();
        trial.Take(new TrialNow((byte)TrialState.Down, 60), 10_000);
        Assert.DoesNotContain(Shown(Duel(true, 0) with { Trial = trial, Suit = new(0, BodyState.Downed) }), i => i.Kind == GuiKind.Self);

        // What a fight is: any one of these, and only where there is one.
        GuiState none = new() { InFight = true, Suit = Whole };
        (GuiState State, bool IsOn)[] states =
        [
            (none, false), (none with { Suit = null }, false), (none with { Target = new(2, 0) }, true), (none with { AimedAt = new(50, null) }, true), (none with { AimedAt = new(50, null) { Rests = true } }, true),
            (none with { Suit = new(99, BodyState.Healthy) }, true), (none with { Suit = new(100, BodyState.Damaged) }, true),
        ];
        Assert.All(states, s => Assert.Equal((s.IsOn, false), (s.State.FightIsOn, (s.State with { InFight = false }).FightIsOn)));
    }

    [Fact]
    public void WithoutAFightTheWarningStandsAsLongAsSomebodyAims()
    {
        foreach (var suit in new[] { 100, 74, 40 })
        {
            foreach (var sees in new[] { Duel(true, suit), Duel(true, suit) with { TargetId = 0 } })
            {
                var (before, after) = (GuiMatch.StateOf(sees with { Fight = null }), GuiMatch.StateOf(sees with { Fight = null, AimWarningStands = false }));
                foreach (var (stands, rests) in EveryWay(before).Zip(EveryWay(after)))
                {
                    Assert.Contains(rests, i => i.Title == "Someone aims at you");
                    Assert.Equal(stands.Select(i => i.Kind), rests.Select(i => i.Kind));
                    Assert.Equal(All(stands), All(rests));
                }
            }
        }

        // A whole suit is not told there, and one that is nearly spent comes after the warning.
        Assert.Equal([GuiKind.Target, GuiKind.Notice, GuiKind.Ability], Shown(Duel(false) with { Fight = null }).Select(i => i.Kind));
        Assert.Equal([GuiKind.Target, GuiKind.Notice, GuiKind.Self, GuiKind.Dots], Shown(Duel(false, 40) with { Fight = null }).Select(i => i.Kind));
    }

    // What a click has marked beside the fight takes no place of its own: the target and the own suit stay, and there are three things at most.
    [Fact]
    public void AThingThatIsMarkedInAFightTakesNothingFromIt()
    {
        var thing = new Pointed(PointedKind.Thing, 1);
        foreach (var scene in GuiStates.InAFight)
        {
            foreach (var (before, after) in EveryWay(scene.State).Zip(EveryWay(scene.State with { Marked = thing })))
            {
                Assert.Equal(All(before), All(after.Where(i => i.Kind != GuiKind.Marked)));
                Assert.Equal(thing, Assert.Single(after, i => i.Kind == GuiKind.Marked).Marks);
            }

            // In reach it has E, but not from one who works; and the card is one of the three.
            var card = GuiNow.Of(scene.State with { Word = null, Thing = GearThings.CuttingTorch, Marked = thing, MarkedIsInReach = true }, Learned.Nothing, false);
            GuiKind[] stand = scene.Name switch
            {
                // Who takes aim is said whatever else there is (TakesAimIsNeverTheOneThatWaits), and with somebody marked the suit waits for it.
                "in a fight, someone takes aim" => [GuiKind.Notice, GuiKind.Target],
                "in a fight, someone takes aim, and nobody is marked" => [GuiKind.Notice, GuiKind.Self],
                _ => [GuiKind.Target, GuiKind.Self],
            };
            Assert.Equal([GuiKind.Card, .. stand, GuiKind.Dots, GuiKind.Marked], card.Select(i => i.Kind));
            Assert.Equal(scene.Name == "in a fight, refused at work" ? GuiDo.Work : GuiDo.PickUp, GuiNow.EDoes(card));
            Assert.Equal(3, GuiNow.Things(card));
        }
    }

    // Wiring: it is asked each time the screen is made anew, of what the screen is made of.
    [Fact]
    public void TheMatchAsksWhetherTheWarningStands()
    {
        var gui = Client("MatchGui.cs");
        Assert.Contains("\n            sees = SeesNow(now);\n            sees = sees with { AimWarningStands = aimWarnings.Look(sees, isCovered: start?.IsSeen == false) };\n", gui, StringComparison.Ordinal);
        Assert.Contains("    private readonly AimWarnings aimWarnings = new();\n", gui, StringComparison.Ordinal);
    }

    // Only in the window that is heard without the keys, which the other one has: there N is, too. In every match of two windows, with a fight or without.
    [Fact]
    public void ItIsSaidWhichWindowIsHeard()
    {
        const string keys = "This window has no keys / Press [F1] in the other window, or click.";
        foreach (var fight in new FightKeys?[] { null, new(Ours) })
        {
            var sees = Sees(fight) with { KeysElsewhere = true };
            Assert.Equal(keys, Word(sees));
            Assert.Equal($"{keys} This window is heard. [N] in the other window turns that off.", Word(sees with { IsHeard = true }));
            Assert.DoesNotContain("[N]", All(GuiNow.Of(GuiMatch.StateOf(sees with { KeysElsewhere = false, IsHeard = true }), Learned.Nothing, true)), StringComparison.Ordinal);
        }

        // It stands for as long as it is so. One who knows it is told as much in few words: where the keys are, and where the sound. Alt has them all.
        var state = new GuiState { KeysElsewhere = true, IsHeard = true };
        var (isNew, knows) = (Learned.Nothing, GuiNow.LearnedOf(state));
        GuiItem Line(Learned learned, bool more) => GuiNow.Of(state, learned, more).Single(i => i.Kind == GuiKind.Word);
        Assert.Equal((GuiWords.KeysElsewhere, "Keys there: [F1], sound here: [N] there."), (Line(knows, false).Title, Line(knows, false).Why));
        Assert.Equal(Line(isNew, false).Why, Line(knows, true).Why);
        Assert.InRange(Line(knows, false).Words, 1, GuiNow.CardWordsKnownAtMost);
        Assert.InRange(Line(isNew, false).Words, GuiNow.CardWordsKnownAtMost + 1, GuiNow.CardWordsNewAtMost);

        // Without N the line is the old one for both.
        state = state with { IsHeard = false };
        Assert.Equal((Line(isNew, false), string.Empty), (Line(GuiNow.LearnedOf(state), false), Line(isNew, false).Learns));
        Assert.Contains("IsHeard = heardWindow.IsHeard,", Client("MatchGui.cs"), StringComparison.Ordinal);

        static string Word(ClientSees sees) => GuiNow.Of(GuiMatch.StateOf(sees), Learned.Nothing, false).Single(i => i.Kind == GuiKind.Word) is var item ? $"{item.Title} / {item.Why}" : "";
    }

    [Fact]
    public void WithoutAFightTheOldWordsStand()
    {
        var hit = GuiMatch.StateOf(Sees(null) with { Word = new(WordKind.Hit, 8), Suit = new(0, BodyState.Damaged) });
        Assert.False(hit.InFight);
        Assert.Equal("You are hit / suit −8 %", Said(hit, GuiKind.Word));
        Assert.Equal("Suit 0 % / you are hurt", Said(hit, GuiKind.Self));
        Assert.Equal("One more hit and you are down.", GuiNow.Of(hit, Learned.Nothing, false).Single(i => i.Kind == GuiKind.Self).Why);
        Assert.Equal("It is spent. Two more hits take you down.", GuiWords.SuitWhy(new(0, BodyState.Healthy)));
        Assert.Equal("Hit: -8", PerceptionText.HitLine(8));
        Assert.True(GuiMatch.StateOf(Sees(new(Ours))).InFight);
        Assert.Equal(["in a fight, ready", "in a fight, in the pause", "in a fight, the suit is spent", "in a fight, refused at a run", "in a fight, a hit has just taken of the suit", "in a fight, someone begins to aim", "in a fight, they still aim", "in a fight, someone takes aim", "in a fight, someone takes aim, and nobody is marked", "in a fight, you can only walk", "in a fight, an aim that was refused", "in a fight, the salvager has raised the weapon", "in a fight, he is behind something thin", "in a fight, both have good cover", "in a fight, he is hidden", "in a fight, both in cover, and you can only walk", "in a fight, refused at work"], GuiStates.InTheMatch.Where(s => s.State.InFight).Select(s => s.Name));
    }

    private static readonly ClientSees Behind = Sees(new(Ours));

    [Theory]
    [InlineData(Covered.Open)]
    [InlineData(Covered.Thin, "thin cover")]
    [InlineData(Covered.Solid, "good cover")]
    [InlineData(Covered.Hidden, "hidden")]
    public void ByTheMarkedOneItSaysWhatHeIsBehind(Covered cover, params string[] facts)
    {
        foreach (var items in EveryWay(GuiMatch.StateOf(Behind with { TargetCover = cover })))
        {
            var target = Assert.Single(items, i => i.Kind == GuiKind.Target);
            Assert.Equal("72 %", target.Title);
            Assert.Equal(facts, target.Facts);
            Assert.Empty(items.First(i => i.Kind == GuiKind.Self).Facts);
        }
    }

    [Theory]
    [InlineData(Covered.Open)]
    [InlineData(Covered.Thin, "thin cover")]
    [InlineData(Covered.Solid, "good cover")]
    [InlineData(Covered.Hidden, "hidden")]
    public void OnTheOwnLineItSaysWhatIAmBehind(Covered cover, params string[] facts)
    {
        (SuitNow Suit, string Title, string[] First)[] suits =
        [
            (Whole, "Suit 100 %", []), (new(40, BodyState.Healthy), "Suit 40 %", []), (new(0, BodyState.Damaged), "Suit 0 %", ["damaged"]),
            (new(42, BodyState.Healthy) { OnlyWalks = true }, "Suit 42 %", ["you can only walk"]),
        ];
        foreach (var (suit, title, first) in suits)
        {
            foreach (var items in EveryWay(GuiMatch.StateOf(Behind with { Suit = suit, OwnCover = cover })))
            {
                var self = items.First(i => i.Kind == GuiKind.Self);
                Assert.Equal(title, self.Title);
                Assert.Equal([.. first, .. facts], self.Facts);
                Assert.Empty(Assert.Single(items, i => i.Kind == GuiKind.Target).Facts);
            }
        }
    }

    // A line has two facts at most. The cover waits then, with its sentence, for the seconds that the walk lasts.
    [Fact]
    public void WhoIsDamagedAndCanOnlyWalkIsToldNoCover()
    {
        var sees = Behind with { Suit = new(0, BodyState.Damaged) { OnlyWalks = true } };
        foreach (var (without, with) in EveryWay(GuiMatch.StateOf(sees)).Zip(EveryWay(GuiMatch.StateOf(sees with { OwnCover = Covered.Solid }))))
        {
            Assert.Equal(["damaged", "you can only walk"], with.First(i => i.Kind == GuiKind.Self).Facts);
            Assert.Equal(All(without), All(with));
        }
    }

    // Marked, aimed at, held to the walk, and both in cover: there are the things that there were.
    [Fact]
    public void ItIsNoFourthThing()
    {
        foreach (var sees in new[] { Duel(true), Duel(false), Duel(true) with { TargetId = 0 } })
        {
            var before = sees with { Suit = new SuitNow(42, BodyState.Healthy) { OnlyWalks = true } };
            var after = before with { TargetCover = Covered.Thin, OwnCover = Covered.Hidden };
            foreach (var (one, other) in EveryWay(GuiMatch.StateOf(before)).Zip(EveryWay(GuiMatch.StateOf(after))))
            {
                Assert.Equal(one.Select(i => (i.Kind, i.Title)), other.Select(i => (i.Kind, i.Title)));
            }

            Assert.All(EveryWay(GuiMatch.StateOf(after)).SkipLast(1), items => Assert.InRange(GuiNow.Things(items), 1, GuiNow.ThingsAtMost));
        }
    }

    [Fact]
    public void OutsideAFightNothingIsSaidOfCover()
    {
        var sees = Duel(true, 74) with { Fight = null };
        var (before, after) = (GuiMatch.StateOf(sees), GuiMatch.StateOf(sees with { TargetCover = Covered.Thin, OwnCover = Covered.Solid }));
        Assert.Equal((Covered.Open, Covered.Open), (after.Target!.Cover, after.Suit!.Cover));

        // Nor by a screen that is told of it all the same.
        after = after with { Target = after.Target with { Cover = Covered.Thin }, Suit = after.Suit with { Cover = Covered.Solid } };
        Assert.All(EveryWay(before).Zip(EveryWay(after)), w => Assert.Equal(All(w.First), All(w.Second)));
    }

    // With Alt, and before it is known, in its own words before those of the lock and of the suit. It is no chance and no number.
    [Theory]
    [InlineData(Covered.Thin, "It takes some of what is fired at him.", "It takes some of what is fired at you.")]
    [InlineData(Covered.Solid, "It takes most of what is fired at him.", "It takes most of what is fired at you.")]
    [InlineData(Covered.Hidden, "Nothing gets there, and nothing comes from there.", "Nothing gets to you, and nothing comes from you.")]
    public void AltSaysWhy(Covered cover, string ofHim, string ofYou)
    {
        var items = Shown(Behind with { TargetCover = cover, OwnCover = cover }, more: true);
        Assert.Equal(ofHim + " Your aim at Player 2. This is the share of full damage, not the chance to hit.", items.Single(i => i.Kind == GuiKind.Target).Why);
        Assert.Equal(ofYou + " The suit takes the hits, then the body does.", items.First(i => i.Kind == GuiKind.Self).Why);
        Assert.Equal(ofYou + " The suit is spent. The body takes the hits.", GuiWords.SuitWhy(new(0, BodyState.Healthy) { Cover = cover }, inFight: true));

        // The two sentences together are no more than one who is new is given to read, also with all that the own line can say.
        foreach (var suit in new SuitNow[] { Whole, new(42, BodyState.Healthy) { OnlyWalks = true }, new(0, BodyState.Damaged) })
        {
            Assert.All(Shown(Behind with { TargetCover = cover, OwnCover = cover, Suit = suit }), i => Assert.InRange(i.Words, 0, GuiNow.CardWordsNewAtMost));
        }

        // Once it is known the word stands alone.
        var known = GuiMatch.StateOf(Behind with { TargetCover = cover, OwnCover = cover });
        Assert.All(GuiNow.Of(known, GuiNow.LearnedOf(known), false), i => Assert.Null(i.Why));
    }

    // Wiring: it is asked anew each time the screen is, of whoever is marked, in the picture or not, and where the others are drawn. Nobody else in the window reckons it.
    [Fact]
    public void TheMatchAsksWhatStandsBetween()
    {
        var gui = Client("MatchGui.cs");
        Assert.Contains("\n            sees = coverWords.Look(sees, markHeld.Target?.PlayerId ?? 0, SolidWorld.Of(sees.HasSilo, sees.HasOutpost, welcome?.Car ?? false), Ground.SmallWorld, DrawnAt);\n", gui, StringComparison.Ordinal);
        Assert.Contains("private (int XCm, int ZCm)? DrawnAt(int playerId) => NodeOf(playerId) is { } node ? (ground.WorldCm(node.Position.X), ground.WorldCm(node.Position.Z)) : null;", gui, StringComparison.Ordinal);
        Assert.Contains("\n    private readonly CoverWords coverWords = new();\n", gui, StringComparison.Ordinal);
    }

    private static string Client(string file) => ClientProject.RepoFile("client", file).ReplaceLineEndings("\n");

    // From the method's head to the line that closes it, whichever class it stands in.
    private static string Body(string file, string head)
    {
        var at = file.IndexOf(head, StringComparison.Ordinal);
        Assert.True(at >= 0, $"there is no {head}");
        var indent = file[(file.LastIndexOf('\n', at) + 1)..at];
        return file[at..file.IndexOf("\n" + indent + "}", at, StringComparison.Ordinal)];
    }
}
