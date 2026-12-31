using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// The screen says what the rules do, and offers nothing that they refuse.
public class GuiTruthTests
{
    private static readonly Carried Torch = new(GearThings.CuttingTorch, GearPlace.None);
    private static readonly Carried Tool = new(GearThings.TestTool, GearPlace.None);
    private static readonly Carried Suit = new(GearThings.TestSuit, GearPlace.None);
    private static readonly Carried Cassette = new(CellThings.Cassette, GearPlace.None);

    // Sixteen crates of 96 g: every slot of a bag is taken.
    private static readonly Carried[] Sixteen = [.. Enumerable.Repeat(new Carried(new CrateRecipe(100, 100, 100, 6, 300, 1), GearPlace.None), 16)];
    private static readonly Carried ToolInHand = Tool with { Place = GearPlace.Tool };
    private static readonly Carried TorchInHand = Torch with { Place = GearPlace.Tool };
    private static readonly SiloHere Lock = new(1, WorkWay.Fast, Silo.Ore);
    private static readonly Countdown LockCounts = new(DisturbanceKind.LockCountdown, 8);

    // I1: the limits hold for what lies in the pack, and so does the figure.
    [Fact]
    public void TheBagsLoadIsWhatLiesInIt()
    {
        var bag = Shown(new() { BagOpen = true, Carried = [Suit with { Place = GearPlace.ChestPlate }, ToolInHand, Cassette, Torch] })[0];
        Assert.Equal(["17.0 of 30 kg, 2 of 16 slots"], bag.Facts);
        Assert.Equal(["empty"], Shown(new() { BagOpen = true, Carried = [ToolInHand] })[0].Facts);
    }

    // I2: a thing the rules would refuse.
    [Fact]
    public void AThingThatDoesNotFitSaysSoWithoutAKey()
    {
        var noSlot = Assert.Single(Shown(new() { Thing = CrateRecipe.First, Carried = Sixteen }));
        Assert.Equal((string.Empty, "The crate does not fit"), (noSlot.Key, noSlot.Title));
        Assert.Equal(["no room, one slot short"], noSlot.Facts);
        Assert.Equal("It needs more room in your backpack. [B] make room.", noSlot.Why);
        var tooHeavy = Assert.Single(Shown(new() { Thing = CrateRecipe.Heavy, Carried = [Torch] }));
        Assert.Equal(["too heavy, 3.5 kg over"], tooHeavy.Facts);
        Assert.Equal("It is too heavy with what you carry. [B] make room.", tooHeavy.Why);
        Assert.Equal("E", Shown(new() { Thing = CrateRecipe.First, Carried = [.. Sixteen.Skip(1), Suit with { Place = GearPlace.ChestPlate }] })[0].Key);
    }

    // Nobody is asked to give up ore, and what no bag takes is not helped by making room.
    [Fact]
    public void OnlyThingsAreAskedToMakeRoom()
    {
        static string? Why(GuiState state) => Assert.Single(Shown(state)).Why;

        Assert.Equal("It is too heavy with what you carry.", Why(new() { Thing = CellThings.Cassette, Ore = 500 }));
        Assert.Equal("It is too heavy with what you carry. [B] make room.", Why(new() { Thing = CellThings.Cassette, Ore = 500, Carried = [Torch] }));
        var forNoBag = new CrateRecipe(1000, 1000, 1000, 30, 300, 1);
        Assert.Equal("It is more than your backpack can hold.", Why(new() { Thing = forNoBag }));
        Assert.Equal("It is more than your backpack can hold.", Why(new() { Thing = forNoBag, Carried = [Torch], Ore = 10 }));
    }

    // Also of a bag that holds more than the rules let in, as one packed before they changed.
    [Fact]
    public void WhatIsLackingIsCountedInSlotsOrKilograms()
    {
        Packed[] bag = [.. Sixteen.Select(c => Packed.Of(c.Recipe))];
        Assert.Null(GuiWords.TooMuch(bag[1..], bag[0]));
        Assert.Equal("no room, one slot short", GuiWords.TooMuch(bag, bag[0]));
        Assert.Equal("no room, 2 slots short", GuiWords.TooMuch([.. bag, bag[0]], bag[0]));
        Assert.Equal("no room, 2 slots short", GuiWords.TooMuch(bag, bag[0], 10));
        Assert.Equal("too heavy, 0.1 kg over", GuiWords.TooMuch(bag, bag[0], 750 - 40));
    }

    [Fact]
    public void AThingThatDoesNotFitDoesNotStandInTheSilosWayOrAComrades()
    {
        var state = new GuiState { Thing = CrateRecipe.First, Carried = [Suit, .. Sixteen.Skip(1)], Silo = new(0, WorkWay.Quiet, Silo.Ore) };
        Assert.Equal("Break the casing", Shown(state)[0].Title);
        Assert.Equal("Give the test suit to Player 2", Shown(state with { Silo = null, Comrade = new(2, ThingKind.Suit) })[0].Title);
    }

    [Fact]
    public void WhileSomethingMovesTheBagDoesNotOfferToMoveMore()
    {
        var state = new GuiState { BagOpen = true, Carried = [Torch, Tool], ChosenSlot = 0, Coming = new(ThingKind.Tool, 3) };
        Assert.Equal((string.Empty, "hands are busy"), Chosen(state));
        Assert.Equal((string.Empty, "done in 3 s"), Chosen(state with { ChosenSlot = 1 }));
        // A thing that goes in no place goes nowhere in the bag alone, and nothing is said of it.
        var cassette = Shown(state with { Carried = [Cassette, Tool] })[^1];
        Assert.Equal(string.Empty, cassette.Key);
        Assert.Equal(["0.00 of 10 kWh", "without this 5.0 kg"], cassette.Facts);

        // Of two of a kind it is told of one, and the other waits.
        var suits = state with { Carried = [Suit, Suit], Coming = new(ThingKind.Suit, 9) { To = GearPlace.ChestPlate } };
        Assert.Equal(("done in 9 s", "hands are busy"), (Chosen(suits).Fact, Chosen(suits with { ChosenSlot = 1 }).Fact));

        (string Key, string Fact) Chosen(GuiState bag) => Shown(bag)[^1] is var line ? (line.Key, line.Facts[0]) : default;
    }

    [Fact]
    public void ASecondSuitIsNotOffered()
    {
        var bag = Shown(new() { BagOpen = true, Carried = [Suit with { Place = GearPlace.ChestPlate }, Suit], ChosenSlot = 0 });
        Assert.Equal((string.Empty, "you wear one already"), (bag[^1].Key, bag[^1].Facts[0]));
    }

    // The tool that leaves the hand needs its room in the pack.
    [Fact]
    public void ASwapThatHasNoRoomIsNotOffered()
    {
        // The bag is full to its last kilogram, and the torch weighs more than the tool that would leave it.
        Carried[] full = [TorchInHand, Tool, Suit];
        var ore = Backpack.RoomForOre([Packed.Of(Tool.Recipe), Packed.Of(Suit.Recipe)], 0);
        var bag = Shown(new() { BagOpen = true, Carried = full, Ore = ore, ChosenSlot = 0 });
        Assert.Equal((string.Empty, "cannot swap tools"), (bag[^1].Key, bag[^1].Facts[0]));
        var silo = Shown(new() { Silo = Lock, Carried = full, Ore = ore })[0];
        Assert.Equal(("E", "Bypass the lock"), (silo.Key, silo.Title));
        Assert.Equal("fast way, cannot swap tools", silo.Aside);
        var countdown = Shown(new() { Countdown = LockCounts, Carried = full, Ore = ore })[0];
        Assert.Equal((string.Empty, "Alarm in 8 s"), (countdown.Key, countdown.Title));
        Assert.Equal(["cannot swap tools"], countdown.Facts);
        Assert.Equal("Wheel", Shown(new() { Countdown = LockCounts, Carried = full, Ore = ore, Silo = Lock with { Working = true } })[0].Key);
    }

    // The way belongs to the one who works the step.
    [Fact]
    public void OnlyTheOneWhoWorksIsToldToRollTheWheel()
    {
        var state = new GuiState { Countdown = LockCounts, Silo = Lock with { Pause = JobPause.OtherHand } };
        Assert.Equal((string.Empty, "You cannot stop it. Warn your comrade.", false), (Shown(state)[0].Key, Shown(state)[0].Why, Shown(state)[0].HasWays));
        var own = Shown(state with { Silo = Lock with { Working = true } })[0];
        Assert.Equal(("Wheel", "Roll down to quiet: it stops", true), (own.Key, own.Action, own.HasWays));
    }

    // Only a swap pauses the work and its countdown, and so does letting go of E: a countdown runs in the step's own time.
    [Fact]
    public void ASwapAndLettingGoMakeTheCountdownWait()
    {
        var works = new GuiState { Countdown = LockCounts, Carried = [ToolInHand], Silo = Lock with { Working = true, SecondsDone = 17 } };
        Assert.Equal("It runs while you hold [E]. Let go, and it waits.", Shown(works)[0].Why);
        var rests = Shown(works with { Silo = Lock with { SecondsDone = 17 } })[0];
        Assert.Equal(("It waits until you work again.", "paused", "Stop the countdown"), (rests.Why, rests.Facts[0], rests.Action));

        // An empty hand takes the tool while the work goes on, and so does the countdown: the player need not let go.
        var packed = Shown(works with { Carried = [Tool] })[0];
        Assert.Equal("Keep holding [E]. Then press [1] again.", packed.Why);

        var swap = works with { Carried = [TorchInHand, Tool], Coming = new(ThingKind.Tool, 3) { Swaps = true } };
        Assert.Equal("Keep holding [E]. It waits while you swap. Then press [1].", Shown(swap)[0].Why);
        Assert.Equal("taking out the breaching tool, 3 s", Shown(swap)[0].Facts[0]);
        var single = works with { Carried = [Tool], Coming = new(ThingKind.Tool, 3) };
        Assert.Equal("Keep holding [E]. Then press [1].", Shown(single)[0].Why);
        (swap, single) = (swap with { Silo = null }, single with { Silo = null });
        Assert.Equal("Work waits meanwhile.", Shown(swap with { Countdown = null })[0].Why);
        Assert.Equal("You can go on meanwhile.", Shown(single with { Countdown = null })[0].Why);
        Assert.Equal("Bypass the lock", Shown(single with { Countdown = null, Silo = Lock with { Working = true } })[0].Title);
        Assert.Equal("Taking out the breaching tool", Shown(swap with { Countdown = null, Silo = Lock })[0].Title);
    }

    // C1: with a comrade at the silo the server gives them the step when they hold for it, so no words say that it waits.
    [Fact]
    public void WithAComradeAtTheSiloNothingPromisesThatTheWorkWaits()
    {
        var silo = Lock with { Working = true, SecondsDone = 17, Party = new(1, 0, true) };
        foreach (var carried in new Carried[][] { [ToolInHand], [Tool], [TorchInHand, Tool], [] })
        {
            foreach (var working in new[] { true, false })
            {
                foreach (var counts in new[] { LockCounts, null })
                {
                    var why = Shown(new() { Countdown = counts, Carried = carried, Silo = silo with { Working = working } })[0].Why!;
                    Assert.DoesNotContain("Let go", why, StringComparison.Ordinal);
                    Assert.DoesNotContain("let go: the work waits", why, StringComparison.Ordinal);
                    Assert.True(!why.Contains("waits", StringComparison.Ordinal) || why.Contains("It waits, unless your comrade takes your step.", StringComparison.Ordinal), why);
                }
            }
        }

        Assert.StartsWith("Keep holding [E], or you can lose the step.", Shown(new() { Countdown = LockCounts, Carried = [ToolInHand], Silo = silo })[0].Why, StringComparison.Ordinal);
        Assert.Equal("If you let go, your comrade can start it over.", Shown(new() { Silo = silo })[0].Why);
        Assert.Equal("You can let go: the work waits.", Shown(new() { Silo = silo with { Party = new(1, 0, false) } })[0].Why);

        // The cell itself: the hand that lets go loses the step to the one that holds, from the start.
        var job = new SiloJob(Silo.Steps, Silo.Before, twoHands: true);
        job.Restore([0, 2]);
        Assert.Equal([(1, 1)], job.Assign([1], [1]));
        Assert.Equal([(2, 1)], job.Assign([2], [2]));
    }

    // What [1] does that letting go does not, asked of the rules: it is the work's own turns that count, and only an
    // answer settles the step.
    [Fact]
    public void TheAnswerStopsTheCountdownForGoodAndLettingGoOnlyPausesIt()
    {
        const int TurnsPerSecond = 10;
        var alarm = Disturbances.ForSilo(1, WorkWay.Fast)!;
        var seconds = Silo.Steps[1].Fast.Seconds;
        var (starts, ends) = (alarm.StartTurn(seconds, TurnsPerSecond), alarm.EndTurn(seconds, TurnsPerSecond));
        Assert.Equal(seconds * TurnsPerSecond / 2, starts);
        Assert.Equal(starts, Disturbances.ForSilo(1, WorkWay.Safe)!.StartTurn(Silo.Steps[1].Safe.Seconds, TurnsPerSecond) * seconds / Silo.Steps[1].Safe.Seconds);
        Assert.Null(Disturbances.ForSilo(1, WorkWay.Quiet));

        var watch = new DisturbanceWatch();
        DisturbanceChange See(int turns) => watch.See(alarm, turns, seconds, TurnsPerSecond);
        Assert.Equal(DisturbanceChange.None, See(starts - 1));
        Assert.Equal(DisturbanceChange.Came, See(starts));
        Assert.All(Enumerable.Repeat(starts, 1000), t => Assert.Equal(DisturbanceChange.None, See(t)));
        Assert.True(watch.Answer(ToolAbility.FreezeTheCounter));
        Assert.Equal(DisturbanceChange.None, See(ends + 1));

        var unanswered = new DisturbanceWatch();
        Assert.Equal(DisturbanceChange.Came, unanswered.See(alarm, starts, seconds, TurnsPerSecond));
        Assert.Equal(DisturbanceChange.WentOff, unanswered.See(alarm, ends, seconds, TurnsPerSecond));
    }

    // The percentage is a share of the damage, and every shot that can be fired hits.
    [Fact]
    public void TheAimIsTheShareOfTheDamage()
    {
        Assert.Equal(
            "Your aim at Player 2. This is the share of full damage your shot does, not the chance to hit.",
            Shown(new() { Target = new(2, 72) })[0].Why);
        Assert.All(Enumerable.Range(0, 101), p => Assert.Equal(AimedShot.MaxDamage * p / 100, AimedShot.Damage(p * SensorLock.Full / 100)));
    }

    [Theory]
    [InlineData(ThingKind.Suit, GearPlace.ChestPlate, "Putting on the test suit")]
    [InlineData(ThingKind.Suit, GearPlace.None, "Putting away the test suit")]
    [InlineData(ThingKind.Torch, GearPlace.Tool, "Taking out the cutting torch")]
    public void EveryMoveHasItsWords(ThingKind kind, GearPlace to, string title)
    {
        var card = Assert.Single(Shown(new() { Coming = new(kind, 7) { To = to } }));
        Assert.Equal((string.Empty, title), (card.Key, card.Title));
        Assert.Equal(["7 s"], card.Facts);
    }

    // I4: the rules bring a disturbance once in a step.
    [Theory]
    [InlineData(DisturbancePhase.Answered)]
    [InlineData(DisturbancePhase.WentOff)]
    public void WhatHasBeenAnsweredOrHasGoneOffIsNotThreatenedAgain(DisturbancePhase phase)
    {
        var ahead = Shown(new() { Silo = Lock })[0];
        Assert.Contains("Halfway, you start its alarm countdown.", ahead.Why, StringComparison.Ordinal);
        Assert.Equal("fast way, no breaching tool", ahead.Aside);
        var settled = Shown(new() { Silo = Lock with { Phase = phase } })[0];
        Assert.DoesNotContain("alarm", settled.Why, StringComparison.Ordinal);
        Assert.Equal("fast way", settled.Aside);
        Assert.Equal("Bypass the lock", Shown(new() { Silo = Lock with { Phase = phase }, Carried = [Tool] })[0].Title);
        Assert.DoesNotContain("jam", Shown(new() { Silo = Lock with { StepsDone = 0, Phase = phase } })[0].Why, StringComparison.Ordinal);
    }

    // I5: true both while the other works and after.
    [Fact]
    public void AStepSomeoneElseHasBegunDoesNotSayThatTheyLeft()
    {
        var card = Shown(new() { Silo = Lock with { BegunByOther = true, SecondsDone = 9 } })[0];
        Assert.StartsWith("Someone else has begun it. If you take over, it starts over.", card.Why, StringComparison.Ordinal);
        Assert.Equal(("starts over", "30 s"), (card.Aside, card.Facts[0]));
    }

    // One is perceived by people as by buoys, and what the other player gets to see is decided by that (Cell.cs), not by
    // the line "sees you": one who stands still in the open is perceived far beyond 10 m, and behind a hill is not.
    [Fact]
    public void AHillIsWhatHelpsAgainstAPlayer()
    {
        Assert.Equal(
            "Get away, and put a hill between you.",
            Shown(new() { Notice = new(NoticedBy.Player, 2, Channels.Light, GuiSide.Left) })[0].Why);
        var heard = new GuiState { Notice = new(NoticedBy.Player, 2, Channels.Sound, GuiSide.Left) };
        Assert.Equal("Creep with [Ctrl], and put a hill between you.", Shown(heard)[0].Why);

        // One who works stands still, and it is the work that is heard, by people as by buoys.
        Assert.Equal("Your work gives you away. Mouse wheel: slower and quieter.", Shown(heard with { Silo = Lock with { Working = true } })[1].Why);
        var still = FootSignature.Of(Pace.Still, GroundKind.Firm, 0);
        const int FiftyMetres = 5000;
        Assert.NotEqual(Channels.None, Perceiving.Perceives(still, FiftyMetres, clearLine: true));
        Assert.Equal(Channels.None, Perceiving.Perceives(still, FiftyMetres, clearLine: false));
        Assert.True(FootSignature.Of(Pace.Creep, GroundKind.Firm, 0).Sound < FootSignature.Of(Pace.Walk, GroundKind.Firm, 0).Sound);
    }

    [Fact]
    public void WhatHelpsAgainstABuoyIsPaceAndAHill()
    {
        Assert.Equal(
            "A buoy is a guard post. Put a hill between you.",
            Shown(new() { Notice = new(NoticedBy.Buoy, 2, Channels.Heat, GuiSide.Left) })[0].Why);
        Assert.Equal(
            "A buoy is a listening post. Creep with [Ctrl], or get behind a hill.",
            Shown(new() { Notice = new(NoticedBy.Buoy, 2, Channels.Sound, GuiSide.Left) })[0].Why);
    }

    // How far a step is heard is told as people hear it, which is farther than any buoy, and by the rules' own answer.
    [Fact]
    public void TheReachToldIsWherePeopleStopNoticing()
    {
        foreach (var conditions in new[] { ChannelPercents.Neutral, Conditions.Of(true, Weather.Clear), Conditions.Of(false, Weather.Rain), Conditions.Of(true, Weather.Fog) })
        {
            foreach (var (step, i) in Silo.Steps.Select((s, i) => (s, i)))
            {
                foreach (var way in WorkWays.Shown)
                {
                    var facts = Shown(new() { Silo = new(i, way, 900), Conditions = conditions })[0].Facts;
                    var told = int.Parse(facts.Single(f => f.EndsWith("m away", StringComparison.Ordinal)).Split(' ')[1], CultureInfo.InvariantCulture) * 100;
                    var work = new ChannelStrengths(0, step.In(way).Sound, step.In(way).Vibration, 0);
                    Assert.NotEqual(Channels.None, Perceiving.Perceives(work, told, true, conditions));
                    Assert.Equal(Channels.None, Perceiving.Perceives(work, told + 101, true, conditions));
                }
            }
        }

        var lockFast = Shown(new() { Silo = Lock })[0].Facts;
        Assert.Contains("heard 60 m away", lockFast);
        Assert.Contains("heard 90 m away", Shown(new() { Silo = Lock, Conditions = Conditions.Of(true, Weather.Clear) })[0].Facts);
    }

    // Nothing the player does is louder than the alarm, so no other advice is given while it sounds.
    [Fact]
    public void WhileTheAlarmSoundsItIsTheAlarmThatGivesOneAway()
    {
        const string Hides = "A hill hides it only from buoys farther than 500 m.";
        var alone = Assert.Single(Shown(new() { AlarmSounds = true }));
        Assert.Equal(
            (GuiKind.Notice, GuiPlace.Danger, "The alarm sounds", "It follows you for up to 60 s. " + Hides),
            (alone.Kind, alone.Place, alone.Title, alone.Why));
        var buoy = new GuiState { AlarmSounds = true, Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Right) };
        Assert.Equal("Your alarm gives you away, for up to 60 s. " + Hides, Assert.Single(Shown(buoy)).Why);
        Assert.Equal("Your alarm gives you away, for up to 60 s. " + Hides, Shown(buoy with { Silo = Lock with { Working = true } })[1].Why);
        Assert.Equal("Put a hill between you.", Shown(buoy with { Notice = buoy.Notice! with { By = Channels.Light } })[0].Why![24..]);
    }

    // The same asked of the rules: behind a hill the alarm is still heard by people half a kilometre away in any weather,
    // and by the valley buoy from the silo. Its advice before, a hill, was untrue.
    [Fact]
    public void AHillDoesNotHideTheAlarm()
    {
        const int HalfAKilometre = 50_000;
        var alarm = WorkSignature.With(FootSignature.Of(Pace.Creep, GroundKind.Firm, 0), Silo.Steps[1].Fast, Disturbances.AlarmSound);
        var fromTheSilo = Math.Abs(Buoy.Test.XCm - Silo.XCm);
        foreach (var night in new[] { false, true })
        {
            foreach (var weather in Enum.GetValues<Weather>())
            {
                var conditions = Conditions.Of(night, weather);
                Assert.True((Perceiving.Perceives(alarm, HalfAKilometre, clearLine: false, conditions) & Channels.Sound) != 0);
                Assert.True((Sensing.Notices(Buoy.Test, alarm, fromTheSilo, clearLine: false, conditions) & Channels.Sound) != 0);
            }
        }

        Assert.True((Perceiving.Perceives(alarm, 2 * HalfAKilometre, clearLine: false) & Channels.Sound) != 0);
    }

    // The distance from which a hill hides it from a buoy is the rules' own, night and day and in any weather.
    [Fact]
    public void AHillHidesTheAlarmFromAFarBuoyAsTheScreenSays()
    {
        var alarm = WorkSignature.With(FootSignature.Of(Pace.Still, GroundKind.Firm, 0), Silo.Steps[1].Fast, Disturbances.AlarmSound);
        foreach (var conditions in Enum.GetValues<Weather>().SelectMany(w => (ChannelPercents[])[Conditions.Of(false, w), Conditions.Of(true, w)]))
        {
            var why = Assert.Single(Shown(new() { AlarmSounds = true, Conditions = conditions })).Why!;
            var told = int.Parse(why.Split(' ')[^2], CultureInfo.InvariantCulture) * 100;
            Assert.True((Sensing.Notices(Buoy.Test, alarm, told, clearLine: false, conditions) & Channels.Sound) != 0);
            Assert.True((Sensing.Notices(Buoy.Test, alarm, told + 100, clearLine: false, conditions) & Channels.Sound) == 0);
            Assert.True((Sensing.Notices(Buoy.Test, alarm, told + 100, clearLine: true, conditions) & Channels.Sound) != 0);
        }
    }

    // While it sounds the work's own noise is not what one is heard by, and the card does not say that it is.
    [Fact]
    public void WhileTheAlarmSoundsTheCardSaysHowFarTheAlarmIsHeard()
    {
        var state = new GuiState { AlarmSounds = true, Silo = Lock with { StepsDone = 2 } };
        Assert.Equal(["30 s", "alarm heard 1000 m"], Shown(state)[0].Facts);
        Assert.Equal(["30 s", "alarm 1000 m"], GuiNow.Of(state, Known(state), false)[0].Facts);
        Assert.All(Silo.Steps, s => Assert.True(s.Fast.Sound < Disturbances.AlarmSound));
    }

    [Fact]
    public void WorkIsHeldAndTheRestIsTapped()
    {
        Assert.True(Shown(new() { Silo = Lock })[0].Hold);
        Assert.True(Shown(new() { Silo = Lock with { Working = true } })[0].Hold);
        Assert.All(
            new GuiState[] { new() { Silo = Lock, Carried = [Tool] }, new() { Thing = CellThings.Pack }, new() { Countdown = LockCounts, Carried = [ToolInHand] }, new() { Silo = Lock with { Pause = JobPause.OtherHand } } },
            s => Assert.False(Shown(s)[0].Hold));
    }

    // I7: the four cases of the review, each after three times of something else about the same thing.
    [Fact]
    public void ASentenceNeverReadIsShownHoweverWellTheThingIsKnown()
    {
        var quiet = new GuiState { Silo = Lock with { Way = WorkWay.Quiet } };
        var held = new GuiState { Countdown = LockCounts, Carried = [ToolInHand] };
        var walking = new GuiState { Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Left) };
        (GuiState Known, GuiState Fresh)[] pairs =
        [
            (quiet, new() { Silo = Lock }),
            (quiet, new() { Silo = Lock with { BegunByOther = true } }),
            (held, new() { Countdown = LockCounts }),
            (walking, walking with { Silo = Lock with { Working = true } }),
        ];
        foreach (var (known, fresh) in pairs)
        {
            var learned = Known(known);
            Assert.All(GuiNow.Of(known, learned, false), i => Assert.Null(i.Why));
            Assert.Contains(GuiNow.Of(fresh, learned, false), i => i.Why is not null);
        }
    }

    // Other numbers in the same sentence are nothing new to read.
    [Fact]
    public void TheSameSentenceWithAnotherNumberIsKnown()
    {
        var learned = Known(new() { Target = new(2, 72) });
        Assert.Null(GuiNow.Of(new() { Target = new(3, 10) }, learned, false)[0].Why);
        Assert.Equal(learned.ToText(), Learned.Read(learned.ToText()).ToText());
    }

    // I8: an open bag does not hide that one is noticed.
    [Fact]
    public void TheOpenBagLetsTheNoticeThrough()
    {
        var state = new GuiState { BagOpen = true, Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Left), Target = new(2, 50) };
        Assert.Equal([GuiKind.Bag, GuiKind.Notice, GuiKind.Marked], Shown(state).Select(i => i.Kind).Distinct());
        Assert.Equal(
            [GuiKind.Countdown, GuiKind.Bag, GuiKind.Notice, GuiKind.Marked],
            Shown(state with { Countdown = LockCounts }).Select(i => i.Kind).Distinct());
    }

    // What the client guards for today.
    [Fact]
    public void WhatHasNoWordsIsNotShownAndNumbersStayInRange()
    {
        Assert.Empty(Shown(new() { Countdown = new(DisturbanceKind.None, 5) }));
        Assert.Empty(Shown(new() { Countdown = new((DisturbanceKind)77, 5) }));
        Assert.Equal("Alarm in 0 s", Shown(new() { Countdown = LockCounts with { SecondsLeft = -5 } })[0].Title);
        Assert.Equal("100 %", Shown(new() { Target = new(2, 1234) })[0].Title);
        Assert.Equal("0 %", Shown(new() { Target = new(2, -3) })[0].Title);
        Assert.Empty(Shown(new() { Silo = new(Silo.Steps.Count, WorkWay.Fast, -1) })[0].Facts);
    }

    [Fact]
    public void WorkOutOfReachOrWithBusyHandsOffersNoKey()
    {
        var far = Shown(new() { Silo = Lock with { Pause = JobPause.OutOfReach } })[0];
        var busy = Shown(new() { Silo = Lock with { Pause = JobPause.HandsBusy } })[0];
        Assert.Equal((string.Empty, "step closer"), (far.Key, far.Facts[0]));
        Assert.Equal((string.Empty, "hands are busy"), (busy.Key, busy.Facts[0]));
    }

    [Fact]
    public void TheDotsSayThatAltShowsMore() =>
        Assert.True(Shown(new() { InHand = GuiWords.Carbine(0, 0) })[0].HasMore);

    // What the wheel does is said as it is in every step.
    [Fact]
    public void SlowerIsQuieterInEveryStep()
    {
        foreach (var step in Silo.Steps)
        {
            Assert.True(step.Quiet.Seconds > step.Safe.Seconds && step.Safe.Seconds > step.Fast.Seconds);
            Assert.True(step.Quiet.Sound < step.Safe.Sound && step.Safe.Sound < step.Fast.Sound);
            Assert.True(step.Quiet.Vibration < step.Safe.Vibration && step.Safe.Vibration < step.Fast.Vibration);
        }
    }

    private static IReadOnlyList<GuiItem> Shown(GuiState state) => GuiNow.Of(state, Learned.Nothing, false);

    private static Learned Known(GuiState state) => GuiNow.LearnedOf(state);
}
