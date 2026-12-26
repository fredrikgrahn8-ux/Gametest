using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>
/// That a feed or a grip is on every weapon that it can be on, and that where it cannot be the reason is told. It is asked with parts that only the tests know of, one for each way in;
/// whether what is said to fit really does is asked of <see cref="CarbineRules"/> with all the other parts, in <see cref="CarbinePartsTests"/> and <see cref="WeaponFrameTests"/>.
/// </summary>
public class CarbineFitTests
{
    private static readonly WeaponFrame Carbine = CarbineTarget.Frame;

    private static readonly WeaponFrame Rifle = CarbineLibrary.FindFrame("frame-rifle");

    private static string? WhyNot(WeaponFrame frame, WeaponSize size, params CarbinePart[] parts) =>
        new CarbineFit(frame, size).WhyNot(parts.Aggregate(CarbineLibrary.Standard, (all, part) => all.With(part)));

    [Fact]
    public void WhatEachFrameHasOfItsOwnFitsInEverySize() => Assert.All(
        from frame in CarbineLibrary.AllFrames.Append(PlainFrame.Frame) from size in WeaponSizes.All(frame) select (frame, size), asked => Assert.Null(WhyNot(asked.frame, asked.size)));

    public static TheoryData<string> Feeds() => [.. CarbinePlainFeeds.Feeds.Where(f => f != CarbinePlainFeeds.Behind).Select(f => f.Key)];

    [Theory]
    [MemberData(nameof(Feeds))]
    public void AFeedFitsEveryPartOnEveryFrameButWhatIsInItsWay(string key)
    {
        var feed = CarbinePlainFeeds.Feeds.Single(f => f.Key == key);
        foreach (var frame in CarbineLibrary.AllFrames.Append(PlainFrame.Frame))
        {
            var fit = new CarbineFit(frame, frame.Range.Usual);
            foreach (var other in Enum.GetValues<CarbineSlot>().Where(slot => slot != CarbineSlot.Feed).SelectMany(CarbineMixes.In))
            {
                // The one on the top lies where the telescope is, and all the others leave it room.
                var asked = feed == CarbinePlainFeeds.Top && other.Key == "sight-telescope" ? "the telescope is in the way of the test top feed" : null;
                Assert.Equal(asked, fit.WhyNot(CarbineMixes.With(other).With(feed)));
            }
        }
    }

    [Fact]
    public void WhereAPartCannotBeTheReasonIsTold()
    {
        var usual = Carbine.Range.Usual;
        // By the measures: a sight that is set low, and a barrel so short that the forearm comes near.
        Assert.Equal("the test top feed is in the way of the sight line", WhyNot(Carbine, usual with { SightHeightMm = 30 }, CarbinePlainFeeds.Top));
        Assert.Equal(
            "the left forearm, at rest, is in the way of the test side feed",
            WhyNot(Carbine, new(280, 160, 220, 50, 200, 100, 120, 30), CarbinePlainFeeds.Side));

        // By the frame, and by another part, where the forms do not show it.
        Assert.Equal(
            "the bolt is pulled back by hand, and goes only 84 mm: too short to fetch a cartridge from behind the grip", WhyNot(Rifle, Rifle.Range.Usual, CarbinePlainFeeds.Behind));
        Assert.Equal("the test bow is one piece with the stock, and the hook stock has nothing for it to run into", WhyNot(Carbine, usual, CarbinePlainFeeds.Joined));
    }

    /// <summary>One feed at a time that is moved, or taken out another way, into each thing that has to be free.</summary>
    [Theory]
    [InlineData(-10, 0, 0, "the test cell is in the way of the finger in the guard")]
    [InlineData(-60, 0, 0, "the test cell is in the way of the trigger hand")]
    [InlineData(0, 45, 40, "the test strips is in the way of the charging handle and its way back")]
    [InlineData(155, 0, 0, "the left hand is in the way of the test tube")]
    public void AFeedThatIsWhereSomethingElseHasToBeIsTold(double ahead, double up, double right, string reason)
    {
        var feed = CarbinePlainFeeds.Feeds.Single(f => reason.Contains(f.Name, StringComparison.Ordinal));
        var by = new Vector3((float)ahead, (float)up, (float)right) / 1000;
        var moved = feed with
        {
            // Not called the well, which is where the hand is on the shortest receiver.
            Build = m => feed.Build(m).Select(b => b with
            {
                Name = $"moved {b.Name}",
                Mesh = b.Mesh with { Positions = [.. MeshAssert.Positions(b.Mesh).SelectMany(p => new[] { p.X + by.X, p.Y + by.Y, p.Z + by.Z })] },
            }),
        };
        Assert.Equal(reason, WhyNot(Carbine, Carbine.Range.Usual, moved));
    }

    [Theory]
    [InlineData(-90, 0, "the trigger hand is in the way of taking out the long box")]
    [InlineData(0, 90, "the seam is in the way of taking out the long box")]
    public void AFeedThatIsTakenOutThroughSomethingIsTold(double ahead, double up, string reason)
    {
        var own = CarbineLibrary.Default(CarbineSlot.Feed);
        var feed = CarbinePart.Feed("x", "long box", own.Build, own.Wears, own.Feeding! with
        {
            // First down out of the well.
            Removal = m => own.Feeding!.Removal(m) is var usual ? usual with { Steps = up > 0 ? [new(ahead, up, 0)] : [new(0, -60, 0), new(ahead, -60, 0)] } : null!,
        });
        Assert.Equal(reason, WhyNot(Carbine, Carbine.Range.Usual, feed));
    }

    /// <summary>The bench finds what a builder has forgotten, and not only the tests.</summary>
    [Theory]
    [InlineData("back along the stock", "the hook stock is in the way of taking out the test side feed")]
    [InlineData("not at all", "the test side feed does not come free of the test collar")]
    [InlineData("a little", "the test side feed does not come free of the test collar")]
    [InlineData("misspelt", "the test side feed has no test side bx to take out")]
    public void AFeedThatDoesNotComeOutIsTold(string how, string reason)
    {
        var side = CarbinePlainFeeds.Side;
        FeedStep[] steps = how switch
        {
            "back along the stock" => [new(0, 14, -30), new(-330, 14, -30), new(-330, 14, 60)],
            "not at all" => [],
            "a little" => [new(0, 1, -3)],
            _ => [new(0, 14, -30)],
        };
        var feeding = side.Feeding! with { Removal = m => side.Feeding!.Removal(m) with { Steps = steps }, Moves = how == "misspelt" ? ["test side bx"] : side.Feeding.Moves };
        var feed = CarbinePart.Feed("x", side.Name, side.Build, side.Wears, feeding);
        Assert.Equal(reason, WhyNot(Carbine, Carbine.Range.Usual, feed));
    }

    /// <summary>With the wrist further out there is room for what is behind the grip, and for a grip that is one with the stock; but not for both.</summary>
    [Fact]
    public void WhatIsBehindTheGripFitsWithTheHandTurned()
    {
        var fit = new CarbineFit(Carbine, Carbine.Range.Usual);
        var rules = new CarbineRules(Carbine, Carbine.Range.Usual);
        foreach (var parts in CarbineMixes.In(CarbineSlot.Stock).SelectMany(stock => new[] { CarbinePlainFeeds.Behind, CarbinePlainFeeds.Joined }.Select(part => CarbineLibrary.Standard.With(stock).With(part))))
        {
            var fits = parts.Feeding.Way == FeedWay.BehindGrip || parts[CarbineSlot.Stock].JoinsGrip;
            Assert.Equal(fits, fit.WhyNot(parts) is null);
            Assert.True(!fits || rules.Report(parts).Length == 0, rules.Report(parts));
        }

        Assert.Equal(
            "the test bow is in the way of the test rear feed",
            fit.WhyNot(CarbineParts.Stored("stock-wooden").With(CarbinePlainFeeds.Behind).With(CarbinePlainFeeds.Joined)));
    }

    /// <summary>What is refused for its form breaks one of the rules, which reckon in another way: nothing is refused that could have been. They know nothing of the hand that takes a feed out.</summary>
    [Fact]
    public void WhatIsRefusedReallyIsInTheWay()
    {
        var asked = CarbineMixes.Ends.Where((_, i) => i % 9 == 0).SelectMany(recipe => CarbinePlainFeeds.Feeds.Select(feed => (Size: WeaponSize.Of(recipe), Parts: CarbineLibrary.Standard.With(feed))))
            .Append((Size: Carbine.Range.Usual, Parts: CarbineLibrary.Standard.With(CarbinePlainFeeds.Top).With(CarbineLibrary.Find("sight-telescope")))).ToArray();
        var refused = asked.AsParallel().Where(a => new CarbineFit(Carbine, a.Size).WhyNot(a.Parts) is { } why && !why.Contains("the hand that takes out", StringComparison.Ordinal)).ToArray();
        Assert.True(refused.Length > 15);
        Assert.All(refused, a => Assert.NotEqual("", new CarbineRules(Carbine, a.Size).Report(a.Parts)));
    }

    [Fact]
    public void WithoutAPortThereIsNoBoltAndNothingIsThrownOutOrDirtiedByIt()
    {
        string[] gone = ["bolt", "charging handle", "bolt claw", "bolt rod", "bolt handle", "bolt stop"];
        foreach (var frame in CarbineLibrary.AllFrames)
        {
            var (size, parts) = (frame.Range.Usual, CarbineLibrary.Standard.With(CarbinePlainFeeds.Cell));
            var (before, now) = (frame.Assemble(size, CarbineLibrary.Standard), frame.Assemble(size, parts));
            Assert.Equal(before.Where(b => gone.Contains(b.Name)).Select(b => b.Name).Append("magazine catch").Order(), before.Select(b => b.Name).Except(now.Select(b => b.Name)).Except(["magazine", "base plate"]).Order());
            Assert.DoesNotContain(frame.WornPlaces(size, parts), w => w.Cause == WearCause.PowderGas && w.Name == "port");
            Assert.DoesNotContain(frame.WornPlaces(size, parts), w => gone.Contains(w.Name) || w.Name is "port edge" or "case wedge" or "slot");
            var m = frame.Layout(size);
            Assert.DoesNotContain(frame.KeptFree(m, parts), s => s.Name.Contains("port", StringComparison.Ordinal) || s.Name.Contains("handle", StringComparison.Ordinal));

            // Where the bolt was seen from the right it is smooth, and as far out as the side.
            var receiver = new MeshGeometry.Solid(now.Single(b => b.Name is "upper receiver" or "receiver").Mesh);
            for (var x = m.Places.FeedX - 25; x < m.Places.FeedX + 30; x += 6)
            {
                var way = MeshGeometry.Crossings(receiver, new Vector3((float)x, 0.4f, 1000) / 1000, -Vector3.UnitZ);
                Assert.InRange(1000 - 1000 * way[0], 20.5, 24);
            }
        }
    }

    [Fact]
    public void WhereTheFeedIsElsewhereTheHoleIsCoveredAndTheGuardGoesUpToTheReceiver()
    {
        foreach (var (frame, size) in CarbineLibrary.AllFrames.SelectMany(frame => WeaponSizes.Some(frame).Select(size => (frame, size))))
        {
            var bodies = frame.Assemble(size, CarbineLibrary.Standard.With(CarbinePlainFeeds.Side)).ToDictionary(b => b.Name, b => new MeshGeometry.Solid(b.Mesh));
            Assert.DoesNotContain("magazine well", bodies.Keys);
            Assert.DoesNotContain("magazine catch", bodies.Keys);
            var under = bodies.TryGetValue("lower receiver", out var lower) ? lower : bodies["chassis"];
            Assert.True(MeshGeometry.Meet(bodies["trigger guard"], under), $"the guard hangs free: {size}");
            Assert.InRange((under.Box.Min.Y - bodies["well cover"].Box.Min.Y) * 1000, 2, 4);
        }
    }

    /// <summary>Whatever is drawn, among parts of which many cannot be together.</summary>
    [Fact]
    public void ARandomMixIsAlwaysOneThatCanBe()
    {
        foreach (var frame in CarbineLibrary.AllFrames)
        {
            var recipe = CarbineBench.With(CarbineBench.Middle(), "sight-height", 34);
            var fit = new CarbineFit(frame, frame.Range.As(recipe));
            var turn = 0;
            var mixes = Enumerable.Range(0, 120).Select(_ => CarbineMix.Random(count => (turn += 7) % count, frame, recipe, CarbineMixes.In)).ToArray();
            Assert.All(mixes, mix => Assert.Null(fit.WhyNot(mix.Parts)));
            Assert.All(mixes, mix => Assert.Same(frame, mix.Frame));
            Assert.Contains(mixes, mix => mix.Parts[CarbineSlot.Feed] == CarbinePlainFeeds.Side);
        }
    }

    [Fact]
    public void AFeedIsFollowedCloselyAllTheWayOut()
    {
        var removal = new FeedRemoval(Vector3.Zero, [new(0, 0, 0, -20), new(0, -50, 0, -20)]) { Hinge = new(100, 0, 0) };
        var way = removal.Places().Select(to => to(new Vector3(0.2f, 0, 0))).ToArray();
        Assert.Equal(new Vector3(0.2f, 0, 0), way[0]);
        Assert.All(way.Zip(way.Skip(1)), step => Assert.InRange(Vector3.Distance(step.First, step.Second), 0.001f, 0.0125f));
        // With its front end down about the hinge, and then straight down.
        var (sin, cos) = MathF.SinCos(MathF.PI / 9);
        Assert.Equal(0, Vector3.Distance(new Vector3(0.1f + 0.1f * cos, -0.1f * sin - 0.05f, 0), way[^1]), 1e-6f);
    }

    [Fact]
    public void TheHandIsTurnedForAPartThatAsksForIt()
    {
        Assert.False(CarbineLibrary.Standard.TurnsHand);
        Assert.True(CarbineLibrary.Standard.With(CarbinePlainFeeds.Behind).TurnsHand);
        foreach (var usual in CarbineLibrary.AllFrames.Select(f => f.Handling))
        {
            var turned = usual.Turned();
            Assert.InRange((turned.WristOut - usual.WristOut) * 180 / Math.PI, 33, 36);
            Assert.Equal(usual.Arms.Select(p => (p.Name, p.Turned)), turned.Arms.Select(p => (p.Name, p.Usual)));
            // How the body leans, how the palm lies on the grip and how the muzzle is kept off the knee are the weapon's own as before.
            Assert.Equal(
                (usual.GripLower, usual.FingersUp, usual.LeansMore, usual.ButtIn, usual.MuzzleRaised, usual.HeadFurther),
                (turned.GripLower, turned.FingersUp, turned.LeansMore, turned.ButtIn, turned.MuzzleRaised, turned.HeadFurther));
        }
    }

    /// <summary>
    /// The arm goes past the stock and not through it, however the weapon is held at rest. With the butt out at the side of the arm, as it once was, the forearm came to the grip from the right and the upper arm went
    /// through the stock to it: that is refused, and in words.
    /// </summary>
    [Fact]
    public void TheStockIsAskedAboutTheArmThatGoesPastIt()
    {
        foreach (var (frame, size) in CarbineLibrary.AllFrames.SelectMany(frame => WeaponSizes.Some(frame).Select(size => (frame, size))))
        {
            var fit = new CarbineFit(frame, size);
            Assert.All(CarbineLibrary.In(CarbineSlot.Stock), stock => Assert.DoesNotContain("arm", fit.WhyNot(CarbineLibrary.Standard.With(stock)) ?? "", StringComparison.Ordinal));
            Assert.All(CarbineLibrary.In(CarbineSlot.Stock).Where(s => s.JoinsGrip), stock => Assert.DoesNotContain("arm", fit.WhyNot(CarbineParts.Stored(stock.Key, "grip-thumb")) ?? "", StringComparison.Ordinal));
        }

        var across = Carbine with
        {
            Handling = WeaponHandling.Usual with
            {
                Arms = [.. WeaponHandling.Usual.Arms.Select((pose, i) => i == 0 ? pose with { Turned = pose.Turned with { RightElbow = new(-307, 9, 103), RightShoulder = new(-280, 150, -110) } } : pose)],
            },
        };
        Assert.Equal("the right upper arm, at rest, is in the way of the wooden stock", WhyNot(across, across.Range.Usual, CarbineLibrary.Find("stock-wooden"), CarbineLibrary.Find("grip-thumb")));
    }

    /// <summary>Nothing asks for it here, but as the weapon is held usually the arm is where the side magazine is on a short carbine; and a weapon that is held well already is held as before.</summary>
    [Fact]
    public void TheHandIsTurnedAlsoWhereThatFreesAnArm()
    {
        var side = CarbineLibrary.Standard.With(CarbineLibrary.Find("feed-side"));
        var (usual, shorter) = (Carbine.Range.Usual, Carbine.Range.Usual with { BarrelMm = 290 });
        Assert.False(new CarbineFit(Carbine, usual).Held(side).IsTurned);
        Assert.True(new CarbineFit(Carbine, shorter).Held(side).IsTurned);
        Assert.Null(new CarbineFit(Carbine, shorter).WhyNot(side));
        // Not where it frees none: then it is the hold that everybody knows that is told of.
        var strips = CarbineLibrary.Standard.With(CarbineLibrary.Find("feed-strips"));
        Assert.False(new CarbineFit(Carbine, shorter).Held(strips).IsTurned);
        Assert.Equal("the left forearm, ready, is in the way of the strip feed", new CarbineFit(Carbine, shorter).WhyNot(strips));
        foreach (var (frame, size) in CarbineLibrary.AllFrames.SelectMany(frame => WeaponSizes.Some(frame).Select(size => (frame, size))))
        {
            Assert.Same(frame.Handling, new CarbineFit(frame, size).Held(CarbineLibrary.Standard));
        }
    }

    [Fact]
    public void AFormIsMetWhereItsFacesCrossAndWhereItIsInsideAnother()
    {
        var box = SolidForm.Of(new CarbineBox(0, 100, 0, 40, 20));
        SolidForm At(double x, double y) => SolidForm.Of(new CarbineBox(x, x + 10, y, y + 10, 5));
        Assert.True(box.Meets(At(95, 20)));
        Assert.True(box.Meets(At(50, 20)));
        Assert.True(At(50, 20).Meets(box));
        Assert.False(box.Meets(At(101, 20)));
        Assert.False(box.Meets(At(50, 41)));
        // Its box is met, but not itself.
        var rod = SolidForm.Rod(new(-60, 0, 0), new(60, 120, 0), 10);
        Assert.False(rod.Meets(At(-50, 90)));
        Assert.True(rod.Meets(At(-5, 55)));
        Assert.True(rod.Moved(p => p + new Vector3(0, 0.05f, 0)).Meets(At(-50, 60)));
    }

    [Fact]
    public void ANullIsRefused()
    {
        var fit = new CarbineFit(Carbine, Carbine.Range.Usual);
        Assert.Throws<ArgumentNullException>(() => fit.WhyNot(null!));
        Assert.Throws<ArgumentNullException>(() => new CarbineFit(null!, Carbine.Range.Usual));
        Assert.Throws<ArgumentNullException>(() => new CarbineFit(Carbine, null!));
        Assert.Throws<ArgumentNullException>(() => CarbinePart.Feed("x", "x", _ => [], _ => [], null!));
        Assert.Throws<ArgumentNullException>(() => CarbineLibrary.AllFinishes[0].On(null!));
        Assert.Throws<ArgumentNullException>(() => WeaponHandling.Usual.ArmRooms(null!).ToArray());
    }
}
