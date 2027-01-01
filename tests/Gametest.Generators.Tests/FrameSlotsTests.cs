using System.Numerics;
using Gametest.Logic;

namespace Gametest.Generators.Tests;

/// <summary>
/// That a frame says which slots it has, and that everything asks it: tried with <see cref="BareFrame"/>, which has four. What this does to those that have all six is nothing: see <see cref="FrameSlotsLockTests"/>.
/// </summary>
public class FrameSlotsTests
{
    private static readonly WeaponFrame Bare = BareFrame.Frame;

    private static readonly WeaponSize Usual = Bare.Range.Usual;

    /// <summary>In every test here, and in no other, the bare frame is one of the library's drafts.</summary>
    public FrameSlotsTests() => BareFrame.AsDraft();

    private static readonly string[] StockLengths = ["stock 200", "stock 0"];

    private static CarbineParts First => CarbineParts.FirstOf(Bare);

    [Fact]
    public void TheTwoFirstFramesHaveAllSix() => Assert.All(CarbineLibrary.AllFrames, frame =>
    {
        Assert.Equal([CarbineSlot.Stock, CarbineSlot.Handguard, CarbineSlot.Sight, CarbineSlot.Muzzle, CarbineSlot.Feed, CarbineSlot.Grip], frame.Slots);
        Assert.Equal(["stock-hook", "handguard-open", "sight-tube", "muzzle-rings", "feed-box", "grip-plain"], frame.Slots.Select(slot => frame.First[slot]));
        Assert.Equal(CarbineLibrary.Standard.All, CarbineParts.FirstOf(frame).All);
        Assert.Null(frame.Takes);
        Assert.All(frame.Slots, slot => Assert.Equal(CarbineLibrary.In(slot), CarbineLibrary.In(frame, slot)));
        Assert.All(frame.Slots, slot => Assert.True(frame.Layout(frame.Range.Usual).Has(slot)));
    });

    /// <summary>In whatever order it tells them they are in the slots' own. Others than all, or all but two, nobody has tried.</summary>
    [Fact]
    public void AFrameHasAStockAndAHandguardOrNeither()
    {
        CarbineSlot[] four = [CarbineSlot.Sight, CarbineSlot.Muzzle, CarbineSlot.Feed, CarbineSlot.Grip];
        Assert.Equal(four, Bare.Slots);
        Assert.Contains("not handguard, sight, muzzle, feed, grip", Assert.Throws<ArgumentException>(() => Bare with { Slots = [CarbineSlot.Handguard, .. four] }).Message, StringComparison.Ordinal);
        Assert.Contains("not sight, muzzle, grip", Assert.Throws<ArgumentException>(() => Bare with { Slots = [.. four.Where(slot => slot != CarbineSlot.Feed)] }).Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => Bare with { Slots = [.. four, CarbineSlot.Grip] });
        Assert.Throws<ArgumentNullException>(() => Bare with { Slots = null! });
    }

    [Fact]
    public void ASlotThatIsNotThereIsNowhere()
    {
        Assert.Equal(["sight-trestle", "muzzle-flush", "feed-test-grip", "grip-plain"], First.Keys);
        Assert.Equal([false, false, true, true, true, true], Enum.GetValues<CarbineSlot>().Select(First.Has));
        var m = Bare.Layout(Usual);
        Assert.All(new[] { CarbineSlot.Stock, CarbineSlot.Handguard }, slot =>
        {
            Assert.False(m.Has(slot));
            Assert.Contains($"no {slot} on this weapon", Assert.Throws<ArgumentException>(() => CarbineJoint.Of(slot, m)).Message, StringComparison.OrdinalIgnoreCase);
            Assert.Empty(CarbineLibrary.In(Bare, slot));
        });
        var bodies = Bare.Assemble(Usual, First).Select(b => b.Name).ToArray();
        Assert.DoesNotContain(bodies, name => name.Contains("stock", StringComparison.Ordinal) || name.Contains("handguard", StringComparison.Ordinal));
        Assert.Contains("grip", bodies);
        Assert.NotEmpty(Bare.WornPlaces(Usual, First));

        // Behind the grip there is no stock to be kept clear of, and ahead of it no magazine: its room is one, from behind the receiver to its front.
        var room = Assert.Single(CarbineJoint.Of(CarbineSlot.Grip, m).Rooms);
        Assert.Equal((m.Receiver, -m.Top + 20), (room.Front, room.High));
        Assert.True(room.Back < -30);

        // The butt is the receiver's rear, and the other hand where the first is, whatever its measures say.
        Assert.Equal((new Point2(0, 0), m.Measures.GripHand, 0), (m.Measures.Butt, m.Measures.SupportHand, m.Stock));
        Assert.All(Enumerable.Range(150, 71), x => Assert.Equal(m.BarrelRadius, m.BarrelRadiusAt(x)));
        // Also where two places between which another barrel narrows would be the same one.
        Assert.Equal(9.5, Bare.Layout(Usual with { BarrelMm = 109 }).BarrelRadiusAt(195));
    }

    /// <summary>Whoever builds something from where a stock or a handguard is, is told that there is none and gets no number.</summary>
    [Fact]
    public void APlaceOnWhatIsNotThereIsNoNumber()
    {
        var m = Bare.Layout(Usual);
        void None(string what, params Func<double>[] asked) => Assert.All(asked, ask => Assert.Contains($"no {what} on this weapon", Assert.Throws<InvalidOperationException>(() => _ = ask()).Message, StringComparison.Ordinal));
        None("handguard", () => m.GuardBack, () => m.GuardFront, () => m.SpineFront, () => m.GuardUnderside(160), () => m.GuardHalf(160), () => m.SpineTop(160), () => m.NarrowsFrom);
        None("stock", () => m.CheekX, () => m.Butt);
        foreach (var (way, what) in new[] { (FeedWay.BehindGrip, "stock"), (FeedWay.Forward, "handguard"), (FeedWay.Top, "handguard") })
        {
            Assert.Contains($"no {what} on this weapon, and so no room for a feed", Assert.Throws<ArgumentException>(() => CarbineJoint.Of(CarbineSlot.Feed, m, way)).Message, StringComparison.Ordinal);
        }
    }

    /// <summary>What a frame has at first is told for every slot, and is something that it takes.</summary>
    [Fact]
    public void AFrameTellsWhatItHasAtFirst()
    {
        var silent = Bare with { First = Bare.First.Where(first => first.Key != CarbineSlot.Feed).ToDictionary() };
        Assert.Contains("the bare frame has a feed, and does not say which part it has there at first", Assert.Throws<ArgumentException>(() => CarbineParts.FirstOf(silent)).Message, StringComparison.Ordinal);
        var other = Bare with { Takes = Bare.Takes!.Where(key => key != "muzzle-flush").ToHashSet() };
        Assert.Contains("the bare frame has the part 'muzzle-flush' at first, and does not take it", Assert.Throws<ArgumentException>(() => CarbineParts.FirstOf(other)).Message, StringComparison.Ordinal);
        // One that is told is not asked about.
        Assert.Equal("muzzle-slim", CarbineParts.StoredOn(other, "muzzle-slim")[CarbineSlot.Muzzle].Key);
    }

    [Theory]
    [InlineData("ask")]
    [InlineData("put")]
    [InlineData("choose")]
    [InlineData("read")]
    [InlineData("read first")]
    [InlineData("fit")]
    [InlineData("build")]
    [InlineData("wear")]
    public void AskingForItIsRefusedInWords(string how)
    {
        var stock = CarbineLibrary.Find("stock-hook");
        Action asked = how switch
        {
            "ask" => () => _ = First[CarbineSlot.Stock],
            "put" => () => First.With(stock),
            "choose" => () => CarbineParts.On(Bare, First.All.Append(stock)),
            "read" => () => CarbineLine.Read("frame-bare, sight-tube, stock-hook"),
            // All the parts of an example that has them.
            "read first" => () => CarbineLine.Read("standard, frame-bare"),
            "fit" => () => throw new FormatException(new CarbineFit(Bare, Usual).WhyNot(CarbineLibrary.Standard)),
            "build" => () => Bare.Assemble(Usual, CarbineLibrary.Standard),
            _ => () => Bare.WornPlaces(Usual, CarbineLibrary.Standard),
        };
        // What is wrong with a line is told as all that is wrong with a line.
        var refused = Assert.Throws(how is "read" or "read first" or "fit" ? typeof(FormatException) : typeof(ArgumentException), asked);
        Assert.Contains("the bare frame has no stock", refused.Message, StringComparison.Ordinal);
    }

    /// <summary>The other way about: four parts are no carbine, and it says which is wanting.</summary>
    [Fact]
    public void AFrameWithAllSixIsNotMadeOfFour()
    {
        const string wanting = "the carbine has a stock, and no part is told for it";
        Assert.Equal(wanting, new CarbineFit(CarbineTarget.Frame, CarbineTarget.Frame.Range.Usual).WhyNot(First));
        Assert.Contains(wanting, Assert.Throws<ArgumentException>(() => CarbineTarget.Frame.Assemble(CarbineTarget.Frame.Range.Usual, First)).Message, StringComparison.Ordinal);
        Assert.Contains("the bare frame has a grip, and no part", Assert.Throws<ArgumentException>(() => CarbineParts.On(Bare, First.All.Take(3))).Message, StringComparison.Ordinal);
        Assert.Contains("one part for each slot, not trestle sight, tube sight", Assert.Throws<ArgumentException>(() => CarbineParts.StoredOn(Bare, "sight-trestle", "sight-tube")).Message, StringComparison.Ordinal);
        // The choice for all six is as strict as it was.
        Assert.Throws<ArgumentException>(() => CarbineParts.Of(First.All));
    }

    [Fact]
    public void AGripThatNeedsAStockIsRefused()
    {
        var fit = new CarbineFit(Bare, Usual);
        Assert.Equal("the thumb-hole grip is one piece with the stock, and the bare frame has no stock", fit.WhyNot(First.With(CarbineLibrary.Find("grip-thumb"))));
        // And a feed that goes into what is not there.
        Assert.Equal("the rear magazine goes into the stock, and the bare frame has no stock", fit.WhyNot(First.With(CarbineLibrary.Find("feed-rear"))));
        Assert.Equal("the top tray goes into the handguard, and the bare frame has no handguard", fit.WhyNot(First.With(CarbineLibrary.Find("feed-tray"))));
    }

    [Fact]
    public void APartThatHasNotBeenTriedOnItDoesNotGoOnIt()
    {
        var fit = new CarbineFit(Bare, Usual);
        Assert.Equal("the telescope does not go on the bare frame", fit.WhyNot(First.With(CarbineLibrary.Find("sight-telescope"))));
        Assert.Contains("the box magazine does not go on the bare frame", Assert.Throws<FormatException>(() => CarbineLine.Read("frame-bare, feed-box")).Message, StringComparison.Ordinal);
        Assert.Equal(["sight-tube", "sight-guarded", "sight-trestle"], CarbineLibrary.In(Bare, CarbineSlot.Sight).Select(p => p.Key));
        Assert.Equal(["feed-test-grip"], CarbineLibrary.In(Bare, CarbineSlot.Feed).Select(p => p.Key));
    }

    [Theory]
    [InlineData("barrel", 0, 61, 62, 120)]
    [InlineData("barrel", 0, 121, 62, 120)]
    [InlineData("barrel's diameter in tenths", 1, 159, 160, 220)]
    [InlineData("barrel's diameter in tenths", 1, 221, 160, 220)]
    [InlineData("receiver", 2, 139, 140, 180)]
    [InlineData("receiver", 2, 181, 140, 180)]
    [InlineData("receiver's height", 3, 35, 36, 48)]
    [InlineData("receiver's height", 3, 49, 36, 48)]
    [InlineData("stock", 4, 1, 0, 0)]
    [InlineData("grip's rake in tenths", 5, 79, 80, 250)]
    [InlineData("grip's rake in tenths", 5, 251, 80, 250)]
    [InlineData("magazine", 6, 99, 100, 150)]
    [InlineData("magazine", 6, 151, 100, 150)]
    [InlineData("sight's height", 7, 29, 30, 45)]
    [InlineData("sight's height", 7, 46, 30, 45)]
    public void ItsSizesHaveLimitsOfTheirOwn(string name, int place, int wrong, int least, int most)
    {
        WeaponSize With(int number) => WeaponSize.Of([.. Usual.Numbers().Select((n, i) => i == place ? number : n)]);
        var refused = Assert.Throws<ArgumentOutOfRangeException>(() => Bare.Layout(With(wrong)));
        Assert.StartsWith($"Without a stock and a handguard a frame's {name} is from {least} to {most}, not {wrong}.", refused.Message, StringComparison.Ordinal);
        Assert.All(new[] { least, most }, number => Assert.NotNull(Bare.Layout(With(number))));
    }

    /// <summary>The same barrel is as much too short for a carbine as it was, in the same words.</summary>
    [Fact]
    public void TheLongWeaponsLimitsAreAsTheyWere()
    {
        var usual = CarbineTarget.Frame.Range.Usual;
        var refused = Assert.Throws<ArgumentOutOfRangeException>(
            () => new CarbineLayout(usual with { BarrelMm = 70 }, CarbineMeasures.Of(CarbineBench.Middle()), WeaponReach.Carbine, CarbineTarget.Places));
        Assert.StartsWith("The parts and the joints are made for long weapons: a frame's barrel is from 280 to 700, not 70.", refused.Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentOutOfRangeException>(() => (usual with { StockMm = 0 }).Checked());
        Assert.Same(usual, usual.Checked());
    }

    [Fact]
    public void AMagazineInTheGripComesOut()
    {
        foreach (var size in WeaponSizes.Some(Bare))
        {
            var (m, fit) = (Bare.Layout(size), new CarbineFit(Bare, size));
            Assert.Null(fit.WhyNot(First));
            // Along the grip's axis, and so far that what was up in the receiver is past the grip's foot.
            var last = BareFrame.Magazine.Feeding!.Removal(m).Steps[^1];
            Assert.Equal(m.Lean.Sin / m.Lean.Cos, last.Ahead / last.Up, 1e-9);
            Assert.True(Math.Sqrt(last.Ahead * last.Ahead + last.Up * last.Up) > 96 + 8);
            // Not where it stops half way.
            Assert.Equal("the test grip magazine does not come free of the bare receiver", fit.WhyNot(First.With(Drawn(BareFrame.Magazine, 5))));
            Assert.Equal("the test grip magazine does not come free of the grip", fit.WhyNot(First.With(Drawn(BareFrame.Magazine, 60))));
        }

        // What is wider than the grip would have to come through its sides. Its key is that of one that has been tried, so that it is the form that is asked about.
        var wide = new CarbineFit(Bare, Usual).WhyNot(First.With(BareFrame.Wide with { Key = BareFrame.Magazine.Key }));
        Assert.Equal("the wide magazine does not come free of the grip", wide);
        Assert.Contains("wide magazine is wider than the grip", new CarbineRules(Bare, Usual).Report(First.With(BareFrame.Wide)), StringComparison.Ordinal);
    }

    /// <summary>The same magazine, drawn only so far down along the grip.</summary>
    private static CarbinePart Drawn(CarbinePart magazine, double far) => CarbinePart.Feed(magazine.Key, magazine.Name, magazine.Build, magazine.Wears, magazine.Feeding! with
    {
        Removal = m => magazine.Feeding!.Removal(m) with { Steps = [new(-far * m.Lean.Sin, -far * m.Lean.Cos, 0)] },
    });

    [Fact]
    public void TheNewWayTakesNoRoomFromTheOthers()
    {
        Assert.Equal([CarbineSlot.Grip], CarbineJoint.SharedBy(FeedWay.InGrip));
        Assert.Equal([CarbineSlot.Grip], BareFrame.Magazine.Shares);
        Assert.Equal(FeedWay.InGrip, Enum.GetValues<FeedWay>()[^1]);
        foreach (var (frame, size) in CarbineLibrary.AllFrames.Append(Bare).SelectMany(frame => WeaponSizes.Some(frame).Select(size => (frame, size))))
        {
            var m = frame.Layout(size);
            var (grip, feed) = (CarbineJoint.Of(CarbineSlot.Grip, m), CarbineJoint.Of(CarbineSlot.Feed, m, FeedWay.InGrip));
            Assert.Equal(grip.Socket, feed.Socket);
            Assert.Equal(grip.Rooms.Select(room => room with { Low = room.Low - 15 }), feed.Rooms);
            foreach (var other in frame.Slots.Where(slot => slot is not (CarbineSlot.Grip or CarbineSlot.Feed)))
            {
                Assert.DoesNotContain(CarbineJoint.Of(other, m).Rooms, room => feed.Rooms.Any(own => Overlap(own, room)));
            }
        }

        static bool Overlap(CarbineBox a, CarbineBox b) => a.Back < b.Front && b.Back < a.Front && a.Low < b.High && b.Low < a.High && a.Left < b.Right && b.Left < a.Right;
    }

    /// <summary>A figure that holds with both hands says no to it in words, and has nothing against a carbine or a rifle.</summary>
    [Fact]
    public void AFigureWithBothHandsOnItIsRefusedInWords()
    {
        Assert.Equal("the figure holds with both hands, and the bare frame is held in one", new CarbineMix(First, CarbineLibrary.Finishes[0]) { Frame = Bare }.WhyNotInBothHands);
        Assert.All(CarbineLibrary.DraftExamples, e => Assert.EndsWith($"the {e.Frame.Name} is held in one", CarbineMix.Of(e).WhyNotInBothHands, StringComparison.Ordinal));
        Assert.All(CarbineLibrary.Examples, e => Assert.Null(CarbineMix.Of(e).WhyNotInBothHands));
    }

    [Fact]
    public void ItIsHeldInOneHand()
    {
        var (m, held) = (Bare.Layout(Usual), new CarbineFit(Bare, Usual).Held(First));
        Assert.Same(WeaponHandling.OneHanded, held);
        Assert.True(held.IsOneHanded);
        var arm = Assert.Single(held.ArmRooms(m));
        Assert.Equal(("the right forearm, aiming,", true), (arm.Name, arm.StaysAtTheGrip));
        var palm = new Vector3(m.Measures.GripHand.X, m.Measures.GripHand.Y, 0);
        Assert.Equal(125, Vector3.Distance(palm, arm.From), 1e-3f);
        Assert.True(arm.From.X < palm.X - 100 && arm.To.X < arm.From.X - 100);
        Assert.Empty(held.RoomsBesideTheStock(m));

        // Not turned either, whatever a part asks for: there is nothing beside it that the arm would go clear of.
        var asks = First.With(CarbineLibrary.Find("grip-thumb"));
        Assert.True(asks.TurnsHand);
        Assert.Same(WeaponHandling.OneHanded, new CarbineFit(Bare, Usual).Held(asks));

        // A carbine is held in both, and has a shoulder behind it.
        var carbine = CarbineTarget.Frame.Layout(CarbineTarget.Frame.Range.Usual);
        Assert.False(WeaponHandling.Usual.IsOneHanded);
        Assert.Equal(
            ["the left hand", "the left forearm, at rest,", "the right forearm, at rest,", "the left forearm, ready,", "the right forearm, ready,", "the left forearm, aiming,", "the right forearm, aiming,", "the right upper arm, at rest,"],
            WeaponHandling.Usual.ArmRooms(carbine).Select(a => a.Name));
        Assert.Equal(["the right forearm, at rest,", "the right upper arm, at rest,"], WeaponHandling.Usual.RoomsBesideTheStock(carbine).Select(a => a.Name));
    }

    public static TheoryData<int> Sizes() => [.. Enumerable.Range(0, WeaponSizes.Some(BareFrame.Frame).Length)];

    /// <summary>Every choice there is on it, by the rules of the long weapons.</summary>
    [Theory]
    [MemberData(nameof(Sizes))]
    public void TheRulesHoldForIt(int place)
    {
        var size = WeaponSizes.Some(Bare)[place];
        var (rules, fit) = (new CarbineRules(Bare, size), new CarbineFit(Bare, size));
        CarbineParts[] choices = [.. CarbineMixes.EveryOn(Bare)];
        Assert.Equal(12, choices.Select(parts => string.Join(' ', parts.Keys)).Distinct().Count());
        Assert.Equal("", string.Join('\n', choices.Select(parts => fit.WhyNot(parts) ?? "").Concat(choices.Select(rules.Report)).Concat(rules.FrameFaults()).Where(fault => fault.Length > 0)));
    }

    /// <summary>The rules ask what a stock's end is else asked for of the receiver, and that the frame and its layout tell the same.</summary>
    [Fact]
    public void TheRulesFindAFrameThatIsNotAsItSays()
    {
        var early = Bare with { Build = (m, parts, finish) => Bare.Build(m, parts, finish).Select(b => b.Name == "bare receiver" ? b with { Mesh = CarbinePlainParts.Box(new(-4, m.Receiver, -m.Top, m.Top - 4, 17)) } : b) };
        Assert.Contains("the receiver's rear is at -4.0 mm and not 0", new CarbineRules(early, Usual).Report(First), StringComparison.Ordinal);
        var other = Bare with { Layout = _ => PlainFrame.Frame.Layout(PlainFrame.Frame.Range.Usual) };
        Assert.Contains(new CarbineRules(other, Usual).FrameFaults(), fault => fault.Contains("one thing of its Stock and its layout another", StringComparison.Ordinal));
    }

    /// <summary>What is in the way of a magazine in the grip is found by the rules as well as by the fit, each in its own way of reckoning.</summary>
    [Fact]
    public void TheRulesFindWhatIsInTheWayUnderTheGrip()
    {
        // Something that hangs under the grip's foot, clear of the magazine where it sits.
        var m = Bare.Layout(Usual);
        var ((x, y), plain) = (m.OnGrip(m.Magazine + 12), CarbineLibrary.Find("grip-plain"));
        TargetPart loop = new("test loop", CarbinePlainParts.Box(new(x - 6, x + 6, y - 2, y + 2, 5)), Treatment.TreatedSteel);
        var hung = First.With(plain with { Build = at => [.. plain.Build(at), loop] });
        Assert.Equal("the plain grip is in the way of the hand that takes out the test grip magazine", new CarbineFit(Bare, Usual).WhyNot(hung));
        Assert.Contains("test loop is in the way of taking out the test grip magazine", new CarbineRules(Bare, Usual).Report(hung), StringComparison.Ordinal);

        // Room that the frame keeps for another slot's part.
        var kept = Bare with { KeptFree = (at, parts) => [.. Bare.KeptFree(at, parts), new("the test room", new(x - 6, x + 6, y - 2, y + 2, 5)) { For = CarbineSlot.Sight }] };
        Assert.Equal("the test room is in the way of the hand that takes out the test grip magazine", new CarbineFit(kept, Usual).WhyNot(First));
        Assert.Contains("the test room is in the way of taking out the test grip magazine", new CarbineRules(kept, Usual).Report(First), StringComparison.Ordinal);

        // A grip whose axis is not in it holds no magazine.
        var ahead = First.With(plain with { Build = at => plain.Build(at).Select(b => b with { Mesh = CarbinePlainParts.Box(new(60, 90, -m.Top - 90, -m.Top + 5, 14)) }) });
        Assert.Contains("the test grip magazine is not in the grip", new CarbineRules(Bare, Usual).Report(ahead), StringComparison.Ordinal);
    }

    [Fact]
    public void ItsLineCanBeReadBack()
    {
        var recipe = CarbineBench.With(CarbineBench.Middle(), Bare.Range, 0, 90);
        foreach (var parts in CarbineMixes.EveryOn(Bare))
        {
            var mix = new CarbineMix(parts, CarbineLibrary.AllFinishes[3]) { Frame = Bare };
            var line = new CarbineLine(mix, recipe, 0.35f, 2).Write();
            Assert.Equal($"own mix: frame-bare, {string.Join(", ", parts.Keys)}, finish-sand, 0.35, copy 2, barrel 90", line);
            var read = CarbineLine.Read(line);
            Assert.Same(Bare, read.Mix.Frame);
            Assert.Equal(parts.All, read.Mix.Parts.All);
            Assert.Equal(Bare.Range.As(recipe), Bare.Range.As(read.Recipe));
            Assert.Equal(line, read.Write());
        }

        // What is not told is as the frame has it at first, and not as the library has it.
        Assert.Equal(["sight-tube", "muzzle-flush", "feed-test-grip", "grip-plain"], CarbineLine.Read("frame-bare, sight-tube").Mix.Parts.Keys);
        Assert.Equal(First.All, CarbineLine.Read("frame-bare").Mix.Parts.All);
        // A name that is not known has to be followed by all, but for the feed and the grip, as on any weapon.
        Assert.Equal(First.All, CarbineLine.Read("weighty: frame-bare, sight-trestle, muzzle-flush").Mix.Parts.All);
        Assert.Contains("does not tell all its parts", Assert.Throws<FormatException>(() => CarbineLine.Read("weighty: frame-bare, muzzle-flush")).Message, StringComparison.Ordinal);
        // A stock's length is asked for as little as a stock is, also when it is nought.
        Assert.All(StockLengths, length =>
            Assert.Contains("cannot be made: the bare frame has no stock", Assert.Throws<FormatException>(() => CarbineLine.Read($"frame-bare, {length}")).Message, StringComparison.Ordinal));
    }

    [Fact]
    public void AMixAtRandomHasItsSlots()
    {
        var state = 20261231u;
        // Knuth's step, so that no two slots go in time with each other.
        int Pick(int n) => (int)((ulong)(state = state * 1664525 + 1013904223) * (ulong)n >> 32);
        var mixes = Enumerable.Range(0, 100).Select(_ => CarbineMix.Random(Pick, Bare, CarbineBench.Middle())).ToArray();
        Assert.All(mixes, mix =>
        {
            Assert.Equal(Bare.Slots, mix.Parts.All.Select(p => p.Slot));
            Assert.All(mix.Parts.Keys, key => Assert.Contains(key, Bare.Takes!));
            Assert.Null(mix.WhyNot(CarbineBench.Middle()));
        });
        // And all of those come.
        Assert.Equal(Bare.Takes!.Order(StringComparer.Ordinal), mixes.SelectMany(mix => mix.Parts.Keys).Distinct().Order(StringComparer.Ordinal));
    }

    [Fact]
    public void ItsMeasuresAreInTheSameColumns()
    {
        var mix = CarbineMix.FirstOf(Bare);
        var told = WeaponMeasures.Of(mix, CarbineBench.Middle());
        Assert.Equal(WeaponMeasures.Header.Split('\t').Length, told.ToLine("bare").Split('\t').Length);
        // The rear of the receiver, as high as it is, though the grip's foot is as far back; and 150 and 70 long.
        Assert.Equal(((-20.0, 20.0), 220), (told.ButtEnds, told.OfTheFrame.OverallLengthMm));
        Assert.StartsWith("bare\t220\t900\t0\t0\t20\t-78\t20\t-78\t75\t54\t150\t", told.ToLine("bare"), StringComparison.Ordinal);
        Assert.Equal(220, told.Box.Front, 1e-3);
        Assert.Equal(CarbineLibrary.Find("sight-tube").EyeRelief, told.EyeRelief);
        Assert.Equal(70, WeaponVoice.Of(mix, CarbineBench.Middle()).BarrelMm);
    }

    [Fact]
    public void ADraftIsFoundButNotAskedForInTheList()
    {
        // It is one, or nothing here says anything.
        Assert.Equal((Bare, BareFrame.Magazine), (Assert.Single(CarbineLibrary.DraftFrames, f => f == Bare), Assert.Single(CarbineLibrary.DraftParts, p => p == BareFrame.Magazine)));
        var example = Assert.Single(CarbineLibrary.DraftExamples, e => e.Name == "bare");

        Assert.Same(Bare, CarbineLibrary.FindFrame("frame-bare"));
        Assert.Same(BareFrame.Magazine, CarbineLibrary.Find("feed-test-grip"));
        Assert.Same(example, CarbineLine.Read("bare").Mix.Example);
        Assert.Same(example, CarbineMix.FirstOf(Bare).Example);
        Assert.Equal([example], CarbineLibrary.ExamplesOf(Bare));
        var read = CarbineLine.Read("bare: muzzle-square, 0.5");
        Assert.Equal((Bare, "sight-tube, muzzle-square, feed-test-grip, grip-plain"), (read.Mix.Frame, string.Join(", ", read.Mix.Parts.Keys)));
        Assert.StartsWith("bare: frame-bare, ", new CarbineLine(CarbineMix.Of(example), CarbineBench.Middle(), null, null).Write(), StringComparison.Ordinal);

        Assert.DoesNotContain(CarbineLibrary.All, CarbineLibrary.DraftParts.Contains);
        Assert.DoesNotContain(Enum.GetValues<CarbineSlot>().SelectMany(CarbineLibrary.In), CarbineLibrary.DraftParts.Contains);
        Assert.DoesNotContain(CarbineLibrary.AllFrames.SelectMany(frame => frame.Slots.SelectMany(slot => CarbineLibrary.In(frame, slot))), CarbineLibrary.DraftParts.Contains);
        Assert.DoesNotContain(CarbineLibrary.AllFrames.Concat(CarbineLibrary.Frames), CarbineLibrary.DraftFrames.Contains);
        Assert.DoesNotContain(CarbineLibrary.Examples.Concat(CarbineLibrary.AllFrames.SelectMany(CarbineLibrary.ExamplesOf)), CarbineLibrary.DraftExamples.Contains);
        Assert.Empty(WeaponList.Missing(WeaponListTests.Listed));
        Assert.Contains("bare", Assert.Throws<FormatException>(() => CarbineLine.Read("family: standard, bare")).Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// What was found out about a part once is kept for the next question, and the line that is looked along goes as high as the sight has it: a part that stands up behind is before a low line and under a high one, whichever of
    /// the two sights it was asked with first.
    /// </summary>
    [Theory]
    [InlineData("sight-irons", "sight-trestle")]
    [InlineData("sight-trestle", "sight-irons")]
    public void WhatWasFoundWithOneSightIsNotSaidOfAnother(params string[] order)
    {
        var fin = CarbinePart.Feed(
            "feed-test-fin", "finned magazine",
            m => [.. BareFrame.Magazine.Build(m), new("fin", CarbinePlainParts.Box(new(4, 9, m.Top - 2, m.Top + 11, 3)), Treatment.PhosphatedSteel)], BareFrame.Magazine.Wears, BareFrame.Magazine.Feeding!);
        var frame = Bare with
        {
            Takes = Bare.Takes!.Concat(["sight-irons", fin.Key]).ToHashSet(),
            KeptFree = (m, parts) => [new("the sight line", new(0, m.Muzzle, parts[CarbineSlot.Sight].SightAxis(m) + 0.5, parts[CarbineSlot.Sight].SightAxis(m) + 8, 4), IsLookedThrough: true)],
        };
        var fit = new CarbineFit(frame, Usual);
        Assert.Equal(
            order.Select(key => key == "sight-irons" ? "the finned magazine is in the way of the sight line" : null),
            order.Select(key => fit.WhyNot(CarbineParts.StoredOn(frame, key).With(fin))));
    }

    /// <summary>
    /// What is made for a hand that holds alone, or has been tried on the pistol alone, is offered where a frame names it and nowhere else, also once it is released: a frame that takes all that is offered is not offered these.
    /// </summary>
    [Fact]
    public void WhatIsThePistolsIsNotOfferedToTheLongWeapons()
    {
        CarbinePart[] released = [.. CarbineLibrary.All, .. CarbineLibrary.DraftParts.Where(p => p != BareFrame.Magazine)];
        string[] own = ["feed-grip", "grip-scales", "sight-irons"];
        Assert.Equal(own, released.Except(CarbineLibrary.All).Select(p => p.Key).Order(StringComparer.Ordinal));
        Assert.All(CarbineLibrary.AllFrames, frame =>
        {
            Assert.All(frame.Slots, slot => Assert.Equal(CarbineLibrary.In(slot), CarbineLibrary.Offered(released, frame, slot)));
            // And whoever asks for one by its name is told.
            var fit = new CarbineFit(frame, frame.Range.Usual);
            Assert.All(own, key => Assert.NotNull(fit.WhyNot(CarbineParts.FirstOf(frame).With(CarbineLibrary.Find(key)))));
            Assert.Equal($"the scaled grip does not go on the {frame.Name}", fit.WhyNot(CarbineParts.FirstOf(frame).With(CarbineLibrary.Find("grip-scales"))));
        });
        var pistol = CarbineLibrary.FindFrame("frame-pistol");
        Assert.Equal(own, pistol.Slots.SelectMany(slot => CarbineLibrary.Offered(released, pistol, slot)).Except(CarbineLibrary.All).Select(p => p.Key).Order(StringComparer.Ordinal));
    }

    /// <summary>The bench shows no slider for the length of what is not there, and all eight where all is.</summary>
    [Fact]
    public void ThereIsNoSliderForAStockThatIsNotThere()
    {
        Assert.Equal(["barrel", "barrel-diameter", "receiver", "receiver-height", "grip-angle", "magazine", "sight-height"], CarbineBench.Sliders.Where(slider => CarbineBench.IsFor(slider, Bare)).Select(s => s.Key));
        Assert.All(CarbineLibrary.AllFrames, frame => Assert.All(CarbineBench.Sliders, slider => Assert.True(CarbineBench.IsFor(slider, frame))));
    }

    /// <summary>What the bench says cannot be moved is what the slider moves nothing of, on every example: the whole weapon is the same at both its ends.</summary>
    [Theory]
    [InlineData("magazine", "feed")]
    [InlineData("sight-height", "sight")]
    public void ASliderThatMovesNothingIsToldOf(string key, string what)
    {
        var slider = CarbineBench.Sliders.Single(s => s.Key == key);
        var place = CarbineBench.Sliders.ToList().IndexOf(slider);
        var heard = new HashSet<bool>();
        foreach (var example in CarbineLibrary.Examples.Concat(CarbineLibrary.DraftExamples.Where(e => e.Frame != Bare)))
        {
            var range = example.Frame.Range;
            var own = CarbineBench.SlidersOf(range)[place];
            string At(int number) => string.Join(' ', example.Frame.Assemble(range.As(CarbineBench.With(CarbineBench.Middle(), range, place, number)), example.Parts).Select(p => MeshAssert.Hash(p.Mesh)));
            var isMoved = At(own.Min) != At(own.Max);
            var fixedBy = CarbineBench.FixedBy(slider, example.Parts);
            Assert.True(isMoved == fixedBy is null, $"{example.Name}: {fixedBy?.Name ?? "nothing"} is said to be fixed, and the slider moves {(isMoved ? "it" : "nothing")}");
            Assert.True(fixedBy is null || fixedBy == example.Parts[what == "feed" ? CarbineSlot.Feed : CarbineSlot.Sight]);
            heard.Add(isMoved);
        }

        Assert.Equal(2, heard.Count);
        Assert.All(CarbineBench.Sliders.Where(s => s.Key is not ("magazine" or "sight-height")), s => Assert.Null(CarbineBench.FixedBy(s, CarbineParts.FirstOf(CarbineLibrary.FindFrame("frame-pistol")))));
    }
}
