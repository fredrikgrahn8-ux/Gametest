using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests.Gui;

// The call for help and the backpacks on the quiet screen: what the server told of them, as cards, words and a way.
public class GuiDistressTests
{
    private const int Me = 1;
    private static readonly SuitNow Lies = new(0, BodyState.Downed);
    private static readonly SuitNow Stands = new(100, BodyState.Healthy);
    private static readonly DistressNow Down = new((byte)DistressState.Down, 1_700, 1_800);
    private static readonly DistressNow Up = new((byte)DistressState.Up);
    private static readonly int MyPack = Backpacks.IdOf(Me, 1);
    private static readonly int TheirPack = Backpacks.IdOf(2, 1);
    private static readonly LockerThing[] Mine = [.. Locker.StockOf(Me).Select(t => new LockerThing(t.Id, t.Recipe))];

    // Sixteen crates of 96 g: every square of a bag is taken.
    private static readonly Carried[] Sixteen = [.. Enumerable.Repeat(new Carried(new CrateRecipe(100, 100, 100, 6, 300, 1), GearPlace.None), 16)];

    private static DistressFacts After(params IMessage[] messages)
    {
        var facts = new DistressFacts();
        foreach (var message in messages)
        {
            facts.Take(message, 0);
        }

        return facts;
    }

    private static ClientSees Sees(DistressFacts? facts, SuitNow suit) => new()
    {
        WorldAtMs = null, E = EHeld.No, PlayerId = Me, HasOutpost = true, HasSilo = true, XCm = Silo.XCm - 900, ZCm = Silo.ZCm, Suit = suit, Distress = facts,
    };

    private static IReadOnlyList<GuiItem> Shown(ClientSees sees, bool known = false)
    {
        var state = GuiMatch.StateOf(sees);
        return GuiNow.Of(state, known ? GuiNow.LearnedOf(state) : Learned.Nothing, false);
    }

    private static GuiItem Word(IEnumerable<GuiItem> items) => Assert.Single(items, i => i.Kind == GuiKind.Word);

    private static GuiItem Card(IEnumerable<GuiItem> items) => Assert.Single(items, i => i.Kind == GuiKind.Card);

    private static string Said(GuiItem item) => string.Join(" / ", (string[])[item.Title, .. item.Facts]);

    // Where nobody can call for help there is no way out: one who starts the game again is still down.
    [Fact]
    public void WithoutTheSignalOneWhoIsDownIsToldThatOneStaysDown()
    {
        foreach (var facts in new[] { null, new DistressFacts() })
        {
            var items = Shown(Sees(facts, Lies));
            Assert.Equal("You cannot move or work. You stay down.", Word(items).Why);
            Assert.Equal("You are down / you stay down", Said(Word(Shown(Sees(facts, Lies), true))));
            Assert.DoesNotContain(items, i => i.Kind == GuiKind.Card || i.Now);
        }
    }

    [Fact]
    public void WithItOneCallsForHelpAndIsToldWhenOneWakes()
    {
        var sees = Sees(After(Down), Lies) with { Ore = 500 };
        var items = Shown(sees);
        Assert.Equal("You are down / you wake in the outpost in 170 s", Said(Word(items)));
        Assert.Equal("Your backpack stays here, with your tools and ore.", Word(items).Why);
        var card = Card(items);
        Assert.Equal(("E", "hold", "Call for help / then you wake in 20 s", GuiDo.Call, true), (card.Key, card.KeySays, Said(card), card.Does, card.Now));
        Assert.All(items, i => Assert.DoesNotContain("again", Said(i) + i.Why, StringComparison.Ordinal));

        // Once known it still says what one loses, and one with nothing to lose is not told of a backpack.
        Assert.Equal("You are down / you wake in 170 s / your backpack stays here", Said(Word(Shown(sees, true))));
        Assert.DoesNotContain("backpack", Said(Word(Shown(sees with { Ore = 0 }, true))), StringComparison.Ordinal);
        Assert.Null(Word(Shown(sees with { Ore = 0 })).Why);

        // It says once that one is down, and the suit has nothing to add.
        Assert.DoesNotContain(Shown(sees), i => i.Kind == GuiKind.Self);
        Assert.Contains(Shown(sees with { Distress = null }), i => i is { Kind: GuiKind.Self, Title: "Suit 0 %" });

        // Less than the help would take: a call brings nothing.
        Assert.DoesNotContain(Shown(sees with { NowMs = 155_000 }), i => i.Kind == GuiKind.Card);
        Assert.Equal("You are down / you wake soon", Said(Word(Shown(sees with { NowMs = 175_000 }))));
    }

    [Fact]
    public void WhileItIsHeldTheSecondsAndTheLineCount()
    {
        var facts = After(Down);
        facts.Key(false, 0);
        facts.Key(true, 100);
        Assert.Null(facts.Key(true, 1_300));
        var card = Card(Shown(Sees(facts, Lies) with { NowMs = 1_300, E = EHeld.Over }));
        Assert.Equal(("E", "hold", "Calling for help / keep holding, 1 s", true), (card.Key, card.KeySays, Said(card), card.Now));
        Assert.InRange(card.Progress!.Value, 0.59f, 0.61f);

        // One's own body lies under it, and no other card has it so.
        Assert.True(card.OverOneWhoLies);
        Assert.False(Card(Shown(AtTheBackpack(MyPack, Me, 450))).OverOneWhoLies);

        // Sent, and not answered yet: the key has done what it can.
        Assert.NotNull(facts.Key(true, 2_100));
        card = Card(Shown(Sees(facts, Lies) with { NowMs = 2_200, E = EHeld.Over }));
        Assert.Equal(("", "Calling for help", GuiDo.None, false), (card.Key, Said(card), card.Does, card.Now));

        // Lost with its server while the key is still down: it takes a new hold, also when another server says that one is down.
        facts.Take(Down with { TurnsLeft = 1_660 }, 4_000);
        var lost = Sees(facts, Lies) with { NowMs = 5_000 };
        card = Card(Shown(lost with { E = EHeld.Over }));
        Assert.Equal(("E", "let go, then hold", "Call again / the call was lost"), (card.Key, card.KeySays, Said(card)));
        card = Card(Shown(lost, true));
        Assert.Equal(("E", "hold", "Call again / the call was lost", true), (card.Key, card.KeySays, Said(card), card.Now));
        facts.Key(false, 5_100);
        facts.Key(true, 5_200);
        Assert.Equal("Calling for help", Card(Shown(lost with { NowMs = 5_300, E = EHeld.Over })).Title);
        facts.Take(new DistressNow((byte)DistressState.Called, 200, 200), 7_400);
        Assert.Equal("Help is on its way", Word(Shown(lost with { NowMs = 7_500 })).Title);

        // Answered, and lost all the same: help was on its way, and now it is not.
        facts.Take(Down with { TurnsLeft = 1_600 }, 9_000);
        var items = Shown(lost with { NowMs = 9_000 });
        Assert.Equal(("You are down", "Call again / the call was lost"), (Word(items).Title, Said(Card(items))));
    }

    [Fact]
    public void AKeyHeldFromBeforeTheFallIsAskedToBeLetGo()
    {
        var facts = After(Up);
        facts.Key(true, 0);
        facts.Take(Down, 500);
        facts.Key(true, 900);
        foreach (var held in new[] { EHeld.Waits, EHeld.Over })
        {
            Assert.Equal("let go, then hold", Card(Shown(Sees(facts, Lies) with { NowMs = 900, E = held })).KeySays);
        }
    }

    [Fact]
    public void AnsweredHelpIsOnItsWayAndNothingIsToBeDone()
    {
        var sees = Sees(After(Down, new DistressNow((byte)DistressState.Called, 200, 200)), Lies) with { NowMs = 6_100, Ore = 500, BagOpen = true };
        var items = Shown(sees);
        Assert.Equal("Help is on its way / you wake in the outpost in 14 s", Said(Word(items)));
        Assert.DoesNotContain(items, i => i.Kind is GuiKind.Card or GuiKind.Bag || i.Now);
        Assert.Equal("Help is on its way / you wake soon", Said(Word(Shown(sees with { NowMs = 30_000 }))));
    }

    // A silent server hears no call; and a word that passes does not hide that one is down.
    [Fact]
    public void OnlyWhatLastsComesBeforeThatOneIsDown()
    {
        var sees = Sees(After(Down), Lies);
        Assert.Equal("You are down", Word(Shown(sees with { Word = new(WordKind.Hit, 26) })).Title);
        var silent = Shown(sees with { Word = new(WordKind.Silent, 5) });
        Assert.Equal("The server is silent", Word(silent).Title);
        Assert.DoesNotContain(silent, i => i.Kind == GuiKind.Card);

        // The backpack stays where one fell, and one who lies there stays without being asked to.
        foreach (var lies in new[] { sees, sees with { Distress = null }, sees with { Suit = Stands } })
        {
            var hears = lies with { Word = new(WordKind.Silent, 5) };
            Assert.Equal("Another takes over, most often within 30 s.", Word(Shown(hears)).Why);
            Assert.Equal("The server is silent / 5 s / another takes over", Said(Word(Shown(hears, true))));
        }

        Assert.Contains("You keep what you carry.", Word(Shown(Sees(After(Up), Stands) with { Word = new(WordKind.Silent, 5) })).Why, StringComparison.Ordinal);
    }

    // "Get more than 100 m away" is no advice to one who lies there, nor to one who woke 800 m from whoever aimed.
    [Fact]
    public void NobodyIsWarnedOfAnAimThatCannotHurt()
    {
        var near = Sees(After(Down), Stands) with { Distress = After(Up), Others = [new(2, 2, Silo.XCm, Silo.ZCm, AimPercent: 100)] };
        Assert.Contains(Shown(near), i => i.Title == "Someone aims at you");
        Assert.DoesNotContain(Shown(near with { Distress = After(Down), Suit = Lies }), i => i.Title == "Someone aims at you");
        Assert.DoesNotContain(Shown(near with { XCm = Silo.XCm - 10_100 }), i => i.Title == "Someone aims at you");
        Assert.Contains(Shown(near with { Distress = null, Suit = Lies }), i => i.Title == "Someone aims at you");
    }

    // The condition and the signal come in messages of their own, and a turn can lie between them.
    [Fact]
    public void BetweenTheTwoMessagesNothingUntrueIsSaid()
    {
        Assert.Equal(WordKind.Down, GuiMatch.StateOf(Sees(After(Down), Stands)).Word?.Kind);
        var waking = GuiMatch.StateOf(Sees(After(Down, Up), Lies) with { Word = new(WordKind.Woke) });
        Assert.Equal((WordKind.Woke, null, null), (waking.Word?.Kind, waking.Distress, waking.Silo));
    }

    // That one is up, the new condition and the new place: three messages in any order, some turns apart. What one lay there with
    // stands until the waking is said, and never beside it.
    [Fact]
    public void FromLyingThereToAwakeThereIsOneChange()
    {
        var called = new DistressNow((byte)DistressState.Called, 0, 200);
        foreach (var (lay, title) in new[] { (Down with { TurnsLeft = 0 }, "You are down"), (called, "Help is on its way") })
        {
            foreach (var (upAt, bodyAt, placeAt) in new[] { (1_000, 1_290, 1_160), (1_000, 1_000, 1_150), (1_200, 1_000, 1_350), (1_000, 1_100, 1_400), (1_000, 3_000, 2_800) })
            {
                var (game, facts) = (new GameSays(), new DistressFacts());
                game.Take(lay, facts, 0);
                List<string> read = [];
                for (long now = 900; now < 4_000; now += 10)
                {
                    if (now == upAt)
                    {
                        game.Take(Up, facts, now);
                    }

                    var (bodyIsDown, isThere) = (now < bodyAt, now >= placeAt);
                    game.Look(isThere ? InTown : InTown with { XCm = Silo.XCm, ZCm = Silo.ZCm }, now);
                    var items = Shown(Sees(facts, bodyIsDown ? Lies : Stands) with { NowMs = now, Word = game.Now(now), WakesFrom = game.WakesFrom(bodyIsDown, now) });
                    var top = Word(items).Title;
                    Assert.DoesNotContain(items, i => i.Facts.Contains("you are down"));
                    Assert.True(top != title || !items.Any(i => i.Kind == GuiKind.Card || i.Title.StartsWith("An order", StringComparison.Ordinal)));
                    if (read.Count == 0 || read[^1] != top)
                    {
                        read.Add(top);
                    }
                }

                Assert.Equal([title, "You woke in the outpost"], read);
            }
        }
    }

    // Its server fell before it had saved the fall: up where it fell, it can go on, and is not held for down until the place is given up.
    [Fact]
    public void WhoIsUpWhereItFellIsSoonToldNoMoreThatItLies()
    {
        var (game, facts) = (new GameSays(), After(Down));
        Assert.Null(game.WakesFrom(true, 0));
        game.Take(Up, facts, 1_000);
        Assert.Equal((DistressState.Down, DistressState.Down), (game.WakesFrom(false, 1_000 + GameSays.PlaceIsNearMs - 1), game.WakesFrom(true, 2_900)));
        Assert.Null(game.WakesFrom(false, 1_000 + GameSays.PlaceIsNearMs));
        game.Look(InTown with { XCm = Silo.XCm, ZCm = Silo.ZCm }, 1_000);
        game.Look(InTown with { XCm = Silo.XCm, ZCm = Silo.ZCm }, 1_000 + Waking.PlaceWithinMs);
        Assert.Null(game.WakesFrom(true, 1_000 + Waking.PlaceWithinMs));
    }

    [Fact]
    public void WakingIsSaidOnceTheGroundIsThere()
    {
        var (game, facts) = (new GameSays(), After(Down));
        var plays = InTown;
        game.Take(new DistressNow((byte)DistressState.Up, 0, 0, MyPack, 0, 0), facts, 1_000);
        game.Look(plays with { GroundReady = false }, 1_000);
        Assert.Equal(WordKind.MakingGround, game.Now(1_000)?.Kind);
        game.Look(plays, 9_500);
        Assert.Equal(new Word(WordKind.Woke, 1), game.Now(17_000));
        Assert.Null(game.Now(18_000));
        Assert.Equal("You woke in the outpost / your backpack lies where you fell", Said(Word(GuiNow.Of(new() { Word = new(WordKind.Woke, 1) }, Learned.Nothing, false))));
        Assert.Equal("You woke in the outpost", Said(Word(GuiNow.Of(new() { Word = new(WordKind.Woke) }, Learned.Nothing, false))));

        // Whoever comes into the world standing has not woken.
        game = new GameSays();
        game.Take(Up, new DistressFacts(), 1_000);
        game.Look(plays, 1_000);
        Assert.Null(game.Now(1_000));
    }

    // The place comes a moment after the word that one is up: the body glides there, and then the ground is made.
    [Fact]
    public void ItIsAWakingOnlyInTheOutpost()
    {
        foreach (var (late, says) in new[] { (Waking.PlaceWithinMs - 1, (WordKind?)WordKind.Woke), (Waking.PlaceWithinMs, null) })
        {
            var (game, facts) = (new GameSays(), After(Down));
            game.Take(Up, facts, 1_000);
            game.Look(InTown with { XCm = Silo.XCm, ZCm = Silo.ZCm }, 1_000);
            game.Look(InTown with { XCm = Silo.XCm, ZCm = Silo.ZCm }, 1_000 + late);
            Assert.Null(game.Now(1_000 + late));
            game.Look(InTown, 1_010 + late);
            Assert.Equal(says, game.Now(1_010 + late)?.Kind);
        }

        // Down again before the place was known: nothing of it is said afterwards.
        var (falls, told) = (new GameSays(), After(Down));
        falls.Take(Up, told, 0);
        falls.Take(Down, told, 100);
        falls.Look(InTown, 200);
        Assert.Null(falls.Now(200));
    }

    // The next server loads a save from before the fall: the player stands up where it was, with all it had.
    [Fact]
    public void WhoIsUpAgainWhereItFellIsNotToldThatItWoke()
    {
        var world = new DistressWorld();
        world.Join(1, DistressWorld.AtSilo, 500, [1, 2]);
        world.Join(2, DistressWorld.AtSilo with { XCm = DistressWorld.AtSilo.XCm - 600 });
        world.ShootDown(1, 2);
        var client = new Follows(world, 1);
        client.Run(1);
        Assert.True(client.Facts.IsDown);
        world.Fall(world.ServerOf(1));
        client.Run(60);
        Assert.Equal((false, DistressWorld.AtSilo.XCm), (client.Facts.IsDown, world.ClientPlace(1).XCm));
        Assert.DoesNotContain(WordKind.Woke, client.Said);

        // And the next fall is one like any other.
        world.ShootDown(1, 2);
        world.RunUntil(() => world.IsAwake(1) || client.Runs());
        client.Run(3);
        Assert.Contains(WordKind.Woke, client.Said);
        Assert.Equal(1, client.Game.Now(world.Turn * 100L)?.Number);
    }

    // The town is wide, and one who fell at its edge runs in before it is known that nobody carried it there.
    [Fact]
    public void WhoFellAtTheTownsEdgeAndRunsInHasNotWoken()
    {
        for (var metres = 2; metres <= 10; metres += 4)
        {
            var world = new DistressWorld();
            var at = new State(Outpost.XCm + Outpost.RadiusCm + (metres * 100), Outpost.ZCm, 0);
            world.Join(1, at);
            world.Join(2, at with { XCm = at.XCm + 600 });
            world.ShootDown(1, 2);
            var client = new Follows(world, 1);
            client.Run(1);
            Assert.True(client.Facts.IsDown);
            world.Fall(world.ServerOf(1));
            var isIn = false;
            for (var i = 0; i < 60; i++)
            {
                if (world.Has(1) && !client.Facts.IsDown)
                {
                    var stands = world.ClientPlace(1);
                    isIn |= Outpost.ZoneAt(stands.XCm, stands.ZCm) == Zone.Town;
                    world.Walk(1, stands with { XCm = Math.Max(Outpost.XCm + 5_000, stands.XCm - 50) });
                }

                client.Run(1);
            }

            Assert.True(isIn);
            Assert.DoesNotContain(WordKind.Woke, client.Said);
        }

        // Wherever a player wakes is near enough.
        foreach (var player in Enumerable.Range(1, 12))
        {
            var waking = new Waking();
            waking.Up();
            var (xCm, zCm) = DistressSignal.WakesAt(player);
            Assert.Equal(UpIs.Woken, waking.Look(xCm, zCm, true, 0));
        }
    }

    [Fact]
    public void OnlyWhatWasLeftNowLiesWhereOneFell()
    {
        static DistressNow With(DistressState state, int pack) => new((byte)state, 0, 0, pack, 100, 100);
        foreach (var (before, after, says) in new[] { (0, 0, 0), (0, MyPack, 1), (MyPack, MyPack, 0), (MyPack, Backpacks.IdOf(Me, 2), 1) })
        {
            var (game, facts) = (new GameSays(), After(With(DistressState.Down, before)));
            game.Take(With(DistressState.Up, after), facts, 0);
            game.Look(InTown, 0);
            Assert.Equal(new Word(WordKind.Woke, says), game.Now(0));
        }
    }

    [Fact]
    public void WhoseBackpackIsEmptiedByAnotherReadsIt()
    {
        static DistressNow With(int pack) => new((byte)DistressState.Up, 0, 0, pack, 100, 100);
        var second = Backpacks.IdOf(Me, 2);
        Word? Now(params IMessage[] messages)
        {
            var (game, facts) = (new GameSays(), new DistressFacts());
            foreach (var message in messages)
            {
                game.Take(message, facts, 0);
            }

            game.Look(InTown, 0);
            return game.Now(0);
        }

        Assert.Equal("Somebody has emptied the backpack you left", Said(Word(GuiNow.Of(new() { Word = Now(With(MyPack), Up) }, Learned.Nothing, false))));
        Assert.Equal(WordKind.BackpackGone, Now(With(second), With(MyPack))?.Kind);
        Assert.Null(Now(With(MyPack), With(MyPack) with { XCm = 200 }));
        Assert.Null(Now(Up, With(MyPack)));

        // One's own hands did it, also when the answer never came: it lay in reach.
        var mine = new BackpackNear(MyPack, Me, 450, []);
        Assert.Null(Now(With(MyPack), mine, Up));
        Assert.Equal(WordKind.Emptied, Now(With(MyPack), mine, new BackpackNear(0, 0, 0, []), Up, new Emptied((byte)EmptiedWhat.Took, 450, 0))?.Kind);

        // Nor does one who falls lose the old one by falling.
        Assert.Null(Now(With(MyPack), With(second) with { State = (byte)DistressState.Down }));
    }

    // The ledger has booked it and the server falls before it has said so: the next one says first that nothing is in reach.
    [Fact]
    public void WhoHasEmptiedItIsNotToldThatSomebodyDid()
    {
        Assert.All(Enumerable.Range(0, 9), turns => Assert.DoesNotContain(WordKind.BackpackGone, SaidWhenItIsEmptied(turns, false)));
        Assert.Contains(WordKind.BackpackGone, SaidWhenItIsEmptied(null, true));
    }

    // The player stands at the own backpack and presses, or one who is far away has another empty it.
    private static HashSet<WordKind> SaidWhenItIsEmptied(int? turnsToTheFall, bool other)
    {
        var world = new DistressWorld();
        world.Join(1, DistressWorld.AtSilo, 300, []);
        world.Join(2, DistressWorld.AtSilo with { XCm = DistressWorld.AtSilo.XCm - 100 });
        world.ShootDown(1, 2);
        world.RunUntil(() => world.IsAwake(1));
        world.Run(30);
        if (!other)
        {
            var left = world.Close(1);
            world.Run(5);
            world.Open(1, left with { Place = DistressWorld.AtSilo });
        }

        var client = new Follows(world, 1);
        client.Run(100);
        world.Way = () => 2;
        client.Run(5);
        var pack = Backpacks.IdOf(1, 1);
        Assert.Equal((pack, !other), (client.Facts.OwnId, client.Facts.Near?.Backpack == pack));
        if (!other)
        {
            client.Game.Asks(pack);
        }

        world.Empty(other ? 2 : 1, pack);
        if (turnsToTheFall is { } turns)
        {
            client.Run(turns);
            world.Fall(world.ServerOf(1));
        }

        client.Run(120);
        return client.Said;
    }

    // What is news for eight seconds does not swallow the answer to a key that is pressed meanwhile.
    [Fact]
    public void AKeyIsAnsweredWhileTheWakingIsNews()
    {
        static Word Deal(ToldWhat what) => new(WordKind.Deal) { Told = new((byte)what) };
        foreach (var news in new[] { WordKind.Woke, WordKind.Emptied, WordKind.BackpackGone })
        {
            foreach (var (word, heard) in new[]
            {
                (new Word(WordKind.Refused, 1), true), (new(WordKind.BagAtWork), true), (new(WordKind.NotByItself, 1), true), (Deal(ToldWhat.NoOre), true),
                (Deal(ToldWhat.DeliveredForYou), false), (Deal(ToldWhat.OrderIsBack), false), (new(WordKind.Hit, 5), true),
            })
            {
                var game = new GameSays();
                game.Say(new(news), 0);
                game.Say(word, 100);
                Assert.Equal(heard ? word.Kind : news, game.Now(200)?.Kind);
            }
        }

        var hit = new GameSays();
        hit.Say(new(WordKind.Hit, 5), 0);
        hit.Say(new(WordKind.Refused, 1), 100);
        Assert.Equal(WordKind.Hit, hit.Now(200)?.Kind);
    }

    // It cannot put a hill between, let go or stop a countdown.
    [Fact]
    public void WhoLiesThereIsAdvisedOfNothing()
    {
        var sees = Sees(After(Up), Stands) with
        {
            Buoys = [new(BuoyLine.WithWorld[0].Id, (byte)Channels.Sound)],
            XCm = BuoyLine.WithWorld[0].XCm + 1_000,
            ZCm = BuoyLine.WithWorld[0].ZCm,
            Job = new(1, 0, false, 0, Step: 1, DoneSteps: 1) { Alarm = true },
            Carried = [new(Mine[0].Id, GearThings.TestTool, GearPlace.Tool)],
            Others = [new(2, 2, BuoyLine.WithWorld[0].XCm, BuoyLine.WithWorld[0].ZCm)],
            TargetId = 2,
            ShotHeard = new((byte)LoudKind.Shot, 0, 500),
        };
        Assert.Contains(Shown(sees), i => i.Kind == GuiKind.Notice && i.Why is not null);
        Assert.Contains(Shown(sees), i => i.Kind is GuiKind.Dots or GuiKind.Ability);
        var lies = Shown(sees with { Distress = After(Down), Suit = Lies });
        Assert.DoesNotContain(lies, i => i.Kind is GuiKind.Dots or GuiKind.Ability or GuiKind.Target || (i.Kind == GuiKind.Notice && i.Why is not null));
        Assert.Contains(lies, i => i.Title == "You hear a shot");

        // Nor by the alarm of the silo where it fell, which says what can be done about it.
        Assert.DoesNotContain(Shown(sees with { Distress = After(Down), Suit = Lies, ShotHeard = null }), i => i.Kind == GuiKind.Notice);

        // Without the signal it stands as it did.
        Assert.Contains(Shown(sees with { Distress = null, Suit = Lies }), i => i.Kind is GuiKind.Dots or GuiKind.Ability);
    }

    [Fact]
    public void WhoFallsHasTheBagClosedAndCannotOpenItUnseen()
    {
        Assert.Equal((false, null), GuiKeys.Bag(pressed: false, open: true, works: false, lies: true));
        Assert.Equal((false, null), GuiKeys.Bag(pressed: true, open: false, works: false, lies: true));
    }

    // At arm's length too, and never farther off than the name.
    [Fact]
    public void OverOneWhoLiesThereStandsHowItIs()
    {
        var sees = Sees(After(Up), Stands);
        OtherSeen At(int cm, HandsHold hands) => new(2, 2, sees.XCm + cm, sees.ZCm) { LiesDown = true, Hands = hands };
        foreach (var cm in new[] { 100, NamesOver.PlayerFromCm, 5_000 })
        {
            foreach (var (hands, says) in new[] { (HandsHold.Nothing, "Player 2\nis down"), (HandsHold.Signal, "Player 2\nis down, and has called for help") })
            {
                var seen = sees with { Others = [At(cm, hands)] };
                Assert.Equal((true, says), (NamesOver.Player(seen, 2), NamesOver.Of(seen, 2, 2)));
            }
        }

        Assert.Equal("another player\nis down", NamesOver.Of(sees with { Others = [At(100, HandsHold.Nothing)] }, 2, 0));

        // Not of one who stands or is only heard, and nothing new in a world without the signal.
        foreach (var seen in new[]
        {
            sees with { Others = [At(100, HandsHold.Nothing) with { LiesDown = false }] },
            sees with { Others = [At(100, HandsHold.NotTold)] },
            sees with { Others = [At(100, HandsHold.Nothing)], Distress = new() },
            sees with { Others = [At(100, HandsHold.Nothing)], Distress = null },
        })
        {
            Assert.Equal((false, "Player 2"), (NamesOver.Player(seen, 2), NamesOver.Of(seen, 2, 2)));
        }

        Assert.Equal("Player 3", NamesOver.Of(sees, 3, 3));
    }

    [Theory]
    [InlineData(EmptiedWhat.Took, 450, 2, 0, 0, EmptiedStays.None, "You took 450 ore and 2 things / nothing is left")]
    [InlineData(EmptiedWhat.Took, 0, 1, 0, 0, EmptiedStays.None, "You took 1 thing / nothing is left")]
    [InlineData(EmptiedWhat.Took, 250, 0, 200, 2, EmptiedStays.Room, "You took 250 ore / 200 ore, 2 things left / The rest is too heavy.")]
    [InlineData(EmptiedWhat.Took, 450, 0, 0, 2, EmptiedStays.Along, "You took 450 ore / 2 things left / Only two things go with you.")]
    [InlineData(EmptiedWhat.Took, 250, 1, 200, 1, EmptiedStays.Room | EmptiedStays.Along, "You took 250 ore and 1 thing / 200 ore, 1 thing left / It is too heavy, and only two things go with you.")]
    [InlineData(EmptiedWhat.Took, 25, 0, 0, 1, EmptiedStays.None, "You took 25 ore / 1 thing left")]
    [InlineData(EmptiedWhat.EnoughAlong, 0, 0, 0, 1, EmptiedStays.Along, "Only two things go with you / 1 thing stays here")]
    [InlineData(EmptiedWhat.EnoughAlong, 0, 0, 0, 2, EmptiedStays.Along, "Only two things go with you / 2 things stay here")]
    [InlineData(EmptiedWhat.NoRoom, 0, 0, 250, 0, EmptiedStays.Room, "Too heavy for the backpack / 250 ore stays here")]
    [InlineData(EmptiedWhat.NoRoom, 0, 0, 250, 2, EmptiedStays.Room | EmptiedStays.Along, "Too heavy for the backpack / 250 ore, 2 things stay here / And only two things go with you.")]
    [InlineData(EmptiedWhat.OneAtATime, 0, 0, 0, 0, EmptiedStays.None, "Wait a moment / then press again")]
    [InlineData(EmptiedWhat.SomebodyWasFirst, 0, 0, 0, 0, EmptiedStays.None, "Somebody else was at it first")]
    [InlineData(EmptiedWhat.NotHere, 0, 0, 0, 0, EmptiedStays.None, "Nothing within reach")]
    public void WhatCameOfAPressIsSaid(EmptiedWhat what, int ore, int things, int oreLeft, int thingsLeft, EmptiedStays stays, string says) =>
        IsSaid([], what, ore, things, oreLeft, thingsLeft, stays, says);

    // With a thing in every square it is the squares that stop the ore, and then the words are of the room.
    [Theory]
    [InlineData(EmptiedWhat.Took, 250, 0, 200, 2, EmptiedStays.Room, "You took 250 ore / 200 ore, 2 things left / You have no room for the rest.")]
    [InlineData(EmptiedWhat.Took, 250, 1, 200, 1, EmptiedStays.Room | EmptiedStays.Along, "You took 250 ore and 1 thing / 200 ore, 1 thing left / You have no room, and only two things go with you.")]
    [InlineData(EmptiedWhat.NoRoom, 0, 0, 250, 0, EmptiedStays.Room, "You have no room for it / 250 ore stays here")]
    [InlineData(EmptiedWhat.NoRoom, 0, 0, 250, 2, EmptiedStays.Room | EmptiedStays.Along, "You have no room for it / 250 ore, 2 things stay here / And only two things go with you.")]
    public void WithEverySquareTakenItIsTheRoomThatIsWanting(EmptiedWhat what, int ore, int things, int oreLeft, int thingsLeft, EmptiedStays stays, string says) =>
        IsSaid(Sixteen, what, ore, things, oreLeft, thingsLeft, stays, says);

    private static void IsSaid(Carried[] carried, EmptiedWhat what, int ore, int things, int oreLeft, int thingsLeft, EmptiedStays stays, string says)
    {
        var (game, facts) = (new GameSays(), After(Up));
        game.Take(new Emptied((byte)what, ore, things, oreLeft, thingsLeft, (byte)stays), facts, 100);
        var word = Word(GuiNow.Of(new() { Carried = carried, Word = game.Now(8_000) }, Learned.Nothing, false));
        Assert.Equal(says, Said(word) + (word.Why is { } why ? " / " + why : string.Empty));
        Assert.Null(game.Now(8_100));
        Assert.NotNull(facts.Taken);
    }

    // What is said when a part stays, by what stops it.
    [Theory]
    [InlineData(BackpackFit.TooHeavy, "The rest is too heavy.")]
    [InlineData(BackpackFit.NoSlot, "You have no room for the rest.")]
    [InlineData(BackpackFit.Fits, "The rest is too heavy.")]
    public void TheRestStaysForItsWeightOrForWantOfASlot(BackpackFit noMore, string why)
    {
        var word = new Word(WordKind.Emptied) { Emptied = new((byte)EmptiedWhat.Took, 750, OreLeft: 250, Stays: (byte)EmptiedStays.Room) };
        var said = GuiWords.Said(word, noMore)!.Value;
        Assert.Equal(("You took 750 ore", "250 ore left", why), (said.Title, Assert.Single(said.Facts), said.Why));
    }

    // On the screen itself, with nothing but ore in the bag; and within its eight seconds when a square has been put back.
    [Theory]
    [InlineData(750)]
    [InlineData(500)]
    public void TheScreenSaysThatTheRestIsTooHeavyAlsoWhenSomeIsPutBack(int ore)
    {
        var state = new GuiState
        {
            Ore = ore,
            Word = new(WordKind.Emptied) { Emptied = new((byte)EmptiedWhat.Took, 750, OreLeft: 250, Stays: (byte)EmptiedStays.Room) },
        };
        Assert.Equal("The rest is too heavy.", Word(GuiNow.Of(state, Learned.Nothing, false)).Why);
        Assert.Equal("You took 750 ore / the rest is too heavy", Said(Word(GuiNow.Of(state, GuiNow.LearnedOf(state), false))));
    }

    // What stopped it when it was said is what is said for its eight seconds, whatever is put back, put in or taken out meanwhile. When it is said the bag
    // with the ore has not come yet, and there is no reason to be seen in it.
    [Fact]
    public void TheReasonIsTheOneThatItWasSaidWith()
    {
        var small = new CrateRecipe(100, 100, 100, 6, 300, 1);
        ThingCarried[] Things(int count) => [.. Enumerable.Range(40, count).Select(id => new ThingCarried(id, small, GearPlace.None))];
        foreach (var (things, ore, after, why, known) in new[]
        {
            (0, 750, 16, "The rest is too heavy.", "the rest is too heavy"),
            (14, 500, 13, "You have no room for the rest.", "no room for the rest"),
        })
        {
            var sees = Sees(null, Stands) with { Distress = After(Up), Carried = Things(things) };
            var game = new GameSays();
            game.Take(new Emptied((byte)EmptiedWhat.Took, ore, OreLeft: 250, Stays: (byte)EmptiedStays.Room), sees.Distress!, 100);
            sees = sees with { Word = game.Now(100) };
            Looks(sees);
            sees = sees with { Ore = ore };
            Looks(sees);
            Assert.Equal(why, Word(Shown(sees)).Why);

            sees = sees with { Carried = Things(after), Ore = 100 };
            Looks(sees);
            Assert.Equal(why, Word(Shown(sees)).Why);
            var state = GuiMatch.StateOf(sees);
            Assert.Contains(known, Word(GuiNow.Of(state, GuiNow.LearnedOf(state), false)).Facts);

            // The next one has its own.
            game.Take(new Emptied((byte)EmptiedWhat.NoRoom, OreLeft: 250, Stays: (byte)EmptiedStays.Room), sees.Distress!, 200);
            sees = sees with { Word = game.Now(200), Carried = Things(things == 0 ? 16 : 0), Ore = things == 0 ? 0 : 750 };
            Looks(sees);
            Assert.Equal(things == 0 ? "You have no room for it" : "Too heavy for the backpack", Word(Shown(sees)).Title);
        }

        // Once a picture, as the match does.
        static void Looks(ClientSees sees) => sees.Distress!.LookAtBag(GuiMatch.WhyNoMoreOre(sees.Carried, sees.ComesOver, sees.Ore));
    }

    private static ClientSees AtTheBackpack(int id, int owner, int ore, params LockerThing[] things)
    {
        var sees = Sees(null, Stands);
        return sees with
        {
            Distress = After(Up, new BackpackNear(id, owner, ore, [.. things.Select(t => new ThingSeen(t.Id, 0, 0, CrateRecipeWire.Of(t.Recipe)))])),
            Things = [new(id, sees.XCm, sees.ZCm, CrateRecipeWire.Of(Backpacks.Recipe))],
            Others = [new(2, 2, sees.XCm + 500, sees.ZCm)],
        };
    }

    [Fact]
    public void AtABackpackTheCardSaysWhoseItIsAndWhatLiesInIt()
    {
        var card = Card(Shown(AtTheBackpack(MyPack, Me, 450, Mine[0], Mine[1])));
        Assert.Equal(("E", "", "Take what you can carry / 450 ore, 2 things / your backpack", GuiDo.Empty, true), (card.Key, card.KeySays, Said(card), card.Does, card.Now));
        Assert.Equal("What does not fit stays here.", card.Why);
        Assert.Equal("Take what you can carry / 1 thing / Player 2's backpack", Said(Card(Shown(AtTheBackpack(TheirPack, 2, 0, Mine[0])))));
        Assert.Equal("Take what you can carry / 450 ore / another's backpack", Said(Card(Shown(AtTheBackpack(TheirPack, 2, 450) with { Others = [] }))));

        // Whoever fell is far away by then, and is not among those seen: the name was told before.
        var places = new PlacesTold();
        places.Take(2, 2);
        places.Take(2, 0);
        places.Take(3, 3);
        var gone = AtTheBackpack(TheirPack, 2, 450) with { Others = [], Places = places };
        Assert.Equal("Take what you can carry / 450 ore / Player 2's backpack", Said(Card(Shown(gone))));

        // Somebody new has that place now, and the backpack is not theirs.
        places.Take(4, 2);
        Assert.Equal("Take what you can carry / 450 ore / another's backpack", Said(Card(Shown(gone))));

        // Whoever comes back to another place goes by that one.
        places.Take(2, 5);
        places.Take(2, 1);
        places.Take(2, 1);
        Assert.Equal((1, 3, 2), (places.Of(2), places.Of(3), places.Of(4)));

        // Told of, and not yet seen on the ground, or the other way round: the server says what is in reach.
        Assert.Equal(GuiDo.Empty, Card(Shown(AtTheBackpack(MyPack, Me, 450) with { Things = [] })).Does);
        Assert.DoesNotContain(Shown(AtTheBackpack(MyPack, Me, 450) with { Distress = After(Up) }), i => i.Key == "E" && i.Does != GuiDo.None);
    }

    [Fact]
    public void ANearerThingIsPickedUpFirst()
    {
        var sees = AtTheBackpack(MyPack, Me, 450);
        sees = sees with { XCm = sees.XCm + 100, Things = [.. sees.Things, new(4, sees.XCm + 100, sees.ZCm, CrateRecipeWire.Of(GearThings.TestTool))] };
        Assert.Equal(GuiDo.PickUp, Card(Shown(sees)).Does);

        // One that does not fit is not: then the key is the backpack's, as far as that can be carried.
        var full = Backpack.RoomForOre([], 0);
        Assert.Equal((GuiDo.Empty, MyPack), (Card(Shown(sees with { Ore = full - 1 })).Does, GuiMatch.BackpackOf(sees with { Ore = full - 1 })?.Id));

        // Where neither goes along the nearer is named, as before.
        Assert.Equal("The breaching tool does not fit", Card(Shown(sees with { Ore = full, HasSilo = false })).Title);
    }

    // Beside a thing that lies nearer, and beside one that is as near: which of the two is what was clicked.
    [Fact]
    public void AMarkedBackpackComesFirst()
    {
        var sees = AtTheBackpack(MyPack, Me, 450);
        sees = sees with { XCm = sees.XCm + 100, Things = [.. sees.Things, new(4, sees.XCm + 100, sees.ZCm, CrateRecipeWire.Of(GearThings.TestTool))] };
        Assert.Equal(GuiDo.PickUp, Card(Shown(sees)).Does);
        var marked = sees with { Marked = new(PointedKind.Thing, MyPack) };
        Assert.Equal((GuiDo.Empty, MyPack), (Card(Shown(marked)).Does, GuiMatch.BackpackOf(marked)?.Id));

        // The thing marked, with the feet in the backpack: it is the thing's.
        var atThePack = sees with { XCm = sees.XCm - 100, Marked = new(PointedKind.Thing, 4) };
        Assert.Equal(GuiDo.Empty, Card(Shown(atThePack with { Marked = default })).Does);
        Assert.Equal((GuiDo.PickUp, 4), (Card(Shown(atThePack)).Does, GuiMatch.ThingNear(atThePack)?.Id));

        // Another backpack than the one that the server says is in reach, or none of it to carry: as with no mark.
        Assert.Equal(GuiDo.PickUp, Card(Shown(sees with { Marked = new(PointedKind.Thing, TheirPack) })).Does);
        var full = marked with { Ore = Backpack.RoomForOre([Packed.Of(GearThings.TestTool)], 0), Distress = After(Up, new BackpackNear(MyPack, Me, 0, [new(Mine[0].Id, 0, 0, CrateRecipeWire.Of(new(1_000, 1_000, 1_000, 30, 900, 1)))])) };
        Assert.False(GuiMatch.BackpackOf(full)!.Fits);
        Assert.Equal((Said(Card(Shown(full with { Marked = default }))), GuiDo.PickUp), (Said(Card(Shown(full))), Card(Shown(full)).Does));
    }

    // The tools that the step wants lie in it: it comes before the step, but not into work that is going on.
    [Fact]
    public void AtTheSiloTheBackpackComesBeforeTheNextStep()
    {
        var sees = AtTheBackpack(MyPack, Me, 450, Mine[0]);
        sees = sees with { XCm = Silo.XCm - 200, Things = [sees.Things[0] with { XCm = Silo.XCm - 200 }] };
        Assert.Equal(GuiDo.Empty, Card(Shown(sees)).Does);
        Assert.Equal(GuiDo.Work, Card(Shown(sees with { E = EHeld.Works, Job = new(0, 50, true, 0, (byte)WorkWay.Safe, Step: 0, DoneSteps: 0) })).Does);

        // What cannot be taken does not stand in the way of the work, and a press of E still tells why.
        var full = sees with { Ore = Backpack.RoomForOre([], 0) };
        Assert.Equal(GuiDo.Work, Card(Shown(full)).Does);
    }

    [Fact]
    public void WhatCannotBeTakenIsOfferedToNobody()
    {
        var two = Mine.Take(2).Select(t => new ThingCarried(t.Id, t.Recipe, GearPlace.None)).ToArray();
        var card = Card(Shown(AtTheBackpack(MyPack, Me, 0, Mine[2]) with { Carried = two, HasSilo = false }));
        Assert.Equal(("", "Your backpack / 1 thing / only two things go with you", GuiDo.None), (card.Key, Said(card), card.Does));
        Assert.Equal("What you leave lies here until someone takes it.", card.Why);
        card = Card(Shown(AtTheBackpack(TheirPack, 2, 450) with { Ore = Backpack.RoomForOre([], 0), HasSilo = false }));
        Assert.Equal("Player 2's backpack / 450 ore / too heavy", Said(card));

        // With a thing in every square it is the squares, and with two along besides it is still the room that the ore wants.
        var small = new CrateRecipe(100, 100, 100, 6, 300, 1);
        ThingCarried[] all = [.. Enumerable.Range(40, Backpack.Slots).Select(id => new ThingCarried(id, small, GearPlace.None))];
        card = Card(Shown(AtTheBackpack(TheirPack, 2, 450) with { Carried = all, HasSilo = false }));
        Assert.Equal("Player 2's backpack / 450 ore / no free slot", Said(card));
        card = Card(Shown(AtTheBackpack(MyPack, Me, 450, Mine[2]) with { Carried = two, Ore = Backpack.RoomForOre([.. two.Select(t => Packed.Of(t.Recipe))], 0), HasSilo = false }));
        Assert.Equal("Your backpack / 450 ore, 1 thing / too heavy", Said(card));

        // Of another's locker things more than two can go along: only one's own are counted.
        Assert.Equal(GuiDo.Empty, Card(Shown(AtTheBackpack(TheirPack, 2, 0, new LockerThing(Locker.StockOf(2)[2].Id, Mine[2].Recipe)) with { Carried = two })).Does);
    }

    [Fact]
    public void TheWayToOnesOwnBackpackIsShownUntilOneIsThere()
    {
        var lies = new DistressNow((byte)DistressState.Up, 0, 0, MyPack, Silo.XCm - 900, Silo.ZCm);
        var sees = Sees(After(lies), Stands) with { XCm = Silo.XCm - 900 - 79_000, LooksDegrees = 90 };
        Assert.Equal("Your backpack / ahead of you, 790 m", Said(Assert.Single(Shown(sees), i => i.Kind == GuiKind.Steps)));

        // Beside what there is to do, and before it; packing two tools more would keep the two in the backpack from going along.
        var order = new OrderNow(Me, 0, 0);
        Assert.Equal(["Your backpack", "Fetch the ore at the silo"], Shown(sees with { Order = order }).Where(i => i.Kind == GuiKind.Steps).Select(i => i.Title));
        var board = Outpost.Of(OutpostPlace.Locker);
        var home = sees with { Order = order, XCm = board.XCm + 600, ZCm = board.ZCm, LockerRows = [new(1, ThingKind.Tool, true)] };
        Assert.Equal(GoalIs.Fetch, GuiMatch.StateOf(home).Goal?.What);
        Assert.Equal(GoalIs.Pack, GuiMatch.StateOf(home with { Distress = After(Up) }).Goal?.What);

        // It stands beside a card too, for one falls where there is something to do. Not to one who sees it, is down, or has no keys.
        Assert.Contains(Shown(sees with { XCm = Silo.XCm - 200 }), i => i.Title == "Your backpack");
        Assert.DoesNotContain(Shown(sees with { XCm = Silo.XCm - 900 - 499 }), i => i.Title == "Your backpack");
        Assert.DoesNotContain(Shown(sees with { Distress = After(lies with { State = 1, TurnsLeft = 100 }) }), i => i.Title == "Your backpack");
        Assert.DoesNotContain(Shown(sees with { KeysElsewhere = true }), i => i.Title == "Your backpack");
    }

    // Why something stays goes on being told: beside the silo the card has the next step instead.
    [Theory]
    [InlineData(103, 2, 397, 0, EmptiedStays.Room, "You took 103 ore and 2 things / the rest is too heavy")]
    [InlineData(450, 1, 0, 1, EmptiedStays.Along, "You took 450 ore and 1 thing / only two go along")]
    [InlineData(25, 0, 0, 1, EmptiedStays.None, "You took 25 ore / 1 thing left")]
    [InlineData(250, 1, 200, 1, EmptiedStays.Room | EmptiedStays.Along, "You took 250 ore and 1 thing / the rest is too heavy")]
    public void WhyTheRestStaysIsSaidToOneWhoKnows(int ore, int things, int oreLeft, int thingsLeft, EmptiedStays stays, string says) =>
        IsSaidToOneWhoKnows([], ore, things, oreLeft, thingsLeft, stays, says);

    [Theory]
    [InlineData(103, 2, 397, 0, EmptiedStays.Room, "You took 103 ore and 2 things / no room for the rest")]
    [InlineData(250, 1, 200, 1, EmptiedStays.Room | EmptiedStays.Along, "You took 250 ore and 1 thing / no room for the rest")]
    public void WithEverySquareTakenOneWhoKnowsHearsOfTheRoom(int ore, int things, int oreLeft, int thingsLeft, EmptiedStays stays, string says) =>
        IsSaidToOneWhoKnows(Sixteen, ore, things, oreLeft, thingsLeft, stays, says);

    private static void IsSaidToOneWhoKnows(Carried[] carried, int ore, int things, int oreLeft, int thingsLeft, EmptiedStays stays, string says)
    {
        var state = new GuiState { Carried = carried, Word = new(WordKind.Emptied) { Emptied = new((byte)EmptiedWhat.Took, ore, things, oreLeft, thingsLeft, (byte)stays) } };
        Assert.Equal(says, Said(Word(GuiNow.Of(state, GuiNow.LearnedOf(state), false))));
    }

    // The old screen has no lines for any of it: the quiet one's stand beside it.
    [Fact]
    public void TheOldScreenHasTheseWordsBesideIt()
    {
        var beside = GuiMatch.WithoutOldLines(GuiMatch.StateOf(Sees(After(Down), Lies)));
        Assert.Equal((WordKind.Down, true), (beside.Word?.Kind, beside.Distress is not null));
        Assert.Null(GuiMatch.WithoutOldLines(GuiMatch.StateOf(Sees(null, Lies))).Word);
        Assert.NotNull(GuiMatch.WithoutOldLines(GuiMatch.StateOf(AtTheBackpack(MyPack, Me, 450))).Backpack);
        foreach (var kind in new[] { WordKind.Woke, WordKind.Emptied })
        {
            Assert.Equal(kind, GuiMatch.WithoutOldLines(new() { Word = new(kind) }).Word?.Kind);
        }
    }

    [Fact]
    public void AKnownCardHasTwelveWordsAtMost()
    {
        var facts = After(Down);
        facts.Key(true, 0);
        ClientSees[] all =
        [
            Sees(After(Down), Lies) with { Ore = 500 },
            Sees(facts, Lies) with { NowMs = 500 },
            AtTheBackpack(TheirPack, 2, 450, Mine[0], Mine[1]),
            AtTheBackpack(TheirPack, 2, 450, Mine[0], Mine[1]) with { Ore = Backpack.RoomForOre([], 0) },
            AtTheBackpack(TheirPack, 2, 0, Mine[2], Mine[3]) with { Carried = [.. Mine.Take(2).Select(t => new ThingCarried(t.Id, t.Recipe, GearPlace.None))] },
        ];
        Assert.All(all, s => Assert.InRange(Card(Shown(s, true)).Words, 1, GuiNow.CardWordsKnownAtMost));
        Assert.All(all, s => Assert.InRange(Card(Shown(s)).Words, 1, GuiNow.CardWordsNewAtMost));
    }

    // Down, called, awake and back at the backpack, in the two cell servers' own words; and it is another who stands at it: what
    // the card offers is what the server then does.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(400, 0)]
    [InlineData(0, 2)]
    [InlineData(400, 2)]
    public void TheCardOffersWhatTheServerThenGives(int oreOfTheirs, int toolsOfTheirs)
    {
        var world = new DistressWorld();
        world.Join(1, DistressWorld.AtSilo, 500, [1, 2]);
        world.Join(2, DistressWorld.AtSilo with { XCm = DistressWorld.AtSilo.XCm - 600 }, oreOfTheirs, [.. Enumerable.Range(1, toolsOfTheirs)]);
        world.ShootDown(1, 2);
        world.Run(3);
        Assert.Equal("Call for help", Card(Shown(SeenBy(world, 1))).Title);
        world.Cell(1).CallForHelp(1);
        world.Run(3);
        Assert.Equal("Help is on its way", Word(Shown(SeenBy(world, 1))).Title);
        world.RunUntil(() => world.IsAwake(1));
        world.Run(30);
        Assert.Contains(Shown(SeenBy(world, 1)), i => i.Title == "Your backpack");
        Assert.DoesNotContain(Shown(SeenBy(world, 2)), i => i.Title.Contains("ackpack", StringComparison.Ordinal));

        for (var gone = 575; gone >= 0; gone -= 25)
        {
            world.Walk(2, DistressWorld.AtSilo with { XCm = DistressWorld.AtSilo.XCm - gone });
            world.Run(2);
        }

        world.Run(30);
        var offered = GuiMatch.StateOf(SeenBy(world, 2)).Backpack!;
        Assert.Equal((500, 2, false), (offered.Ore, offered.Things, offered.IsYours));
        world.Empty(2, offered.Id);
        world.Run(10);
        var took = world.ToldTo<Emptied>(2).Last();
        Assert.Equal(offered.Fits, took.What == (byte)EmptiedWhat.Took);
        Assert.True(offered.Fits);

        // What is left there fits no more, and the card says so too.
        if (GuiMatch.StateOf(SeenBy(world, 2)).Backpack is { } left)
        {
            Assert.Equal((false, took.Stays), (left.Fits, (byte)left.Stays));
            var told = world.Empty(2, left.Id);
            Assert.Equal((byte)left.Stays, told?.Stays);
        }
        else
        {
            Assert.Equal((0, 0), (took.OreLeft, took.ThingsLeft));
        }
    }

    private static Link InTown => new(true, true, true, true, false, 0, XCm: DistressSignal.WakesAt(Me).XCm, ZCm: DistressSignal.WakesAt(Me).ZCm);

    // A client that follows that world turn by turn, and all the words it has had.
    private sealed class Follows(DistressWorld world, int player)
    {
        private int taken;

        public DistressFacts Facts { get; } = new();

        public GameSays Game { get; } = new();

        public HashSet<WordKind> Said { get; } = [];

        // Takes what was told since last, and says that nothing is waited for.
        public bool Runs()
        {
            foreach (var (turn, to, message) in world.Told.Skip(taken).Where(t => t.Player == player))
            {
                Game.Take(message, Facts, turn * 100L);
            }

            taken = world.Told.Count;
            var (at, now) = (world.ClientPlace(player), world.Turn * 100L);
            Game.Look(new Link(true, true, true, true, false, 0) { XCm = at.XCm, ZCm = at.ZCm }, now);
            if (Game.Now(now) is { } word)
            {
                Said.Add(word.Kind);
            }

            return false;
        }

        public void Run(int turns)
        {
            for (var i = 0; i < turns; i++)
            {
                world.Run(1);
                Runs();
            }
        }
    }

    // Who falls just after a touch of X has no pace any more, and reads only what counts there.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhoLiesThereIsToldOfNoPace(bool walks)
    {
        var lies = GuiStates.WhereOneFell[0].State;
        var chosen = lies with { PaceChanged = true, Walks = walks };

        Assert.Equal(GuiNow.Of(lies, Learned.Nothing, false).Select(i => i.Title), GuiNow.Of(chosen, Learned.Nothing, false).Select(i => i.Title));
        Assert.Contains(GuiNow.Of(chosen with { Word = null, Distress = null }, Learned.Nothing, false), i => i.Title == GuiWords.Pace(walks));
    }

    // A client of that world: what it was told, and where it stands.
    private static ClientSees SeenBy(DistressWorld world, int player)
    {
        var facts = new DistressFacts();
        foreach (var (turn, _, message) in world.Told.Where(t => t.Player == player))
        {
            facts.Take(message, turn * 100L);
        }

        var (at, body) = (world.ClientPlace(player), world.Cell(player).LastSeenOf(player)!);
        var carries = world.ToldTo<BackpackNow>(player).LastOrDefault();
        return Sees(facts, new(body.Suit, (BodyState)body.Body)) with
        {
            NowMs = world.Turn * 100L,
            PlayerId = player,
            HasSilo = false,
            XCm = at.XCm,
            ZCm = at.ZCm,
            Ore = carries?.Ore ?? 0,
            Carried = [.. (carries?.Carried ?? []).Select((t, i) => new ThingCarried(t.Id, t.Recipe.ToRecipe(), carries!.Places is { } p && i < p.Length ? (GearPlace)p[i] : GearPlace.None))],
        };
    }

    private sealed record LockerThing(int Id, CrateRecipe Recipe);
}
