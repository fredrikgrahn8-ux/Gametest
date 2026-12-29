using Gametest.Logic;
using Gametest.Logic.Fights;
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
        AbilityNow At(FightKeys keys, long nowMs) => Assert.Single(GuiMatch.StateOf(Sees(keys, nowMs)).InHand);
        Assert.Equal(new("Controlled Burst", "Hits hardest when your aim is at 100 %.", 0), At(new(Ours), 10_000));

        var keys = Shot(10_000);
        Assert.Equal((1, 1, 0), (At(keys, 10_000).ReadyInSeconds, At(keys, 10_999).ReadyInSeconds, At(keys, 11_000).ReadyInSeconds));
        var dark = Assert.Single(GuiNow.Of(GuiMatch.StateOf(Sees(keys, 10_500)), Learned.Nothing, false), i => i.Kind == GuiKind.Ability);
        Assert.Equal(("1", "Controlled Burst", "ready in 1 s", false, false), (dark.Key, dark.Title, dark.Facts[0], dark.Ready, dark.Now));
        var lit = Assert.Single(GuiNow.Of(GuiMatch.StateOf(Sees(keys, 11_000)), Learned.Nothing, false), i => i.Kind == GuiKind.Ability);
        Assert.Equal((true, true), (lit.Ready, lit.Now));

        // Longer for one who has just come back, and just after 1 stopped a countdown, as with today's shot.
        Assert.Equal(12, Assert.Single(GuiMatch.StateOf(Sees(keys, 11_000) with { Leaving = new(null, null, 0, 12) }).InHand).ReadyInSeconds);
        Assert.Equal(1, Assert.Single(GuiMatch.StateOf(Sees(keys, 11_000) with { OneSpentAtMs = 10_500 }).InHand).ReadyInSeconds);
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
        Assert.Equal(default, new NumberKeys().Look(false, true, true, false, [], 10_000, burst: true));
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
        foreach (var items in EveryWay(new() { InFight = true, Word = new(WordKind.Hit, percent) }))
        {
            var hit = Assert.Single(items);
            Assert.Equal(("You are hit", 0, null), (hit.Title, hit.Facts.Count, hit.Why));
            Assert.DoesNotContain(All(items), char.IsAsciiDigit);
        }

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
        Assert.All(Enum.GetValues<FightRefusal>().Except([FightRefusal.Runs, FightRefusal.NobodyMarked]), w => Assert.Null(GuiWords.NotFired(w)));

        var says = new GameSays();
        PressShown Not(FightRefusal why) => new(1, Burst, false, why);
        says.Take(Not(FightRefusal.Runs), 0);
        Assert.Equal("Not while you run", Said(new() { InFight = true, Word = says.Now(0) }, GuiKind.Word));
        Assert.Null(says.Now(3_000));
        says.Take(Not(FightRefusal.Pause), 4_000);
        says.Take(Not(FightRefusal.None), 4_000);
        Assert.Null(says.Now(4_000));

        // Also while something stands that is said for long, as after a trial, but not in place of a hit.
        says.Say(new(WordKind.WholeAgain), 5_000);
        says.Take(Not(FightRefusal.Runs), 5_100);
        Assert.Equal(WordKind.NotFired, says.Now(5_100)!.Kind);
        says.Say(new(WordKind.Hit, 8), 5_200);
        says.Take(Not(FightRefusal.Runs), 5_300);
        Assert.Equal(WordKind.Hit, says.Now(5_300)!.Kind);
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
        Assert.InRange(fires.IndexOf("PressBurst((long)now)", StringComparison.Ordinal), fires.IndexOf("outpost.RefusesShot(", StringComparison.Ordinal), fires.IndexOf("shotsAsked++", StringComparison.Ordinal));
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
            "!leaving.MayShoot(serverTurn) ? FightRefusal.Pause : downed ? FightRefusal.Down : Signature.MovementFromSpeed((int)Math.Round(OwnSpeed() * 100)) == Movement.Running ? FightRefusal.Runs : !markHeld.Holds(now) ? FightRefusal.NobodyMarked : FightRefusal.None",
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
        Assert.Equal(["in a fight, ready", "in a fight, in the pause", "in a fight, the suit is spent", "in a fight, refused at a run"], GuiStates.InTheMatch.Where(s => s.State.InFight).Select(s => s.Name));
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
