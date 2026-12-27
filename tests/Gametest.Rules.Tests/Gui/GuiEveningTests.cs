using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Hearing;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// What two whole evenings showed that a person would stumble over: what comes next goes first, nothing is offered that
// nobody wants, and nothing is named that has no use.
public class GuiEveningTests
{
    private const int Me = 7;
    private const int Another = 9;
    private const int OneBuoy = 3;

    private static readonly ThingCarried Tool = new(1, GearThings.TestTool, GearPlace.None);
    private static readonly ThingCarried Torch = new(2, GearThings.CuttingTorch, GearPlace.None);
    private static readonly OrderNow Mine = new(Me, 0, 0);
    private static readonly OrderNow Theirs = new(Another, 0, 0);
    private static readonly JobNow Lifted = new((byte)Silo.Steps.Count, 0, false, 0, Step: (byte)Silo.Steps.Count, DoneSteps: 0b1111) { Carried = 450 };
    private static readonly OtherSeen Beside = new(Another, 2, Silo.XCm - 100, Silo.ZCm);

    private static readonly ClientSees AtTheSilo = new()
    {
        WorldAtMs = null, E = EHeld.No, PlayerId = Me, HasOutpost = true, HasSilo = true, XCm = Silo.XCm - 200, ZCm = Silo.ZCm, Carried = [Tool, Torch], Order = Mine,
    };

    [Theory]
    [InlineData(Me, "Deliver your ore at the board")]
    [InlineData(Another, "Deliver your ore at the board")]
    [InlineData(OrderNow.NoOne, "An order waits at the board")]
    [InlineData(OrderNow.Filled, "Sell your ore at the counter")]
    public void RightAfterTheLiftTheWayHomeComesFirst(int taker, string title)
    {
        var sees = AtTheSilo with { Job = Lifted, Ore = 450, Others = [Beside], Order = new(taker, 0, 0) };
        var card = Card(sees);
        Assert.Equal((string.Empty, title), (card.Key, card.Title));
        Assert.Matches("^on your left, [78][0-9]+ m$", card.Facts[0]);
        Assert.Equal(GuiDo.None, GuiNow.EDoes(Shown(sees)));
        Assert.DoesNotContain(Shown(sees), i => i.Title.StartsWith("Give", StringComparison.Ordinal));
    }

    // What the lift left in the open silo is told by the silo itself, out of town.
    [Fact]
    public void ASiloWithOreLeftIsNotEmptied()
    {
        var way = AtTheSilo with { XCm = Silo.XCm - 50_000, Job = Lifted with { Ore = 25 } };
        Assert.Equal(GoalIs.Fetch, GuiMatch.StateOf(way).Goal?.What);
        Assert.Null(GuiMatch.StateOf(way with { Job = Lifted }).Goal);
        Assert.Null(GuiMatch.StateOf(way with { Job = Lifted with { Ore = 25, Carried = null } }).Goal);
        Assert.Equal(GoalIs.Deliver, GuiMatch.StateOf(way with { Ore = 450 }).Goal?.What);
    }

    // The server goes over to the lock's repair in the very turn of the lift. That can wait, and wants a press of its own.
    [Fact]
    public void ABrokenLockDoesNotStandBeforeTheWayHome()
    {
        var sees = AtTheSilo with { Job = new JobNow(0, 0, false, 0, Step: 0, DoneSteps: 0) { Job = (byte)JobKind.Repair, Carried = 450 }, Ore = 450, Others = [Beside] };
        var card = Card(sees);
        Assert.Equal(("Deliver your ore at the board", "or hold [E]: mend the lock", GuiDo.TakeOver), (card.Title, card.Aside, card.Does));
        Assert.Equal("or let go, hold [E]: mend the lock", Card(sees with { E = EHeld.Over }).Aside);

        // And nothing beside it lists the lock's steps as if they were next.
        Assert.DoesNotContain(Shown(sees), i => i.Kind == GuiKind.Steps);

        // In few words for one who has read it, however it stands.
        foreach (var goal in new[] { GoalIs.Deliver, GoalIs.Sell, GoalIs.TakeOrder })
        {
            foreach (var key in new[] { EHeld.No, EHeld.Over })
            {
                var state = GuiMatch.StateOf(sees with { E = key });
                state = state with { Goal = new(goal, GuiSide.Right, 1_480) };
                var known = GuiNow.Of(state, GuiNow.LearnedOf(state), false).Single(i => i.Kind == GuiKind.Card);
                Assert.InRange(known.Words, 1, 12);
                Assert.Contains("mend", known.Aside, StringComparison.Ordinal);
            }
        }

        // The key that is still down from the lift does nothing; let go and pressed again it mends.
        var e = new EKey();
        e.Look(true, [new(GuiKind.Card, GuiPlace.BottomMiddle, "E", "Lift", [], null, null) { Does = GuiDo.Work }], new(), 0);
        Assert.True(e.Works);
        e.Look(true, Shown(sees), GuiMatch.StateOf(sees), 100);
        Assert.False(e.Works);
        e.Look(false, Shown(sees), GuiMatch.StateOf(sees), 200);
        e.Look(true, Shown(sees), GuiMatch.StateOf(sees), 300);
        Assert.True(e.Works);

        // Under way it is the work that is shown, and whoever has no ore has only the lock to see to.
        Assert.StartsWith("Open the cover", Card(sees with { Job = sees.Job! with { Working = true } }).Title, StringComparison.Ordinal);
        Assert.StartsWith("Open the cover", Card(sees with { Ore = 0 }).Title, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1, HandsHold.Nothing, ThingKind.Tool)]
    [InlineData(1, HandsHold.Torch, ThingKind.Tool)]
    [InlineData(1, HandsHold.Tool, null)]
    [InlineData(0, HandsHold.Nothing, ThingKind.Torch)]
    [InlineData(0, HandsHold.Torch, null)]
    [InlineData(2, HandsHold.Nothing, null)]
    [InlineData(3, HandsHold.Nothing, null)]
    [InlineData(null, HandsHold.Nothing, null)]
    public void OnlyWhatTheComradesStepCanNeedIsOffered(int? step, HandsHold hands, ThingKind? gives)
    {
        var sees = AtTheSilo with { XCm = Silo.XCm - Silo.ReachCm - 100, Others = [Beside with { XCm = Silo.XCm - Silo.ReachCm - 50, AtStep = step, Hands = hands }] };
        Assert.Equal(gives, GuiMatch.StateOf(sees).Comrade?.Gives);
        if (gives is not null)
        {
            // Only what lies in the bag can be given.
            Assert.Null(GuiMatch.StateOf(sees with { Carried = [] }).Comrade);
        }
    }

    // At a step that the comrade has, and where the player has nothing to do, the tool is what is worth a key.
    [Fact]
    public void WhereTheComradeHasTheStepTheToolForItIsOffered()
    {
        var job = new JobNow(1, 0, false, 0, Step: 1, DoneSteps: 1, OthersOn: 0b010) { Pause = (byte)JobPause.OtherHand };
        var sees = AtTheSilo with { Job = job, Others = [Beside with { AtStep = 1 }] };
        Assert.Equal("Give the breaching tool to Player 2", Card(sees).Title);
        Assert.Equal("It stops the countdown in their lock. Then they carry it, not you.", Card(sees).Why);
        Assert.Equal("your comrade is at it", Card(sees with { Others = [Beside with { AtStep = 1, Hands = HandsHold.Tool }] }).Facts[0]);
    }

    // N1's ruling: where nobody can lose anything the hold goes on by itself, here from the bag into the work.
    [Fact]
    public void WhoHoldsThroughTheToolComingOutGoesOnIntoTheWork()
    {
        var one = new TwoAtACell(Silo.Numbers);
        one.Key(1, true);
        one.UntilCounts(1);
        one.One(1);
        one.UntilStep(1, 1);
        one.Key(1, false);
        one.Run(5);
        Assert.Equal(("E", "Take out the breaching tool", GuiDo.TakeOut), (one.Card(1).Key, one.Card(1).Title, one.Card(1).Does));
        one.Key(1, true);
        one.Run((GearPlaces.SwapSeconds * 10) / 2);
        Assert.Equal((string.Empty, false), (one.Card(1).Key, one.SiloOf(1).Working));
        one.Run((GearPlaces.SwapSeconds * 10) + 5);
        Assert.Equal((EHeld.Works, true, "Bypass the lock"), (one.HeldBy(1), one.SiloOf(1).Working, one.Doing(1).Title));
    }

    // The server's own word for it, whichever key it is that is held.
    [Fact]
    public void WhereTheServerWantsANewPressTheCardSaysSo()
    {
        var job = new JobNow(1, 0, false, 0, Step: 2, DoneSteps: 1) { OtherHand = true };
        var sees = AtTheSilo with { Job = job, Carried = [], Others = [Beside] };
        Assert.Equal("hold", Card(sees).KeySays);
        var asks = Card(sees with { Job = job with { Pause = (byte)JobPause.PressAgain } });
        Assert.Equal(("E", "let go, then hold", "starts over"), (asks.Key, asks.KeySays, asks.Aside));

        var refused = Shown(new() { WorldAtMs = null, E = EHeld.No, Word = new(WordKind.NotByItself, (int)SafelyReason.PressAgain, Silo.Steps[1]) })[0];
        Assert.Equal(["your comrade has begun this step"], refused.Facts);
        Assert.Equal("Press [K] again to take it over: it starts over.", refused.Why);
    }

    // What one does next is the same for whoever comes along, as far as the client is told: in town all of it, and on the way
    // that the order is taken.
    [Fact]
    public void WhoComesAlongHasTheSameGoalAsTheOneWhoTookTheOrder()
    {
        LockerRow[] packed = [new(1, ThingKind.Tool, true)];
        var told = new OutpostNow(Buyer.HighestPriceWh, 200_000, 0, Mine, Silo.Ore);
        var town = AtTheSilo with { XCm = Outpost.XCm, ZCm = Outpost.ZCm, Outpost = told, LockerRows = packed };
        var way = AtTheSilo with { XCm = Silo.XCm - 50_000, Outpost = null };
        foreach (var (sees, goal) in new[]
        {
            (town with { Carried = [] }, GoalIs.Pack), (town, GoalIs.Fetch), (way, GoalIs.Fetch), (way with { Ore = 450 }, GoalIs.Deliver), (town with { Ore = 450 }, GoalIs.Deliver),
        })
        {
            Assert.Equal(goal, GuiMatch.StateOf(sees with { Order = Mine }).Goal?.What);
            Assert.Equal(goal, GuiMatch.StateOf(sees with { Order = Theirs }).Goal?.What);
        }

        // Outside town the ledger is silent: a silo that one has emptied is not where to go, and an order not told of is none.
        Assert.Null(GuiMatch.StateOf(way with { Job = Lifted }).Goal);
        Assert.Null(GuiMatch.StateOf(way with { Order = null }).Goal);
    }

    // The newest of the order is told by itself too, and counts before what the board said with the rest.
    [Fact]
    public void TheOrderToldLastIsTheOneThatCounts()
    {
        var told = new OutpostNow(Buyer.HighestPriceWh, 200_000, 0, new(OrderNow.NoOne, 0, 0), Silo.Ore);
        var sees = AtTheSilo with { XCm = Outpost.XCm, ZCm = Outpost.ZCm, Outpost = told, Order = null };
        Assert.Equal(GoalIs.TakeOrder, GuiMatch.StateOf(sees).Goal?.What);
        Assert.Equal(GoalIs.Fetch, GuiMatch.StateOf(sees with { Order = Theirs }).Goal?.What);
    }

    [Fact]
    public void ADeliveryToAnothersOrderIsToldToBoth()
    {
        var says = new GameSays();
        GuiItem Said(ToldWhat what, int player, int ore = 100, int wh = 8_000, int left = 300)
        {
            says.Take(new Told((byte)what, ore, wh, left, player), Me, id => id == Another ? (byte)2 : (byte)0, 0);
            return Assert.Single(GuiNow.Of(new() { Word = says.Now(0) }, Learned.Nothing, false));
        }

        var gave = Said(ToldWhat.DeliveredFor, Another);
        Assert.Equal("Delivered 100 ore for Player 2", gave.Title);
        Assert.Equal(["8.0 cells to them"], gave.Facts);
        Assert.Equal("Delivered 100 ore for another", Said(ToldWhat.DeliveredFor, 44).Title);
        Assert.Equal("You filled Player 2's order", Said(ToldWhat.DeliveredFor, Another, left: 0).Title);
        var got = Said(ToldWhat.DeliveredForYou, Another);
        Assert.Equal("Player 2 delivered 100 ore for you", got.Title);
        Assert.Equal(["8.0 cells to you"], got.Facts);
        var last = Said(ToldWhat.DeliveredForYou, Another, left: 0);
        Assert.Equal("Player 2 filled your order", last.Title);
        Assert.Equal(["8.0 cells to you", "100 ore delivered"], last.Facts);
        var changed = Said(ToldWhat.OrderIsNow, Another, 0, 0, 0);
        Assert.Equal(("Player 2 has the order now", "Press [E] again to deliver to it."), (changed.Title, changed.Why));
    }

    [Fact]
    public void WhatWasGivenIsInTheEveningsSum()
    {
        var log = new EveningLog();
        log.Take(new Told((byte)ToldWhat.DeliveredFor, 100, 8_000, 0, Another));
        Assert.Equal(new EveningSum(0, 0, 0, null) { GivenOre = 100 }, log.Sum);
        var card = Card(new() { WorldAtMs = null, E = EHeld.No, HasOutpost = true, XCm = Outpost.XCm, ZCm = Outpost.ZCm + 1_500, Zone = (byte)Zone.Town, Evening = log.Sum });
        Assert.Equal(["100 ore for another's order", "no buoy noticed you"], card.Facts);
    }

    // Whoever does not have the keys has nothing else to press, so it is never a thing once read.
    [Fact]
    public void HowTheKeysComeBackIsAlwaysSaid()
    {
        foreach (var state in new GuiState[] { new(), new() { Silo = new(1, WorkWay.Safe, Silo.Ore) { Working = true, HeldForYou = true } } })
        {
            var left = state with { KeysElsewhere = true };
            var line = GuiNow.Of(left, GuiNow.LearnedOf(left), false).Single(i => i.Kind == GuiKind.Word);
            Assert.Equal(("This window has no keys", "Press [F1] in the other window, or click."), (line.Title, line.Why));
        }

        Assert.Equal("Click here.", Shown(new() { WorldAtMs = null, E = EHeld.No, KeysElsewhere = true, CanHandOver = false })[0].Why);
    }

    // At a walk of 4.35 m/s it is some twenty seconds before the first buoy can hear it.
    [Fact]
    public void TheLineIsSaidOnceInGoodTimeAndAgainOnlyFromFarAway()
    {
        var ahead = new LineAhead();
        bool At(int metres)
        {
            var (xCm, zCm) = OffTheLine(metres);
            return ahead.Look(xCm, zCm);
        }

        Assert.False(At((LineAhead.SaysWithinCm / 100) + 1));
        Assert.True(At((LineAhead.SaysWithinCm / 100) - 1));
        Assert.False(At(100));
        Assert.False(At(0));
        Assert.False(At(-100));

        // One who turns back a stretch and comes again has heard it.
        Assert.False(At(200));
        Assert.False(At(100));
        Assert.False(At((LineAhead.ForgetsBeyondCm / 100) - 1));
        Assert.False(At(100));
        Assert.False(At((LineAhead.ForgetsBeyondCm / 100) + 1));
        Assert.True(At(100));

        var word = Shown(new() { WorldAtMs = null, E = EHeld.No, Word = new(WordKind.BuoysAhead) })[0];
        Assert.Equal(("A line of listening buoys ahead", "creep between two of them"), (word.Title, word.Facts[0]));
        Assert.StartsWith("Hold [Ctrl] to creep.", word.Why, StringComparison.Ordinal);

        // It stands as long as there is much to read, and gives way when it is said again.
        var says = new GameSays();
        says.Say(new(WordKind.BuoysAhead), 0);
        Assert.NotNull(says.Now(11_999));
        Assert.Null(says.Now(12_000));
    }

    // What goes on while one creeps through is what the server's own buoys say, and nothing without them.
    [Fact]
    public void ThatNoBuoyNoticesComesFromTheSensorsAlone()
    {
        var buoy = BuoyLine.Buoys[OneBuoy];
        SensorNotice[] silent = [.. BuoyLine.WithWorld.Select(b => new SensorNotice(b.Id, (byte)Channels.None))];
        var sees = new ClientSees { WorldAtMs = null, E = EHeld.No, HasOutpost = true, XCm = buoy.XCm, ZCm = buoy.ZCm + 4_400, Buoys = silent };
        var line = Assert.Single(Shown(sees));
        Assert.Equal((GuiKind.Notice, "No buoy notices you", GuiSide.Ahead), (line.Kind, line.Title, line.Side));
        Assert.Equal([SensorText.Name(buoy.Id), "ahead of you, 44 m"], line.Facts);

        Assert.Null(GuiMatch.StateOf(sees with { Buoys = null }).Unnoticed);
        Assert.Null(GuiMatch.StateOf(sees with { Buoys = [.. silent.Where(b => b.SensorId != buoy.Id)] }).Unnoticed);
        var (farX, farZ) = OffTheLine((LineAhead.PassesWithinCm / 100) + 1);
        Assert.Null(GuiMatch.StateOf(sees with { XCm = farX, ZCm = farZ }).Unnoticed);
        (farX, farZ) = OffTheLine((LineAhead.PassesWithinCm / 100) - 1);
        Assert.Equal(buoy.Id, GuiMatch.StateOf(sees with { XCm = farX, ZCm = farZ }).Unnoticed!.Id);
        Assert.Null(GuiMatch.StateOf(sees with { HasOutpost = false }).Unnoticed);
        var heard = sees with { Buoys = [.. silent.Select(b => b.SensorId == buoy.Id ? new SensorNotice(b.SensorId, (byte)Channels.Sound) : b)] };
        Assert.Null(GuiMatch.StateOf(heard).Unnoticed);
        Assert.NotEqual("No buoy notices you", Assert.Single(Shown(heard)).Title);
        Assert.Null(GuiMatch.StateOf(sees with { Word = new(WordKind.Silent, 12) }).Unnoticed);
    }

    // That a comrade hears one is no threat, and is not said in the words of one. A buoy is told of all the same, and so is whoever
    // aims. With neither outpost nor silo the other is an opponent, as sentences/signature-on-foot.feature has it.
    [Fact]
    public void ThatAComradeHearsOneIsNotSaid()
    {
        var alone = new ClientSees { WorldAtMs = null, E = EHeld.No, Others = [new(2, 2, 0, -3_000) { Notices = Perception.Heard }] };
        Assert.Equal("Player 2 hears you", Assert.Single(Shown(alone)).Title);
        Assert.Equal("Player 2 sees you", Assert.Single(Shown(alone with { Others = [alone.Others[0] with { Notices = Perception.Seen }] })).Title);
        foreach (var here in new[] { alone with { HasOutpost = true }, alone with { HasSilo = true } })
        {
            Assert.Null(GuiMatch.StateOf(here).Notice);
            var buoy = BuoyLine.WithWorld[0];
            var heard = GuiMatch.StateOf(here with { Buoys = [new SensorNotice(buoy.Id, (byte)Channels.Sound)], XCm = buoy.XCm, ZCm = buoy.ZCm + 2_000 }).Notice;
            Assert.Equal(NoticedBy.Buoy, heard!.Who);
        }
    }

    // What is heard of others, only as ears would tell: from which side, and about how far off. A shot comes before an alarm.
    [Fact]
    public void AShotAndAnAlarmFarOffAreSaidWhereWhoNoticesStands()
    {
        var heard = new HeardSounds();
        heard.Take(new Heard(1, [new HeardSound((byte)LoudKind.Alarm, 9_000, 500)]), 0);
        ClientSees At(long now) => new() { WorldAtMs = null, E = EHeld.No, LooksDegrees = 0, AlarmHeard = heard.AlarmNow(now), ShotHeard = heard.ShotNow(now) };
        var alarm = Assert.Single(Shown(At(0)));
        Assert.Equal((GuiKind.Notice, "You hear an alarm", GuiSide.Right), (alarm.Kind, alarm.Title, alarm.Side));
        Assert.Equal(["on your right", "about 500 m away"], alarm.Facts);

        heard.Take(new Heard(2, [new HeardSound((byte)LoudKind.Shot, -9_000, 250)]), 1_000);
        var shot = Assert.Single(Shown(At(1_000)));
        Assert.Equal(("You hear a shot", GuiSide.Left), (shot.Title, shot.Side));
        Assert.Equal(["on your left", "less than 400 m away"], shot.Facts);
        Assert.Empty(Shown(At(1_000 + HeardSounds.ShotShowsMs)));

        // The alarm of the silo that one stands at has its own words, and beside the old screen it is heard too.
        Assert.Equal(GuiWords.AlarmSounds, Shown(At(0) with { ShotHeard = null, Job = new JobNow(1, 0, false, 0, Alarm: true) })[0].Title);
        Assert.NotNull(GuiMatch.WithoutOldLines(GuiMatch.StateOf(At(0))).Heard);
    }

    // A tool's second ability, the modules and the chips have no use yet: neither key nor dot stands for them.
    [Fact]
    public void WhatHasNoUseYetIsNotShown()
    {
        foreach (var kind in new[] { ThingKind.Tool, ThingKind.Torch })
        {
            var abilities = GuiWords.AbilitiesOf(kind);
            Assert.NotEmpty(abilities);
            Assert.All(abilities, a => Assert.False(string.IsNullOrEmpty(a.Does)));
        }

        foreach (var scene in GuiStates.InTheMatch)
        {
            foreach (var item in GuiNow.Of(scene.State, Learned.Nothing, true).Concat(GuiNow.Of(scene.State, Learned.Nothing, false)))
            {
                var all = string.Join(' ', [item.Title, item.Aside, item.Action, item.Why ?? string.Empty, .. item.Facts]);
                foreach (var never in new[] { "no use", "none yet", "anchor", "vessel", "modules", "chips" })
                {
                    Assert.DoesNotContain(never, all, StringComparison.OrdinalIgnoreCase);
                }
            }
        }
    }

    [Fact]
    public void NamesStandOnlyWhereTheyTellSomething()
    {
        var sees = new ClientSees { WorldAtMs = null, E = EHeld.No, Others = [new(Another, 2, NamesOver.PlayerFromCm, 0), new(3, 3, NamesOver.PlayerFromCm + 1, 0)] };
        Assert.False(NamesOver.Player(sees, Another));
        Assert.True(NamesOver.Player(sees, 3));
        Assert.True(NamesOver.Player(sees, 44));
        Assert.False(NamesOver.Thing(sees, Cell.PickUpReachCm, 0));
        Assert.True(NamesOver.Thing(sees, 0, Cell.PickUpReachCm + 1));
        Assert.False(NamesOver.Silo(AtTheSilo));
        Assert.True(NamesOver.Silo(AtTheSilo with { XCm = Silo.XCm - JobText.ShowWithinCm - 1 }));
        Assert.Equal("Player 2", GuiWords.NameOf(2));
        Assert.Equal("another player", GuiWords.NameOf(0));
    }

    // So far straight out from one buoy of the line that no other is nearer.
    private static (int XCm, int ZCm) OffTheLine(int metres)
    {
        var (buoy, next) = (BuoyLine.Buoys[OneBuoy], BuoyLine.Buoys[OneBuoy + 1]);
        var (along, across) = ((double)next.XCm - buoy.XCm, (double)next.ZCm - buoy.ZCm);
        var length = Math.Sqrt((along * along) + (across * across));
        return ((int)Math.Round(buoy.XCm - (across / length * metres * 100)), (int)Math.Round(buoy.ZCm + (along / length * metres * 100)));
    }

    private static IReadOnlyList<GuiItem> Shown(ClientSees sees) => GuiNow.Of(GuiMatch.StateOf(sees), Learned.Nothing, false);

    private static GuiItem Card(ClientSees sees) => Shown(sees).Single(i => i.Kind == GuiKind.Card);
}
