using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// The way out on the quiet screen, and the way back in.
public class GuiNowLeavingTests
{
    private static readonly GuiLeaving Here = new(LogOut.Seconds, null, 0, 0);
    private static readonly ClientSees AtTheSilo = new() { WorldAtMs = null, E = EHeld.No, HasSilo = true, XCm = Silo.XCm - 200, ZCm = Silo.ZCm };

    private static IReadOnlyList<GuiItem> Shown(GuiState state, bool known = false) => GuiNow.Of(state, known ? GuiNow.LearnedOf(state) : Learned.Nothing, false);

    private static IReadOnlyList<GuiItem> Shown(ClientSees sees, bool known = false) => Shown(GuiMatch.StateOf(sees), known);

    private static GuiItem Card(IEnumerable<GuiItem> items) => Assert.Single(items, i => i.Kind == GuiKind.Card);

    private static GuiItem Word(IEnumerable<GuiItem> items) => Assert.Single(items, i => i.Kind == GuiKind.Word);

    private static string Said(GuiItem item) => string.Join(" / ", (string[])[item.Title, .. item.Facts]);

    // Esc is the card's while it is up, the ask's while it waits for its answer, and the seconds' while they count; and nobody's in a world without a way out.
    [Fact]
    public void EscIsTheWayOutsWhileItIsUpOrCounts()
    {
        var leaving = new LeavingFacts();
        leaving.Escape();
        Assert.False(leaving.TakesEscape);

        leaving.Take(new(LogOut.Seconds, 0, 0));
        Assert.False(leaving.TakesEscape);
        leaving.Escape();
        Assert.True(leaving.TakesEscape);
        leaving.Escape();
        Assert.False(leaving.TakesEscape);

        // Asked and not answered yet.
        leaving.Escape();
        leaving.Key(true, 0);
        Assert.Equal(LeavingDoes.Ask, leaving.Key(true, (long)(LogOut.HoldSeconds * 1_000)));
        Assert.True(leaving.TakesEscape);
        leaving.Take(new(LogOut.Seconds, 700, 0));
        Assert.True(leaving.TakesEscape);
        leaving.Take(new(LogOut.Seconds, 0, 0));
        Assert.False(leaving.TakesEscape);
    }

    [Fact]
    public void TheCardSaysWhatItTakesAndBothKeys()
    {
        var card = Card(Shown(new GuiState { Leaving = Here }));
        Assert.Equal(("E", "hold", "Log out / 30 s", GuiDo.LogOut, true), (card.Key, card.KeySays, Said(card), card.Does, card.Now));
        Assert.Equal(("Esc", "stay"), (card.AsideKey, card.Aside));
        Assert.Equal("Stand still for thirty seconds. You come back here.", card.Why);
        Assert.Null(card.Progress);
        card = Card(Shown(new GuiState { Leaving = Here }, true));
        Assert.Equal(("Log out / 30 s", "stay", null), (Said(card), card.Aside, card.Why));

        // The words of the sentence are the rule's own number.
        Assert.Equal(30, LogOut.Seconds);
        Assert.Equal(0.5f, Card(Shown(new GuiState { Leaving = Here with { Held = 0.5 } })).Progress);
    }

    // In a town one is gone at once, and need not stand; and nobody who stands for five minutes is told of thirty seconds.
    [Theory]
    [InlineData(0, "Log out / now")]
    [InlineData(LogOut.UnderThreatSeconds, "Log out / 5 min")]
    [InlineData(60, "Log out / 1 min")]
    [InlineData(90, "Log out / 90 s")]
    public void WhereItTakesAnotherTimeItSaysSoAndNoMore(int seconds, string says)
    {
        var card = Card(Shown(new GuiState { Leaving = Here with { SecondsHere = seconds } }));
        Assert.Equal((says, null), (Said(card), card.Why));
    }

    [Theory]
    [InlineData(EHeld.Over)]
    [InlineData(EHeld.Waits)]
    public void AKeyFromBeforeMustBeLetGo(EHeld held)
    {
        Assert.Equal("let go, then hold", Card(Shown(new GuiState { Leaving = Here, E = held })).KeySays);

        // The hold itself is no such key.
        Assert.Equal("hold", Card(Shown(new GuiState { Leaving = Here with { Held = 0.6 }, E = held })).KeySays);
    }

    [Theory]
    [InlineData(28)]
    [InlineData(0)]
    public void WhileItCountsItSaysTheSecondsAndHowOneStays(int left)
    {
        foreach (var known in new[] { false, true })
        {
            var card = Card(Shown(new GuiState { Leaving = Here with { SecondsLeft = left } }, known));
            Assert.Equal(($"Logging out / {left} s", "A step, and you stay", "Esc", "stay"), (Said(card), card.Why, card.AsideKey, card.Aside));
            Assert.Equal(("", GuiDo.Stay, false), (card.Key, card.Does, card.Now));
        }
    }

    // In place of every other card and of the bag, with what the game says over it. A lock that counts is told of first.
    [Fact]
    public void ItStandsInPlaceOfEveryOtherCardButACountdown()
    {
        var all = new GuiState
        {
            Leaving = Here,
            BagOpen = true,
            Thing = CellThings.Pack,
            Silo = new(0, WorkWay.Fast, Silo.Ore),
            Town = new(OutpostPlace.Bank),
            Coming = new(ThingKind.Tool, 2) { Swaps = true },
            Word = new(WordKind.Woke, 1),
        };
        foreach (var leaving in new[] { Here, Here with { SecondsLeft = 12 } })
        {
            var items = Shown(all with { Leaving = leaving });
            Assert.StartsWith("Log", Card(items).Title, StringComparison.Ordinal);
            Assert.Equal("You woke in the outpost", Word(items).Title);
            Assert.DoesNotContain(items, i => i.Kind == GuiKind.Bag);
            Assert.InRange(GuiNow.Things(items), 1, GuiNow.ThingsAtMost);
        }

        var counts = all with { BagOpen = false, Countdown = new(DisturbanceKind.LockCountdown, 8), Silo = new(1, WorkWay.Fast, Silo.Ore) { Working = true, SecondsDone = 17 } };
        Assert.DoesNotContain(Shown(counts), i => i.Does == GuiDo.LogOut || i.Kind == GuiKind.Card);
        Assert.Equal((true, false), (GuiNow.Counts(counts), GuiNow.Counts(all)));
    }

    // One may not be taken out of the world unseen: a comrade's lock counts at the same silo, or stands still there, and both are told of.
    [Fact]
    public void WhatCountsForThePlayerIsNeverHiddenByALockThatCounts()
    {
        Carried tester = new(GearThings.TestTool, GearPlace.Tool);
        SiloHere silo = new(1, WorkWay.Fast, Silo.Ore) { SecondsDone = 17, BegunByOther = true };
        Countdown lockCounts = new(DisturbanceKind.LockCountdown, null) { Comrades = true };
        foreach (var (at, counts) in new[]
        {
            (silo with { Party = new(0b001, 0b010, true) }, lockCounts),
            (silo with { Party = new(0b001, 0, false) }, lockCounts),
            (silo with { BegunByOther = false, Working = true }, new(DisturbanceKind.LockCountdown, 8)),
            (silo with { StepsDone = 0, Party = new(0, 0b001, true) }, new(DisturbanceKind.CasingBinds, null) { Comrades = true }),
        })
        {
            foreach (var known in new[] { false, true })
            {
                var state = new GuiState { Leaving = Here with { SecondsLeft = 12 }, Silo = at, Countdown = counts, Carried = [tester] };
                var items = Shown(state, known);
                Assert.Equal([GuiKind.Card, GuiKind.Countdown], items.Take(2).Select(i => i.Kind));
                Assert.Equal(("Logging out / 12 s", "Esc", "stay"), (Said(items[0]), items[0].AsideKey, items[0].Aside));
                Assert.Equal(Shown(state with { Leaving = null }, known).First(i => i.Kind == GuiKind.Countdown).Title, items[1].Title);

                // Where more is true than there is room for, the way out is what stays; and 1 fires at nobody who is not shown.
                var crowded = Shown(state with { Word = new(WordKind.Hit, 26), Target = new(2, 72), InHand = [GuiWords.AimedShot(0)], Suit = new(20, BodyState.Damaged), AimedAt = new(50, null) }, known);
                Assert.Equal([GuiKind.Card, GuiKind.Countdown, GuiKind.Word], crowded.Where(i => i.Kind != GuiKind.Dots).Select(i => i.Kind));
                Assert.False(new NumberKeys().Look(true, false, false, true, crowded, 10_000).Fires);
            }
        }
    }

    // "or hold [E]: starts over" is true there also for one who is on the way out; but not by the hold that asked for it.
    [Fact]
    public void EDoesWhatTheLockSaysWhileItCountsForThePlayer()
    {
        SiloHere silo = new(1, WorkWay.Fast, Silo.Ore) { SecondsDone = 17, BegunByOther = true, Party = new(0b001, 0, false) };
        var state = new GuiState
        {
            Leaving = Here with { SecondsLeft = 12 },
            Silo = silo,
            Countdown = new(DisturbanceKind.LockCountdown, null) { Comrades = true },
            Carried = [new(GearThings.TestTool, GearPlace.Tool)],
        };
        var items = Shown(state);
        Assert.Contains("[E]", items[1].Aside, StringComparison.Ordinal);
        Assert.Equal(GuiDo.TakeOver, GuiNow.EDoes(items));
        var e = new EKey();
        var asks = new GuiState { Leaving = Here };
        Assert.Equal(GuiDo.LogOut, e.Look(true, Shown(asks), asks, 0));
        e.Look(true, items, state, 1_100);
        Assert.False(e.Works);
        e.Look(false, items, state, 1_200);
        e.Look(true, items, state, 1_300);
        Assert.True(e.Works);
    }

    // Two messages tell of a fall, and the one of the logout can come last.
    [Fact]
    public void OneWhoIsDownHasNoWayOut()
    {
        var down = AtTheSilo with { Leaving = Here, Suit = new(0, BodyState.Downed) };
        Assert.DoesNotContain(Shown(down), i => i.Kind == GuiKind.Card);
        var facts = new DistressFacts();
        facts.Take(new DistressNow((byte)DistressState.Down, 1_700, 1_800), 0);
        Assert.Equal("Call for help", Card(Shown(down with { Distress = facts })).Title);
    }

    // On Esc the work stops, and the key that was down for it begins it again only when it is pressed again.
    [Fact]
    public void TheCardEndsAHoldOfEForGood()
    {
        var e = new EKey();
        var work = GuiMatch.StateOf(AtTheSilo);
        GuiDo Look(bool down, GuiState state, long nowMs = 0) => e.Look(down, Shown(state), state, nowMs);
        Look(true, work);
        Assert.True(e.Works);
        Assert.Equal(GuiDo.None, Look(true, work with { Leaving = Here }, EKey.TapMs));
        Assert.Equal((false, EHeld.Over), (e.Works, e.Held));
        Look(true, work, EKey.TapMs);
        Assert.False(e.Works);
        Look(false, work);
        Look(true, work);
        Assert.True(e.Works);

        // A press on the card is no work, and one while it counts says that one stays.
        Look(false, work);
        Assert.Equal(GuiDo.LogOut, Look(true, work with { Leaving = Here }));
        Assert.False(e.Works);
        Assert.Equal(GuiDo.None, Look(true, work with { Leaving = Here with { SecondsLeft = 30 } }));
        Look(false, work with { Leaving = Here with { SecondsLeft = 29 } });
        Assert.Equal(GuiDo.Stay, Look(true, work with { Leaving = Here with { SecondsLeft = 28 } }));
        Assert.False(e.Works);
    }

    [Theory]
    [InlineData(AgainText.LoggedOut, "You have logged out", null)]
    [InlineData("the server closed the connection", "The connection is lost", "The game does not try again by itself. Press [F3] to read why.")]
    public void WithoutAConnectionThereIsAWayBack(string reason, string says, string? why)
    {
        var sees = AtTheSilo with { Leaving = Here, Word = new(WordKind.Lost), LostBecause = reason };
        var items = Shown(sees);
        Assert.Equal([GuiKind.Card, GuiKind.Word], items.Select(i => i.Kind));
        var card = Card(items);
        Assert.Equal(("E", "", "Come back", GuiDo.ComeBack, true), (card.Key, card.KeySays, Said(card), card.Does, card.Now));
        Assert.Equal((says, why), (Said(Word(items)), Word(items).Why));
        Assert.Equal(says, Said(Word(Shown(sees, true))));

        // The hold that logged out is let go of first, and a press comes back once.
        Assert.Equal("let go, then", Card(Shown(sees with { E = EHeld.Over })).KeySays);
        var e = new EKey();
        Assert.Equal(GuiDo.ComeBack, e.Look(true, items, GuiMatch.StateOf(sees), 0));
        Assert.Equal(GuiDo.None, e.Look(true, items, GuiMatch.StateOf(sees), 16));

        // Never by what is pressed in the other window.
        items = Shown(sees with { KeysElsewhere = true });
        Assert.DoesNotContain(items, i => i.Now);
        Assert.Contains(items, i => i.Title == GuiWords.KeysElsewhere);

        // Beside the old screen too, which has no line for the way back.
        Assert.Equal("Come back", Card(Shown(GuiMatch.WithoutOldLines(GuiMatch.StateOf(sees)))).Title);
    }

    // Two windows would take the body from each other.
    [Fact]
    public void OneWhoCameInInAnotherWindowHasNoWayBackInThisOne()
    {
        var sees = AtTheSilo with { Word = new(WordKind.Lost), LostBecause = AgainText.OlderWindow };
        foreach (var known in new[] { false, true })
        {
            var word = Assert.Single(Shown(sees, known));
            Assert.Equal((GuiKind.Word, "You have come in again in another window", null), (word.Kind, Said(word), word.Why));
        }
    }

    // A server that never answered is another matter, and says so as before.
    [Fact]
    public void WhereNoServerEverAnsweredThereIsNothingToComeBackTo() =>
        Assert.Equal("No server answers", Assert.Single(Shown(AtTheSilo with { Word = new(WordKind.Lost, GuiWords.NeverAnswered), LostBecause = "timeout" })).Title);

    [Fact]
    public void JustBackAtTheSiloTheSecondsStandInPlaceOfTheKey()
    {
        var back = new GuiLeaving(null, null, 0, 12);
        foreach (var carried in new Carried[][] { [], [new(GearThings.CuttingTorch, GearPlace.None)] })
        {
            var state = new GuiState { Silo = new(0, WorkWay.Fast, Silo.Ore) { Party = new(0, 0, false) }, Carried = carried, Leaving = back };
            var card = Card(Shown(state));
            Assert.Equal(("", "Break the casing / ready in 12 s", false), (card.Key, Said(card), card.Now));

            // It is not all done safely either, and a hold begins by itself when the time is over.
            Assert.DoesNotContain(GuiNow.Of(state, Learned.Nothing, true), i => i.Key == "K");
            Assert.Contains(GuiNow.Of(state with { Leaving = null }, Learned.Nothing, true), i => i.Key == "K");
            Assert.Equal(GuiDo.Work, card.Does);
            Assert.Equal("E", Card(Shown(state with { Leaving = null })).Key);
        }

        // Nor is a step that is left taken over, or the lock mended on the way home.
        var left = new GuiState { Silo = new(0, WorkWay.Fast, Silo.Ore) { BegunByOther = true, SecondsDone = 15, Party = new(0, 0, true) }, Countdown = new(DisturbanceKind.CasingBinds, null) { Comrades = true }, Carried = [new(GearThings.CuttingTorch, GearPlace.Tool)] };
        Assert.Contains("[E]", Assert.Single(Shown(left), i => i.Kind == GuiKind.Countdown).Aside, StringComparison.Ordinal);
        Assert.Empty(Assert.Single(Shown(left with { Leaving = back }), i => i.Kind == GuiKind.Countdown).Aside);
        var home = new GuiState { Silo = new(0, WorkWay.Safe, 0) { Job = JobKind.Repair, Lock = new(0, 100) }, Ore = 450, Goal = new(GoalIs.Deliver, GuiSide.Behind, 1_480) };
        Assert.Contains("[E]", Card(Shown(home)).Aside, StringComparison.Ordinal);
        Assert.Empty(Card(Shown(home with { Leaving = back })).Aside);
    }

    [Fact]
    public void JustBackTheShotSaysWhenItIsReady()
    {
        var sees = new ClientSees { WorldAtMs = null, E = EHeld.No, NowMs = 100_000, Others = [new(2, 2, 1_000, 0)], TargetId = 2, AimPercent = 72 };
        AbilityNow Shot(ClientSees by) => Assert.Single(GuiMatch.StateOf(by).InHand);
        Assert.Equal(0, Shot(sees).ReadyInSeconds);
        var back = sees with { Leaving = new(null, null, 0, 12) };
        Assert.Equal(12, Shot(back).ReadyInSeconds);
        Assert.Contains(Shown(back), i => i.Kind == GuiKind.Ability && i.Facts.Contains("ready in 12 s") && !i.Now);

        // The later of the two that it waits for.
        Assert.InRange(Shot(back with { ShotAtMs = 100_000, Leaving = new(null, null, 0, 1) }).ReadyInSeconds, 2, 100);
    }

    // As of one who is down, at arm's length too.
    [Fact]
    public void OverOneWhoLeavesItSaysSo()
    {
        foreach (var cm in new[] { 100, NamesOver.PlayerFromCm, 5_000 })
        {
            var sees = new ClientSees { WorldAtMs = null, E = EHeld.No, Others = [new(2, 2, cm, 0) { Leaves = true }] };
            Assert.Equal((true, "Player 2\nis leaving"), (NamesOver.Player(sees, 2), NamesOver.Of(sees, 2, 2)));
        }

        // Down is what a comrade can do something about, and it does not go before it stands.
        var facts = new DistressFacts();
        facts.Take(new DistressNow((byte)DistressState.Up), 0);
        var lies = new ClientSees { WorldAtMs = null, E = EHeld.No, Distress = facts, Others = [new(2, 2, 100, 0) { Leaves = true, LiesDown = true, Hands = HandsHold.Nothing }] };
        Assert.Equal("Player 2\nis down", NamesOver.Of(lies, 2, 2));
    }

    [Fact]
    public void BesideTheOldScreenStandWhatItHasNoLinesFor()
    {
        Assert.Equal("Log out", Card(Shown(GuiMatch.WithoutOldLines(new() { Leaving = Here }))).Title);
        Assert.Equal("You are back where you were", Word(Shown(GuiMatch.WithoutOldLines(new() { Word = new(WordKind.BackHere) }))).Title);
    }
}
