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

    // Where nobody can call for help the words stay as they were: there is no other way out.
    [Fact]
    public void WithoutTheSignalOneWhoIsDownIsToldToStartAgain()
    {
        foreach (var facts in new[] { null, new DistressFacts() })
        {
            var items = Shown(Sees(facts, Lies));
            Assert.Equal("You cannot move or work. Start the game again.", Word(items).Why);
            Assert.Equal("You are down / start the game again", Said(Word(Shown(Sees(facts, Lies), true))));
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
        Assert.Equal(("E", "hold", "Call for help / you wake 20 s later", GuiDo.Call, true), (card.Key, card.KeySays, Said(card), card.Does, card.Now));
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

    [Fact]
    public void WakingIsSaidOnceTheGroundIsThere()
    {
        var (game, facts) = (new GameSays(), After(Down));
        var plays = new Link(true, true, true, true, false, 0);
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

    [Theory]
    [InlineData(EmptiedWhat.Took, 450, 2, 0, 0, EmptiedStays.None, "You took 450 ore and 2 things / the backpack is empty")]
    [InlineData(EmptiedWhat.Took, 0, 1, 0, 0, EmptiedStays.None, "You took 1 thing / the backpack is empty")]
    [InlineData(EmptiedWhat.Took, 250, 0, 200, 2, EmptiedStays.Room, "You took 250 ore / 200 ore, 2 things left / You have no room for the rest.")]
    [InlineData(EmptiedWhat.Took, 450, 0, 0, 2, EmptiedStays.Along, "You took 450 ore / 2 things left / Only two things go with you.")]
    [InlineData(EmptiedWhat.Took, 250, 1, 200, 1, EmptiedStays.Room | EmptiedStays.Along, "You took 250 ore and 1 thing / 200 ore, 1 thing left / You have no room, and only two things go with you.")]
    [InlineData(EmptiedWhat.EnoughAlong, 0, 0, 0, 1, EmptiedStays.Along, "Only two things go with you / 1 thing stays here")]
    [InlineData(EmptiedWhat.EnoughAlong, 0, 0, 0, 2, EmptiedStays.Along, "Only two things go with you / 2 things stay here")]
    [InlineData(EmptiedWhat.NoRoom, 0, 0, 250, 0, EmptiedStays.Room, "You have no room for it / 250 ore stays here")]
    [InlineData(EmptiedWhat.NoRoom, 0, 0, 250, 2, EmptiedStays.Room | EmptiedStays.Along, "You have no room for it / 250 ore, 2 things stay here / And only two things go with you.")]
    [InlineData(EmptiedWhat.OneAtATime, 0, 0, 0, 0, EmptiedStays.None, "One at a time / wait a moment")]
    [InlineData(EmptiedWhat.SomebodyWasFirst, 0, 0, 0, 0, EmptiedStays.None, "Somebody else was at it first")]
    [InlineData(EmptiedWhat.NotHere, 0, 0, 0, 0, EmptiedStays.None, "No backpack within reach")]
    public void WhatCameOfAPressIsSaid(EmptiedWhat what, int ore, int things, int oreLeft, int thingsLeft, EmptiedStays stays, string says)
    {
        var (game, facts) = (new GameSays(), After(Up));
        game.Take(new Emptied((byte)what, ore, things, oreLeft, thingsLeft, (byte)stays), facts, 100);
        var word = Word(GuiNow.Of(new() { Word = game.Now(8_000) }, Learned.Nothing, false));
        Assert.Equal(says, Said(word) + (word.Why is { } why ? " / " + why : string.Empty));
        Assert.Null(game.Now(8_100));
        Assert.NotNull(facts.Taken);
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
        Assert.Equal("Player 2's backpack / 450 ore / you have no room", Said(card));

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
    [InlineData(103, 2, 397, 0, EmptiedStays.Room, "You took 103 ore and 2 things / no room for the rest")]
    [InlineData(450, 1, 0, 1, EmptiedStays.Along, "You took 450 ore and 1 thing / only two go along")]
    [InlineData(250, 1, 200, 1, EmptiedStays.Room | EmptiedStays.Along, "You took 250 ore and 1 thing / no room for the rest")]
    public void WhyTheRestStaysIsSaidToOneWhoKnows(int ore, int things, int oreLeft, int thingsLeft, EmptiedStays stays, string says)
    {
        var state = new GuiState { Word = new(WordKind.Emptied) { Emptied = new((byte)EmptiedWhat.Took, ore, things, oreLeft, thingsLeft, (byte)stays) } };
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
