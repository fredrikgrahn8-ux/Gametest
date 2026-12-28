using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// What follows a fall where one practises, on the quiet screen: what hit, when one stands up, and that all are whole.
public class GuiTrialTests
{
    private const int Me = 2;
    private static readonly SuitNow Lies = new(0, BodyState.Downed);
    private static readonly SuitNow Stands = new(100, BodyState.Healthy);
    private static readonly SuitNow Hurt = new(20, BodyState.Damaged);
    private static readonly TrialNow Down = new((byte)TrialState.Down, 60, (byte)TrialHit.AimedShot, 1);
    private static readonly TrialNow Waits = new((byte)TrialState.Waits, 40);
    private static readonly TrialNow Whole = new((byte)TrialState.Whole, 0);

    private static TrialFacts After(params (TrialNow Now, long AtMs)[] told)
    {
        var facts = new TrialFacts();
        foreach (var (now, atMs) in told)
        {
            facts.Take(now, atMs);
        }

        return facts;
    }

    // A tool in the hand, a crate at the feet, and player 1 marked, who aims back and is heard: all that could be offered or told.
    private static ClientSees Sees(TrialFacts? facts, SuitNow suit) => new()
    {
        WorldAtMs = null,
        E = EHeld.No,
        PlayerId = Me,
        Suit = suit,
        Trial = facts,
        Ore = 100,
        Carried = [new(5, GearThings.TestTool, GearPlace.Tool), new(6, CellThings.Pack, GearPlace.None)],
        Things = [new(7, 50, 0, CrateRecipeWire.Of(CrateRecipe.First))],
        Others = [new(1, 1, 2_000, 0, Perception.Seen, 80)],
        TargetId = 1,
        AimPercent = 90,
        Pace = new(true, 0),
        Job = null,
    };

    private static IReadOnlyList<GuiItem> Shown(ClientSees sees, bool known = false, bool more = false)
    {
        var state = GuiMatch.StateOf(sees);
        return GuiNow.Of(state, known ? GuiNow.LearnedOf(state) : Learned.Nothing, more);
    }

    private static string Said(IEnumerable<GuiItem> items) => string.Join(" / ", Assert.Single(items, i => i.Kind == GuiKind.Word) is var word ? (string[])[word.Title, .. word.Facts] : []);

    private static string All(IEnumerable<GuiItem> items) => string.Join('\n', items.Select(i => $"{i.Kind} {i.Key} {i.Title} {string.Join(' ', i.Facts)} {i.Why} {i.Aside} {i.Action}"));

    [Fact]
    public void WhoLiesInATrialReadsWhatHitAndWhenItStandsUp()
    {
        var sees = Sees(After((Down, 0)), Lies);
        Assert.Equal("You are down / an aimed shot from Player 1 / you stand up in 6 s", Said(Shown(sees)));
        Assert.Equal("You are down / an aimed shot from Player 1 / you stand up in 3 s", Said(Shown(sees with { NowMs = 3_000 })));
        Assert.Equal("You are down / an aimed shot from Player 1 / you stand up soon", Said(Shown(sees with { NowMs = 6_000 })));

        // By somebody it was not aware of, and by what the server does not know.
        Assert.Equal("You are down / an aimed shot / you stand up in 6 s", Said(Shown(sees with { Trial = After((Down with { By = 0 }, 0)) })));
        Assert.Equal("You are down / you stand up in 6 s", Said(Shown(sees with { Trial = After((Down with { What = 0 }, 0)) })));
        Assert.Null(GuiWords.HitBy(TrialHit.Unknown, 1));

        // It is told in the turn that it falls in, and its condition may come after that.
        Assert.Equal("You are down / an aimed shot from Player 1 / you stand up in 6 s", Said(Shown(sees with { Suit = Hurt })));
    }

    // The owner's number for what is known is twelve words, and all of it is fifteen: what hit, who, and the seconds stay.
    [Fact]
    public void WhoHasReadItThreeTimesReadsTheSecondsAlone()
    {
        var sees = Sees(After((Down, 0)), Lies);
        Assert.Equal("You are down / an aimed shot from Player 1 / 6 s", Said(Shown(sees, known: true)));
        Assert.Equal("You are down / an aimed shot from Player 1 / soon", Said(Shown(sees with { NowMs = 6_000 }, known: true)));
        Assert.Equal("You are down / an aimed shot from Player 1 / you stand up in 6 s", Said(Shown(sees, known: true, more: true)));

        // Where there is room for the words they stay.
        Assert.Equal("You are down / an aimed shot / you stand up in 6 s", Said(Shown(sees with { Trial = After((Down with { By = 0 }, 0)) }, known: true)));

        // The seconds count within one showing: nobody learns it six times in one fall.
        var learned = new HashSet<string>();
        for (var ms = 0; ms <= 6_000; ms += 500)
        {
            learned.UnionWith(Shown(sees with { NowMs = ms }).Select(i => i.Learns).Where(l => l.Length > 0));
        }

        Assert.Single(learned);
    }

    [Fact]
    public void ItIsSaidBeforeThePassingWordOfTheHit()
    {
        foreach (var kind in new[] { WordKind.Hit, WordKind.WholeAgain, WordKind.Refused })
        {
            Assert.StartsWith("You are down / an aimed shot", Said(Shown(Sees(After((Down, 0)), Lies) with { Word = new(kind, 26) })), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void WhoLiesInATrialHasNothingToPress()
    {
        var sees = Sees(After((Down, 0)), Lies);

        // The same player on its feet: all of it is there.
        var stood = Shown(sees with { Trial = After((Whole, 0)), Suit = Stands });
        Assert.Equal([GuiKind.Card, GuiKind.Target, GuiKind.Notice], stood.Select(i => i.Kind).Where(k => k is GuiKind.Card or GuiKind.Target or GuiKind.Notice));

        foreach (var held in Enum.GetValues<EHeld>())
        {
            foreach (var bagOpen in new[] { false, true })
            {
                var items = Shown(sees with { E = held, BagOpen = bagOpen });
                Assert.Equal([GuiKind.Word], items.Select(i => i.Kind));
                Assert.DoesNotContain(items, i => i.Now || i.Key.Length > 0 || i.Does != GuiDo.None);
                Assert.Equal(GuiDo.None, GuiNow.EDoes(items));

                var state = GuiMatch.StateOf(sees with { E = held, BagOpen = bagOpen });
                Assert.Equal((false, null, null, null), (state.BagOpen, state.Target, state.AimedAt, state.Distress));
                Assert.Empty(state.InHand);
            }
        }
    }

    // A state that somebody else puts together has no card either: neither a thing nor the evening's sum.
    [Fact]
    public void NoCardIsOfferedBesideIt()
    {
        var lies = new GuiState { Trial = new(6, TrialHit.AimedShot, 1), Word = new(WordKind.Down), Thing = CellThings.Pack, Suit = Lies, PaceChanged = true, Walks = true };
        Assert.Equal([GuiKind.Word], GuiNow.Of(lies, Learned.Nothing, false).Select(i => i.Kind));
        Assert.Contains(GuiNow.Of(lies with { Trial = null, Word = null }, Learned.Nothing, false), i => i.Kind == GuiKind.Card);
    }

    // The shot that took it down is heard, as with the distress signal.
    [Fact]
    public void WhatItHearsIsStillTold() =>
        Assert.Equal([GuiKind.Word, GuiKind.Notice], Shown(Sees(After((Down, 0)), Lies) with { ShotHeard = new(0, 9_000, 250) }).Select(i => i.Kind));

    [Fact]
    public void ASilentServerIsSaidFirst()
    {
        var silent = Shown(Sees(After((Down, 0)), Lies) with { Word = new(WordKind.Silent, 5), Pace = null });
        Assert.Equal("The server is silent / 5 s", Said(silent));
        Assert.Equal("Another takes over, most often within 30 s.", Assert.Single(silent, i => i.Kind == GuiKind.Word).Why);
        Assert.DoesNotContain(silent, i => i.Kind == GuiKind.Card || i.Now);
    }

    // The old words were "Start the game again", and are "You stay down" since 26 December 2026: neither is true here.
    [Fact]
    public void NobodyInATrialIsToldToStartAgain()
    {
        (TrialNow Now, long AtMs)[] told = [(Whole, 0), (Down, 1_000), (Waits, 7_000), (Whole, 11_000), (Waits with { TurnsLeft = 100 }, 12_000)];
        for (var upTo = 1; upTo <= told.Length; upTo++)
        {
            for (long now = told[upTo - 1].AtMs; now < told[upTo - 1].AtMs + 12_000; now += 500)
            {
                foreach (var word in new Word?[] { null, new(WordKind.Hit, 26), new(WordKind.WholeAgain) })
                {
                    foreach (var (known, more) in new[] { (false, false), (true, false), (true, true) })
                    {
                        var says = All(Shown(Sees(After(told[..upTo]), Lies) with { NowMs = now, Word = word }, known, more));
                        Assert.DoesNotContain("tart the game again", says, StringComparison.Ordinal);
                        Assert.DoesNotContain("ou stay down", says, StringComparison.Ordinal);
                    }
                }
            }
        }
    }

    // How its body is may come before the word of the fall, and after the word that it is up.
    [Fact]
    public void WhicheverComesFirstNothingUntrueIsSaid()
    {
        Assert.Equal("You are down / you stand up soon", Said(Shown(Sees(After((Whole, 0)), Lies))));
        Assert.Equal("You are down / you stand up soon", Said(Shown(Sees(After((Down, 0), (Waits, 6_000), (Whole, 10_000)), Stands) with { Suit = Lies, Trial = UpAndDownAgain() })));

        // Told that it is up: not for a moment that it lies there, and no suit that is its old one.
        var up = Shown(Sees(After((Down, 0), (Waits, 6_000)), Lies) with { NowMs = 6_000 });
        Assert.DoesNotContain("down", All(up), StringComparison.Ordinal);
        Assert.DoesNotContain(up, i => i.Kind is GuiKind.Self or GuiKind.Word);

        static TrialFacts UpAndDownAgain()
        {
            var facts = After((Down, 0), (Waits, 6_000));
            Assert.False(facts.Lies(bodyIsDown: true));
            Assert.False(facts.Lies(bodyIsDown: false));
            return facts;
        }
    }

    [Fact]
    public void WholeAgainIsAPassingWord()
    {
        var stands = WordNow.StandsForMs(WordKind.WholeAgain);
        Assert.InRange(stands, 1, 10_000);

        // The one that fell, and the other, who was hurt and waited: whatever the suit says by then.
        foreach (var before in new (TrialNow, long)[][] { [(Down, 0), (Waits, 6_000)], [(Waits with { TurnsLeft = 100 }, 0)] })
        {
            var (game, facts) = (new GameSays(), After());
            foreach (var (now, atMs) in before)
            {
                game.Take(now, facts, atMs);
            }

            Assert.Null(game.Now(9_999));
            game.Take(Whole, facts, 10_000);
            foreach (var suit in new[] { Hurt, Stands })
            {
                Assert.Equal("Whole again", Said(Shown(Sees(facts, suit) with { NowMs = 10_000, Word = game.Now(10_000) })));
            }

            // Told so again it is no news.
            game.Take(Whole, facts, 12_000);
            Assert.Equal(new Word(WordKind.WholeAgain), game.Now(9_999 + stands));
            Assert.Null(game.Now(10_000 + stands));
        }

        // Nor is it to one who comes into the world.
        var enters = new GameSays();
        enters.Take(Whole, After(), 0);
        Assert.Null(enters.Now(0));
    }

    // A fall within that word takes it back, on both screens: it stands longer than one lies there.
    [Theory]
    [InlineData(TrialState.Down)]
    [InlineData(TrialState.Waits)]
    public void ANewFallTakesTheWordBack(TrialState then)
    {
        var (game, facts) = (new GameSays(), After((Down, 0), (Waits, 6_000)));
        game.Take(Whole, facts, 10_000);
        game.Take(new TrialNow((byte)then, 60), facts, 10_500);
        Assert.Null(game.Now(10_500));

        // Another word that passes is let be.
        game.Say(new(WordKind.Hit, 26), 10_600);
        game.Take(new TrialNow((byte)TrialState.Waits, 40), facts, 10_700);
        Assert.Equal(WordKind.Hit, game.Now(10_700)?.Kind);
    }

    // A hit a moment before is mended by it, and one after it is not.
    [Fact]
    public void WholeAgainTakesThePlaceOfTheHitItMends()
    {
        var (game, facts) = (new GameSays(), After((Waits, 6_000)));
        game.Say(new(WordKind.Hit, 26), 9_500);
        game.Take(Whole, facts, 10_000);
        Assert.Equal(WordKind.WholeAgain, game.Now(10_000)?.Kind);
        game.Say(new(WordKind.Hit, 26), 10_100);
        Assert.Equal(WordKind.Hit, game.Now(10_100)?.Kind);

        // What a key was pressed for is answered meanwhile, as beside the waking.
        (game, facts) = (new GameSays(), After((Waits, 6_000)));
        game.Take(Whole, facts, 10_000);
        game.Say(new(WordKind.Refused, (int)ThingRefusal.OutOfReach), 10_100);
        Assert.Equal(WordKind.Refused, game.Now(10_100)?.Kind);
        Assert.InRange(WordKind.WholeAgain, WordKind.Woke, WordKind.Down);
    }

    [Fact]
    public void WithoutATrialTheOldWordsStand()
    {
        foreach (var facts in new[] { null, new TrialFacts() })
        {
            var items = Shown(Sees(facts, Lies));
            Assert.Equal("You are down", Said(items));
            Assert.Equal("You cannot move or work. You stay down.", Assert.Single(items, i => i.Kind == GuiKind.Word).Why);
            Assert.Equal("You are down / you stay down", Said(Shown(Sees(facts, Lies), known: true)));
            Assert.Null(GuiMatch.StateOf(Sees(facts, Lies)).Trial);
        }
    }

    // The distress signal's own word goes before, though no world has both.
    [Fact]
    public void TheDistressSignalHasItsOwnWords()
    {
        var distress = new DistressFacts();
        distress.Take(new DistressNow((byte)DistressState.Down, 1_700, 1_800), 0);
        var state = GuiMatch.StateOf(Sees(null, Lies) with { Distress = distress });
        Assert.Equal((170, null), (state.Distress?.SecondsLeft, state.Trial));
    }

    // The old screen has no lines for it: these stand beside it.
    [Fact]
    public void TheOldScreenHasTheseWordsBesideIt()
    {
        var beside = GuiMatch.WithoutOldLines(GuiMatch.StateOf(Sees(After((Down, 0)), Lies)));
        Assert.Equal("You are down / an aimed shot from Player 1 / you stand up in 6 s", Said(GuiNow.Of(beside, Learned.Nothing, false)));
        Assert.Equal(WordKind.WholeAgain, GuiMatch.WithoutOldLines(new() { Word = new(WordKind.WholeAgain) }).Word?.Kind);
    }
}
