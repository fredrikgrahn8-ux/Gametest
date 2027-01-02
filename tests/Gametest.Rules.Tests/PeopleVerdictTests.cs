using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>What is said after twelve people have been measured: the limits, and which answer goes before which.</summary>
public class PeopleVerdictTests
{
    private const int Alone = 0, Today = 1, Fifteen = 2, Eighteen = 3, NewWay = 4, Coarse = 5, Dusk = 6, TodayAgain = 7;

    [Theory]
    [InlineData(28.0, 33.3, PeopleAnswer.Yes)]
    [InlineData(28.1, 33.3, PeopleAnswer.Between)]
    [InlineData(28.04, 33.34, PeopleAnswer.Yes)] // shown as 28.0 and 33.3
    [InlineData(28.06, 33.3, PeopleAnswer.Between)]
    [InlineData(28.0, 33.36, PeopleAnswer.Between)]
    [InlineData(28.0, 33.4, PeopleAnswer.Between)]
    public void EighteenThousandIsBorneWhenTheNewClothesWayIs(double average, double nineteen, PeopleAnswer expected)
    {
        var (answer, words) = PeopleVerdict.Of(Rows((NewWay, average, nineteen)));

        Assert.Equal(expected, answer);
        Assert.StartsWith(expected == PeopleAnswer.Yes ? "YES, 18 000\n" : "BETWEEN, 15 000\n", words, StringComparison.Ordinal);
    }

    // The new way costs 4.0 ms on the average and 5.0 on nineteen of twenty.
    [Theory]
    [InlineData(24.0, 28.3, PeopleAnswer.Between)]
    [InlineData(24.1, 28.3, PeopleAnswer.No)]
    [InlineData(24.0, 28.4, PeopleAnswer.No)]
    public void FifteenThousandIsBorneWithWhatTheNewWayCosts(double average, double nineteen, PeopleAnswer expected)
    {
        var (answer, words) = PeopleVerdict.Of(Rows((Fifteen, average, nineteen), (Eighteen, 27, 31), (NewWay, 31, 36)));

        Assert.Equal(expected, answer);
        Assert.StartsWith(expected == PeopleAnswer.No ? "NO\n" : "BETWEEN, 15 000\n", words, StringComparison.Ordinal);
    }

    [Fact]
    public void WhatIsJustAtTheLimitIsNotOverItForTheComputersRounding() =>
        // 22.0 and 32.2 less 26.2 is 28.0, but a little more in the computer's numbers.
        Assert.Equal(PeopleAnswer.Between, PeopleVerdict.Of(Rows((Fifteen, 22.0, 24), (Eighteen, 26.2, 30), (NewWay, 32.2, 36))).Answer);

    [Fact]
    public void TheNewWayNeverCountsAsAGain() =>
        Assert.Equal(PeopleAnswer.No, PeopleVerdict.Of(Rows((Fifteen, 28.2, 32), (Eighteen, 30, 33), (NewWay, 29, 33))).Answer);

    [Theory]
    [InlineData(28.0, 33.3, PeopleAnswer.No)]
    [InlineData(28.1, 33.3, PeopleAnswer.NotTwelve)]
    [InlineData(28.0, 33.4, PeopleAnswer.NotTwelve)]
    public void WhenTodaysPeopleAreNotBorneItIsNotTheClothes(double average, double nineteen, PeopleAnswer expected)
    {
        var (answer, words) = PeopleVerdict.Of(Rows((Today, average, nineteen), (TodayAgain, average, nineteen), (Coarse, average, nineteen), (Fifteen, 31, 36), (Eighteen, 34, 40), (NewWay, 36, 42)));

        Assert.Equal(expected, answer);
        Assert.StartsWith(expected == PeopleAnswer.No ? "NO\n" : "NO, AND NOT TWELVE\n", words, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(20.1, 21.6, PeopleAnswer.Yes)]
    [InlineData(20.1, 21.7, PeopleAnswer.Again)]
    [InlineData(20, 21.54, PeopleAnswer.Yes)]
    [InlineData(20, 21.56, PeopleAnswer.Again)]
    [InlineData(21.6, 20.1, PeopleAnswer.Yes)]
    [InlineData(21.7, 20.1, PeopleAnswer.Again)]
    public void WhenTheFirstAndTheLastAreNotAlikeItIsRunAgain(double first, double last, PeopleAnswer expected)
    {
        var (answer, words) = PeopleVerdict.Of(Rows((Today, first, 25), (Coarse, first, 25), (TodayAgain, last, 25)));

        Assert.Equal(expected, answer);
        Assert.Equal(expected == PeopleAnswer.Again, words.StartsWith("RUN IT AGAIN\n", StringComparison.Ordinal));
    }

    [Theory]
    // The twelve cost 20 ms: a tenth of it is 2.
    [InlineData(5, 25, 27.0, PeopleAnswer.Yes)]
    [InlineData(5, 25, 27.2, PeopleAnswer.NotFair)]
    [InlineData(5, 25, 27.04, PeopleAnswer.Yes)]
    [InlineData(5, 25, 27.06, PeopleAnswer.NotFair)]
    [InlineData(5, 25, 23.0, PeopleAnswer.Yes)]
    [InlineData(5, 25, 22.8, PeopleAnswer.NotFair)]
    // They cost 4 ms: then it is 1 ms that counts.
    [InlineData(5, 9, 10.0, PeopleAnswer.Yes)]
    [InlineData(5, 9, 10.1, PeopleAnswer.NotFair)]
    public void WhenTheStandInCostsAnotherThanTheRealItIsNotFair(double alone, double today, double coarse, PeopleAnswer expected)
    {
        var (answer, words) = PeopleVerdict.Of(Rows((Alone, alone, 12), (Today, today, 29), (TodayAgain, today, 29), (Coarse, coarse, 30), (Fifteen, 26, 30), (Eighteen, 27, 31), (NewWay, 27.5, 32)));

        Assert.Equal(expected, answer);
        Assert.Equal(expected == PeopleAnswer.NotFair, words.StartsWith("NOT FAIR\n", StringComparison.Ordinal));
    }

    [Theory]
    // Five passes: from 15 000 to 18 000 there should be 180 000 more.
    [InlineData(180_000, PeopleAnswer.Yes)]
    [InlineData(183_000, PeopleAnswer.Yes)]
    [InlineData(184_000, PeopleAnswer.NotFair)]
    [InlineData(176_000, PeopleAnswer.NotFair)]
    [InlineData(0, PeopleAnswer.NotFair)]
    public void WhenTheEngineDoesNotDrawAsManyMoreItIsNotFair(long more, PeopleAnswer expected)
    {
        var rows = Rows();
        rows[Eighteen] = rows[Eighteen] with { Triangles = rows[Fifteen].Triangles + more };

        Assert.Equal(expected, PeopleVerdict.Of(rows).Answer);
    }

    [Fact]
    public void WhenNoMoreAreDrawnAtAllItIsNotFair() =>
        Assert.Equal(PeopleAnswer.NotFair, PeopleVerdict.Of([.. Rows().Select(r => r with { Triangles = 2_000_000 })]).Answer);

    [Theory]
    [InlineData(20, 22, 24)] // would be yes
    [InlineData(20, 22, 29)] // between
    [InlineData(20, 29, 32)] // no
    [InlineData(30, 32, 35)] // not twelve
    public void NotFairAndAgainGoBeforeEveryOtherAnswer(double today, double fifteen, double eighteen)
    {
        (int, double, double)[] rows = [(Today, today, today + 2), (Coarse, today, today + 2), (TodayAgain, today, today + 2), (Fifteen, fifteen, fifteen + 2), (Eighteen, eighteen, eighteen + 2), (NewWay, eighteen, eighteen + 2)];

        Assert.DoesNotContain(PeopleVerdict.Of(Rows(rows)).Answer, (PeopleAnswer[])[PeopleAnswer.NotFair, PeopleAnswer.Again]);
        Assert.Equal(PeopleAnswer.NotFair, PeopleVerdict.Of(Rows([.. rows, (Coarse, today + 5, today + 7)])).Answer);
        Assert.Equal(PeopleAnswer.Again, PeopleVerdict.Of(Rows([.. rows, (TodayAgain, today + 5, today + 7)])).Answer);
        // When the computer was not calm, nothing is known of the stand-in either.
        Assert.Equal(PeopleAnswer.Again, PeopleVerdict.Of(Rows([.. rows, (TodayAgain, today + 5, today + 7), (Coarse, today + 5, today + 7)])).Answer);
    }

    [Fact]
    public void WhenFewerTrianglesAreNotBorneButMoreAreItIsRunAgain() =>
        Assert.Equal(PeopleAnswer.Again, PeopleVerdict.Of(Rows((Today, 28.1, 32), (Coarse, 28.1, 32), (TodayAgain, 28.1, 32), (Fifteen, 28, 32), (Eighteen, 27.5, 32), (NewWay, 28, 32))).Answer);

    [Theory]
    [InlineData(Fifteen, 25, PeopleAnswer.Yes)]
    [InlineData(Fifteen, 24.9, PeopleAnswer.Again)]
    [InlineData(Eighteen, 25, PeopleAnswer.Yes)]
    [InlineData(Eighteen, 24.9, PeopleAnswer.Again)]
    [InlineData(NewWay, 25, PeopleAnswer.Yes)]
    [InlineData(NewWay, 24.9, PeopleAnswer.Again)]
    public void WhenMoreToDrawTookLessTimeItIsRunAgain(int row, double average, PeopleAnswer expected)
    {
        // All at 26.5 but the one, and those after it as fast as it: 1.5 ms less is borne, and no more.
        var rows = new[] { Today, Coarse, TodayAgain, Fifteen, Eighteen, NewWay }.Select(r => (r, r is >= Fifteen and <= NewWay && r >= row ? average : 26.5, 30.0)).ToArray();

        var (answer, words) = PeopleVerdict.Of(Rows(rows));

        Assert.Equal(expected, answer);
        Assert.Equal(expected == PeopleAnswer.Again, words.StartsWith("RUN IT AGAIN\n", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(21.5, PeopleAnswer.Yes)]
    [InlineData(21.6, PeopleAnswer.Again)]
    public void WhenTheTwelveTookLessTimeThanYouAloneItIsRunAgain(double alone, PeopleAnswer expected)
    {
        // As when the window is covered from the second row to the last: they are alike, and nothing of them was drawn.
        var (answer, words) = PeopleVerdict.Of(Rows((Alone, alone, 25)));

        Assert.Equal(expected, answer);
        Assert.Equal(expected == PeopleAnswer.Again, words.Contains($"than \"{PeopleVerdict.Alone}\"", StringComparison.Ordinal));
    }

    [Fact]
    public void WhoeverIsToldToRunItAgainIsToldWhatToDoIfItSaysTheSame()
    {
        (string Why, PeopleRow[] Rows)[] again =
        [
            ("not alike", Rows((TodayAgain, 30, 32))), ("faster", Rows((NewWay, 15, 20))),
            ("both cannot be", Rows((Today, 28.1, 32), (Coarse, 28.1, 32), (TodayAgain, 28.1, 32), (Fifteen, 28, 32), (Eighteen, 27.5, 32), (NewWay, 28, 32))),
        ];
        Assert.All(again, a =>
        {
            var (answer, words) = PeopleVerdict.Of(a.Rows);
            Assert.Equal(PeopleAnswer.Again, answer);
            Assert.EndsWith("If it says the same again, send the whole table.", words, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void ACoveredWindowGivesNoYes()
    {
        // Little was drawn in the row that is judged, and so it was fast.
        var rows = Rows((Eighteen, 34, 40), (NewWay, 5, 6));
        rows[NewWay] = rows[NewWay] with { Triangles = 0 };

        Assert.Equal(PeopleAnswer.Again, PeopleVerdict.Of(rows).Answer);
    }

    [Fact]
    public void WhenOnlyEighteenThousandWasDisturbedFifteenIsNotBorneForIt() =>
        // What the new way costs cannot be told when the row it is taken from was slow by chance.
        Assert.Equal(PeopleAnswer.Again, PeopleVerdict.Of(Rows((Fifteen, 27, 32), (Eighteen, 36, 42), (NewWay, 31, 36))).Answer);

    [Theory]
    [InlineData(3_141_000, PeopleAnswer.Yes)]
    [InlineData(3_142_000, PeopleAnswer.NotFair)]
    [InlineData(3_019_000, PeopleAnswer.Yes)]
    [InlineData(3_018_000, PeopleAnswer.NotFair)]
    [InlineData(0, PeopleAnswer.NotFair)]
    public void WhenTheNewWayIsNotDrawnWithAsManyTrianglesItIsNotFair(long triangles, PeopleAnswer expected)
    {
        // 18 000 each is 3 080 000 for the whole picture.
        var rows = Rows();
        rows[NewWay] = rows[NewWay] with { Triangles = triangles };

        Assert.Equal(expected, PeopleVerdict.Of(rows).Answer);
    }

    [Fact]
    public void WhatIsReckonedIsNotToldAsMeasured()
    {
        Assert.Contains("At 15 000, reckoned from three rows: one picture would take 23.0 ms", PeopleVerdict.Of(Rows((NewWay, 24, 34))).Words, StringComparison.Ordinal);
        Assert.Contains("At 15 000, reckoned from three rows: one picture would take 30.0 ms", PeopleVerdict.Of(Rows((Fifteen, 28, 30), (Eighteen, 29, 31), (NewWay, 31, 34))).Words, StringComparison.Ordinal);
    }

    [Fact]
    public void WhenOneAloneIsTooSlowTheTwelveAreNotBlamed()
    {
        (int, double, double)[] slow = [(Today, 32, 36), (Coarse, 32, 36), (TodayAgain, 32, 36), (Fifteen, 33, 37), (Eighteen, 34, 38), (NewWay, 35, 39)];

        Assert.DoesNotContain("you alone", PeopleVerdict.Of(Rows(slow)).Words, StringComparison.Ordinal);
        var (answer, words) = PeopleVerdict.Of(Rows([.. slow, (Alone, 29, 33)]));
        Assert.Equal(PeopleAnswer.NotTwelve, answer);
        Assert.Contains("Even you alone", words, StringComparison.Ordinal);
    }

    [Fact]
    public void TheDuskIsToldAndNotJudged() => Assert.Equal(PeopleAnswer.Yes, PeopleVerdict.Of(Rows((Dusk, 60, 80))).Answer);

    [Fact]
    public void TheRowsAreKnownByWhatTheyAreAndNotByTheirPlace()
    {
        var rows = Rows((NewWay, 29, 33));

        Assert.Equal(PeopleVerdict.Of(rows), PeopleVerdict.Of([.. rows.Reverse()]));
    }

    [Fact]
    public void ARowTooFewOrTooManyGivesNoAnswer()
    {
        var rows = Rows();

        Assert.Throws<ArgumentException>(() => PeopleVerdict.Of(rows[1..]));
        Assert.Throws<ArgumentException>(() => PeopleVerdict.Of([.. rows, rows[2]]));
        Assert.Throws<ArgumentException>(() => PeopleVerdict.Of([rows[1], .. rows[1..]]));
        Assert.Throws<ArgumentException>(() => PeopleVerdict.Of([rows[0] with { What = "something else" }, .. rows[1..]]));
        // A row that was never measured is no fast one.
        Assert.Throws<ArgumentException>(() => PeopleVerdict.Of(Rows((NewWay, 0, 0))));
        Assert.Throws<ArgumentException>(() => PeopleVerdict.Of(Rows((TodayAgain, double.NaN, 25))));
    }

    [Fact]
    public void TheWordsTellTheNumbersBesideTheirLimits()
    {
        var words = PeopleVerdict.Of(Rows((NewWay, 24.06, 30.44))).Words;

        Assert.Contains("24.1 ms", words, StringComparison.Ordinal);
        Assert.Contains("30.4 ms", words, StringComparison.Ordinal);
        Assert.Contains("28.0 ms", words, StringComparison.Ordinal);
        Assert.Contains("33.3 ms", words, StringComparison.Ordinal);
    }

    [Theory]
    // Held to 60, 30 or 20 pictures a second: you alone take as long as the twelve, however much there is to draw.
    [InlineData(16.7, 16.7)]
    [InlineData(16.4, 16.9)]
    [InlineData(33.3, 33.3)]
    [InlineData(33.6, 33.3)]
    [InlineData(50.0, 50.0)]
    // To another number, which nobody has: it would be a no, and twelve people cannot cost nothing.
    [InlineData(40.0, 40.1)]
    // You alone at one step and the twelve at the next, as when each picture waits for the screen; and you alone between two steps.
    [InlineData(16.7, 33.3)]
    [InlineData(22.0, 33.3)]
    public void WhenTheComputerHoldsThePicturesBackItIsRunAgain(double alone, double twelve)
    {
        // The card was done long before: it had 9 ms to do.
        var rows = Held(alone, twelve, 9);

        var (answer, words) = PeopleVerdict.Of(rows);

        Assert.Equal(PeopleAnswer.Again, answer);
        Assert.StartsWith("RUN IT AGAIN\nThe computer seems to hold the pictures back", words, StringComparison.Ordinal);
        Assert.Contains("power saving", words, StringComparison.Ordinal);
        Assert.Contains("limit", words, StringComparison.Ordinal);
        Assert.Contains("If it is a laptop, plug in the charger", words, StringComparison.Ordinal);
    }

    [Theory]
    // The twelve are slowed to the limit, and more triangles slow it further.
    [InlineData(33.3, 33.3, 36.0)]
    [InlineData(33.3, 38.0, 45.0)]
    public void WhenOnlyTheLighterRowsAreHeldBackItIsNoNo(double today, double fifteen, double eighteen)
    {
        var rows = Held(33.3, today, 9);
        foreach (var (row, average) in new[] { (Fifteen, fifteen), (Eighteen, eighteen), (NewWay, eighteen) })
        {
            rows[row] = rows[row] with { AverageMs = average, NineteenOfTwentyMs = average + 1, CardMs = average - 1 };
        }

        Assert.Equal(PeopleAnswer.Again, PeopleVerdict.Of(rows).Answer);
    }

    [Theory]
    // Each picture waits for the screen: you alone made the first step, today's twelve the second and more triangles the third.
    [InlineData(9, PeopleAnswer.Again)]
    // The same numbers, and the card works the whole time: then they are its own.
    [InlineData(32, PeopleAnswer.NotTwelve)]
    public void WhenTheRowsSitOnOneStepEachItIsTheWorkThatTellsWhetherTheyAreHeld(double card, PeopleAnswer expected)
    {
        var rows = Held(14, 33.3, card);
        foreach (var row in new[] { Eighteen, NewWay })
        {
            rows[row] = rows[row] with { AverageMs = 50, NineteenOfTwentyMs = 50.2 };
        }

        Assert.Equal(expected, PeopleVerdict.Of(rows).Answer);
    }

    [Theory]
    [InlineData(8, 16.7, PeopleAnswer.Yes)]
    [InlineData(22, 33.3, PeopleAnswer.NotTwelve)]
    [InlineData(33.3, 50.0, PeopleAnswer.NotTwelve)]
    [InlineData(16.7, 33.3, PeopleAnswer.NotTwelve)]
    public void AComputerThatIsBusyAllTheTimeAndLiesNearSuchANumberIsNotAskedToRunItForEver(double alone, double twelve, PeopleAnswer expected)
    {
        // All of the twelve's rows at the very number, but the card works for the whole of the picture, and you alone cost less.
        Assert.Equal(expected, PeopleVerdict.Of(Held(alone, twelve, twelve - 1)).Answer);
        // Or it is the processor that does.
        Assert.Equal(expected, PeopleVerdict.Of([.. Held(alone, twelve, 9).Select(r => r with { ProcessorMs = r.AverageMs - 1 })]).Answer);
    }

    [Theory]
    [InlineData(4.0, 4.2)]
    [InlineData(20.0, 20.3)]
    public void AComputerThatHardlyFeelsTwelvePeopleIsNotHeldBack(double alone, double twelve) =>
        Assert.Equal(PeopleAnswer.Yes, PeopleVerdict.Of(Held(alone, twelve, 3)).Answer);

    [Fact]
    public void WhatIsWrongWithTheFormsIsNeverAYesOrANo()
    {
        var (answer, words) = PeopleVerdict.NotMade(["a form is not of the same kind as its file's", "player 3 has not one jacket"]);

        Assert.Equal(PeopleAnswer.Again, answer);
        Assert.StartsWith("RUN IT AGAIN\n", words, StringComparison.Ordinal);
        Assert.Contains("a form is not of the same kind as its file's", words, StringComparison.Ordinal);
        Assert.Contains("player 3 has not one jacket", words, StringComparison.Ordinal);
        Assert.EndsWith("If it says the same again, send the whole table.", words, StringComparison.Ordinal);
    }

    [Fact]
    public void WhoeverIsToPressAgainIsToldWhereTheButtonIs()
    {
        PeopleRow[][] runs = [Rows((TodayAgain, 30, 32)), Rows((NewWay, 15, 20)), Held(33.3, 33.3, 9), Rows((Coarse, 27, 30)), [.. Rows().Select(r => r with { Triangles = 2_000_000 })]];
        Assert.All(runs.Select(r => PeopleVerdict.Of(r).Words).Append(PeopleVerdict.NotMade(["x"]).Words), words =>
        {
            Assert.Contains("go back with Esc and press \"Measure: twelve people\" in the start menu", words, StringComparison.Ordinal);
            Assert.DoesNotContain("the button", words, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void AYesAndABetweenHoldForTheLookThatWasMeasured()
    {
        Assert.Contains("in the look Middle", PeopleVerdict.Of(Rows()).Words, StringComparison.Ordinal);
        Assert.Contains("in the look Middle", PeopleVerdict.Of(Rows((NewWay, 29, 33))).Words, StringComparison.Ordinal);
    }

    private static PeopleRow[] Held(double alone, double twelve, double card) =>
        [.. Rows([.. Enumerable.Range(0, 8).Select(r => (r, r == Alone ? alone : twelve, (r == Alone ? alone : twelve) + 0.2))]).Select(r => r with { CardMs = card })];

    /// <summary>A run on a computer that bears it all, with other times where they are given; the last given counts.</summary>
    private static PeopleRow[] Rows(params (int Row, double Average, double Nineteen)[] others)
    {
        // Seen and in shadow five times, beside two million of the land.
        long Drawn(int each) => 2_000_000 + (5L * 12 * each);
        (double Average, double Nineteen, long Triangles)[] run =
        [
            (8, 10, 2_060_000), (20, 23, Drawn(12_250)), (21, 24, Drawn(15_000)), (22, 25, Drawn(18_000)),
            (24, 28, Drawn(18_000)), (20, 23, Drawn(12_250)), (26, 30, Drawn(18_000)), (20, 23, Drawn(12_250)),
        ];
        foreach (var (row, average, nineteen) in others)
        {
            run[row] = (average, nineteen, run[row].Triangles);
        }

        return [.. run.Select((r, i) => new PeopleRow(PeopleVerdict.Rows[i], r.Average, r.Nineteen, r.Average - 1, 5, r.Triangles))];
    }
}
