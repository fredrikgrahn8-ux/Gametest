using Gametest.Logic;

namespace Gametest.Generators.Tests;

public class CarbineMixTests
{
    private static CarbineMix Standard => CarbineMix.Of(CarbineLibrary.Examples[0]);

    private static CarbineRecipe Middle => CarbineBench.Middle();

    private static string Written(CarbineMix mix, float condition, int copy) => new CarbineLine(mix, Middle, condition, copy).Write();

    [Fact]
    public void AnExampleIsKnownAgainAndOneChangeMakesItAMixOfOnesOwn()
    {
        Assert.All(CarbineLibrary.Examples, e => Assert.Same(e, CarbineMix.Of(e).Example));
        foreach (var slot in Enum.GetValues<CarbineSlot>().Where(slot => CarbineLibrary.In(slot).Count > 1))
        {
            var other = CarbineLibrary.In(slot).First(p => p != Standard.Parts[slot]);
            var mixed = Standard with { Parts = Standard.Parts.With(other) };
            Assert.Null(mixed.Example);
            // And changed back it is the example again, though its list of parts is another object.
            Assert.Same(CarbineLibrary.Examples[0], (mixed with { Parts = mixed.Parts.With(CarbineLibrary.Standard[slot]) }).Example);
        }

        Assert.Null((Standard with { Finish = CarbineLibrary.Finishes[^1] }).Example);
    }

    [Fact]
    public void TheLineSaysWhatItIsMadeOfByKeysThatNeverChange()
    {
        var heavy = CarbineMix.Of(CarbineLibrary.Examples.Single(e => e.Name == "heavy"));
        Assert.Equal(
            "heavy: stock-solid, handguard-ribbed, sight-guarded, muzzle-square, feed-drum, grip-guarded, finish-dark-grey, 0.35", Written(heavy, 0.35f, 1));
        Assert.Equal(
            "heavy: stock-solid, handguard-ribbed, sight-guarded, muzzle-square, feed-drum, grip-guarded, finish-dark-grey, 1.00, copy 7", Written(heavy, 1, 7));
        Assert.Equal(
            "own mix: stock-solid, handguard-ribbed, sight-guarded, muzzle-square, feed-drum, grip-guarded, finish-sand, 0.00",
            Written(heavy with { Finish = CarbineLibrary.FindFinish("finish-sand") }, 0, 1));
    }

    [Fact]
    public void TheLineSaysWhichSlidersDoNotStandInTheMiddle()
    {
        var recipe = CarbineBench.With(CarbineBench.With(CarbineBench.With(Middle, "barrel", 440), "barrel-diameter", 215), "grip-angle", 220);
        var line = new CarbineLine(Standard, recipe, 0.35f, 1).Write();
        Assert.EndsWith(", finish-green, 0.35, barrel 440, barrel-diameter 21.5, grip-angle 22", line, StringComparison.Ordinal);
        Assert.Equal(recipe, CarbineLine.Read(line).Recipe);
        Assert.Equal(Middle, CarbineLine.Read(Written(Standard, 0.35f, 1)).Recipe);
        Assert.All(CarbineMixes.Every, r => Assert.Equal(
            CarbineBench.Sliders.Aggregate(Middle, (all, slider) => CarbineBench.With(all, slider.Key, CarbineBench.ValueOf(r, slider.Key))),
            CarbineLine.Read(new CarbineLine(Standard, r, 0.1f, 3).Write()).Recipe));
    }

    [Fact]
    public void ALineThatWasWrittenDownGivesTheSameCarbineBack()
    {
        // Every two parts that can be together on one of the weapons, in one finish after the other.
        var asked = CarbineLibrary.AllFrames.SelectMany(frame => CarbineMixes.EveryPairThatFits(new CarbineFit(frame, frame.Range.Usual)).Where(p => p.All.All(CarbineLibrary.All.Contains))
            .Select(parts => (frame, parts))).ToArray();
        foreach (var finish in CarbineLibrary.AllFinishes)
        {
            foreach (var (frame, parts) in asked)
            {
                var mix = new CarbineMix(parts, finish) { Frame = frame };
                var read = CarbineLine.Read(Written(mix, 0.65f, 12));
                Assert.Equal(parts.Keys, read.Mix.Parts.Keys);
                Assert.Same(frame, read.Mix.Frame);
                Assert.Same(finish, read.Mix.Finish);
                Assert.Equal(0.65f, read.Condition!.Value, 1e-6f);
                Assert.Equal(12, read.Copy);
                Assert.False(read.IsFamily);
            }
        }
    }

    [Fact]
    public void ALineFromBeforeTheKeysWithTheFinishsNameIsStillRead() => Assert.All(CarbineLibrary.AllFinishes, finish =>
    {
        // Its name may have changed since, and the parts are then all that is known of it.
        var read = CarbineLine.Read($"weighty: stock-solid, handguard-ribbed, sight-guarded, muzzle-square, {finish.Name}, 0.35");
        Assert.Same(finish, read.Mix.Finish);
        Assert.Equal("stock-solid", read.Mix.Parts[CarbineSlot.Stock].Key);
    });

    [Theory]
    [InlineData("heavy")]
    [InlineData("heavy: 0.65")]
    [InlineData("heavy, 0.65")]
    [InlineData(" `heavy: 0.65, ` ")]
    public void AnExamplesNameIsThatExample(string line) => Assert.Equal("heavy", CarbineLine.Read(line).Mix.Example?.Name);

    [Fact]
    public void WhatFollowsAnExamplesNameChangesIt()
    {
        var read = CarbineLine.Read("heavy: stock-wooden, 0.65, barrel 300");
        Assert.Equal(["stock-wooden", "handguard-ribbed", "sight-guarded", "muzzle-square", "feed-drum", "grip-guarded"], read.Mix.Parts.Keys);
        Assert.Equal("finish-dark-grey", read.Mix.Finish.Key);
        Assert.Equal(300, read.Recipe.BarrelMm);
        Assert.Null(read.Copy);
    }

    /// <summary>
    /// The examples have got feeds and grips since the first lines were written. A line that told all there was to tell then means what it did, name and all; one that says a feed or a grip, or less than all, is about
    /// the example as it is now.
    /// </summary>
    [Theory]
    [InlineData("heavy: stock-solid, handguard-ribbed, sight-guarded, muzzle-square, finish-dark-grey, 0.35", "feed-box", "grip-plain")]
    [InlineData("hunter's: frame-rifle, stock-wooden, handguard-wooden, sight-telescope, muzzle-slim, finish-sand, 0.35", "feed-box", "grip-plain")]
    [InlineData("heavy: stock-solid, handguard-ribbed, sight-guarded, muzzle-square, feed-rack, finish-dark-grey", "feed-rack", "grip-guarded")]
    [InlineData("heavy, 0.65", "feed-drum", "grip-guarded")]
    [InlineData("standard", "feed-box", "grip-plain")]
    public void AnOlderLineMeansWhatItDid(string line, string feed, string grip)
    {
        var parts = CarbineLine.Read(line).Mix.Parts;
        Assert.Equal((feed, grip), (parts[CarbineSlot.Feed].Key, parts[CarbineSlot.Grip].Key));
    }

    [Fact]
    public void ALineWithoutANameMaySayLessAndInAnyOrder()
    {
        var read = CarbineLine.Read(" finish-sand ,  stock-wooden");
        Assert.Equal("stock-wooden", read.Mix.Parts[CarbineSlot.Stock].Key);
        Assert.Equal(CarbineLibrary.Default(CarbineSlot.Sight), read.Mix.Parts[CarbineSlot.Sight]);
        Assert.Equal("finish-sand", read.Mix.Finish.Key);
        Assert.Null(read.Condition);
        Assert.Same(CarbineLibrary.Finishes[0], CarbineLine.Read("muzzle-slim").Mix.Finish);
    }

    [Fact]
    public void TheFamilyHasALineOfItsOwn()
    {
        var recipe = CarbineBench.With(Middle, "stock", 210);
        var line = new CarbineLine(Standard, recipe, 1, 3, IsFamily: true).Write();
        Assert.Equal($"family: {string.Join(", ", CarbineLibrary.Examples.Select(e => e.Name))}, 1.00, copy 3, stock 210", line);
        var read = CarbineLine.Read(line);
        Assert.True(read.IsFamily);
        Assert.Equal(1f, read.Condition!.Value, 1e-6f);
        Assert.Equal((3, recipe), (read.Copy, read.Recipe));
        Assert.True(CarbineLine.Read("family").IsFamily);
    }

    [Theory]
    [InlineData("", "names no example and no part")]
    [InlineData("0.65", "names no example and no part")]
    [InlineData("sand, 0.65", "names no example and no part")]
    [InlineData("own mix: 0.65", "does not tell all its parts")]
    [InlineData("weighty: stock-solid", "does not tell all its parts")]
    [InlineData("stock-golden", "stock-golden")]
    [InlineData("stock-hook, stock-solid", "told before")]
    [InlineData("stock-hook, sand, green", "told before")]
    [InlineData("stock-hook, 1.5", "from 0 to 1")]
    [InlineData("stock-hook, NaN", "from 0 to 1")]
    [InlineData("stock-hook, 0,65", "has a point")]
    [InlineData("stock-hook, 0,1", "decimal comma")]
    [InlineData("stock-hook, copy many", "copy many")]
    [InlineData("stock-hook, copy 70000", "copy 70000")]
    [InlineData("stock-hook, copy 2, copy 3", "told before")]
    [InlineData("stock-hook, barrel 900", "from 280 to 440 mm")]
    [InlineData("stock-hook, barrel 300.5", "barrel length")]
    [InlineData("stock-hook, barrel 300, barrel 310", "told before")]
    [InlineData("family: standard, weighty", "weighty")]
    [InlineData("family: stock-hook", "stock-hook")]
    // Each word is known, but on so short a carbine the arm is where the magazine is.
    [InlineData("smooth: sight-telescope, feed-tray", "cannot be made: the telescope is in the way of the top tray")]
    [InlineData("frame-rifle, feed-tray, sight-height 38", "cannot be made: the tube sight is in the way of the top tray")]
    [InlineData("feed-side, barrel 280, receiver 220", "cannot be made: the left forearm, at rest, is in the way of the side magazine")]
    public void ALineThatCannotBeUnderstoodIsRefusedAndSaysWhy(string line, string why) =>
        Assert.Contains(why, Assert.Throws<FormatException>(() => CarbineLine.Read(line)).Message, StringComparison.Ordinal);

    [Fact]
    public void ARandomMixMayHaveAnyPartAndAnyFinish()
    {
        // The highest and the lowest that may be drawn, and each place in turn.
        Assert.Equal(CarbineLibrary.Finishes[^1], CarbineMix.Random(n => n - 1, CarbineTarget.Frame, Middle).Finish);
        Assert.Equal(CarbineLibrary.Standard.Keys, CarbineMix.Random(_ => 0, CarbineTarget.Frame, Middle).Parts.Keys);
        // Among all the weapons: a part may be refused on one of them.
        var mixes = CarbineLibrary.Frames.SelectMany(frame =>
        {
            // Knuth's step, so that no two slots go in time with each other.
            var state = 20261223u;
            return Enumerable.Range(0, 200).Select(_ => CarbineMix.Random(n => (int)((ulong)(state = state * 1664525 + 1013904223) * (ulong)n >> 32), frame, Middle));
        }).ToArray();
        Assert.All(CarbineLibrary.All.Where(p => !p.IsRetired), p => Assert.Contains(mixes, m => m.Parts.All.Contains(p)));
        Assert.All(CarbineLibrary.Finishes, f => Assert.Contains(mixes, m => m.Finish == f));
        // And whatever it is, it can be made, and is held in some way.
        Assert.All(mixes, m => Assert.Null(m.WhyNot(Middle)));
        Assert.Throws<ArgumentNullException>(() => CarbineMix.Random(null!, CarbineTarget.Frame, Middle));
    }
}
