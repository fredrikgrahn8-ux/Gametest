using System.Globalization;

namespace Gametest.Rules.Bodies;

/// <summary>One row of the measure of twelve people near by.</summary>
/// <param name="What">Which row it is: one of <see cref="PeopleVerdict.Rows"/>, and what is read in the table.</param>
/// <param name="AverageMs">From one picture to the next, vsync off.</param>
/// <param name="NineteenOfTwentyMs">Nineteen of twenty pictures took at most this.</param>
/// <param name="CardMs">What the graphics card took of it. Told, not judged.</param>
/// <param name="ProcessorMs">What the processor's drawing took of it. Told, not judged.</param>
/// <param name="Triangles">All that the engine drew for one picture, in shadow passes too.</param>
public sealed record PeopleRow(string What, double AverageMs, double NineteenOfTwentyMs, double CardMs, double ProcessorMs, long Triangles);

/// <summary>What the measure of twelve people says.</summary>
public enum PeopleAnswer
{
    /// <summary>18 000 triangles a person are borne.</summary>
    Yes,

    /// <summary>15 000 are, and 18 000 are not.</summary>
    Between,

    /// <summary>Only today's are.</summary>
    No,

    /// <summary>Not even today's are, so it is not for the clothes to answer.</summary>
    NotTwelve,

    /// <summary>The computer was not calm: nothing is known.</summary>
    Again,

    /// <summary>The stand-ins do not cost what real forms do: nothing is known.</summary>
    NotFair,
}

/// <summary>The limits of the measure of twelve people near by, and the words it ends in, for somebody who has only pressed a button: the answer first. A time is judged as it is shown, with one decimal, so that nobody reads 28.0 beside a limit of 28.0 and is told no.</summary>
public static class PeopleVerdict
{
    /// <summary>Of the 33.3 ms that a picture may take at 30 a second, what a whole evening adds is left.</summary>
    public const double MostAverageMs = 28;

    /// <summary>30 pictures a second.</summary>
    public const double MostNineteenOfTwentyMs = 33.3;

    /// <summary>How much the same row may differ, first and last, on a calm computer, and how much faster than the row before it one with more to draw may be.</summary>
    public const double MostDriftMs = 1.5;

    /// <summary>How much the stand-ins' cost may differ from the real forms', the larger of the two.</summary>
    public const double MostUnlike = 0.10;
    public const double MostUnlikeMs = 1;

    /// <summary>How much the rise in triangles drawn may differ from what it should be, and those of the two rows with 18 000 from each other.</summary>
    public const double MostMiscounted = 0.02;

    /// <summary>Within so much of a number two times are the same one.</summary>
    public const double MostAsideMs = 0.3;

    /// <summary>A computer that works for less than this much of a picture's time waits for something else than its work.</summary>
    public const double LeastBusy = 0.9;

    /// <summary>How the measure is begun again, from the screen that the answer is read on.</summary>
    public const string PressAgain = "go back with Esc and press \"Measure: twelve people\" in the start menu again";

    private const string CloseAndPress = "Close other programs, " + PressAgain + ". If it says the same again, send the whole table.";
    private const string NoAnswer = "So this test gives no answer. " + CloseAndPress;

    // 60, 30 and 20 pictures a second, which is what computers and screens hold them to.
    private static readonly double[] steps = [1000 / 60.0, 2000 / 60.0, 3000 / 60.0];

    // What is added to each of the twelve from the second row to the third, and from the third to the fourth.
    private const double FirstRise = 15_000 - 12_250;
    private const double SecondRise = 18_000 - 15_000;

    public const string Alone = "You alone";
    public const string Today = "Twelve people, 12 250 triangles each, as today";
    public const string Fifteen = "Twelve people, 15 000 triangles each";
    public const string Eighteen = "Twelve people, 18 000 triangles each";
    public const string NewWay = "Twelve people, 18 000 triangles each, clothes made the new way";
    public const string Coarse = "Twelve people, 12 250 triangles each, made from coarser clothes";
    public const string Dusk = "Twelve people, 18 000 triangles each, the new way, by lamplight";
    public const string TodayAgain = "Twelve people, 12 250 triangles each, as today, once more";

    /// <summary>What each row is called, in the order they are measured in.</summary>
    public static IReadOnlyList<string> Rows { get; } = [Alone, Today, Fifteen, Eighteen, NewWay, Coarse, Dusk, TodayAgain];

    /// <summary>The answer, and the words for it: the first line is the answer itself, and the lines after it say why.</summary>
    /// <param name="rows">All of <see cref="Rows"/>, each once. They are told apart by what they are called, never by where they stand.</param>
    public static (PeopleAnswer Answer, string Words) Of(IReadOnlyList<PeopleRow> rows)
    {
        if (!rows.Select(r => r.What).Order(StringComparer.Ordinal).SequenceEqual(Rows.Order(StringComparer.Ordinal)))
        {
            throw new ArgumentException($"each row is measured once, but these were given: {string.Join("; ", rows.Select(r => r.What))}", nameof(rows));
        }

        if (rows.FirstOrDefault(r => !Measured(r.AverageMs) || !Measured(r.NineteenOfTwentyMs)) is { } empty)
        {
            throw new ArgumentException($"nothing was measured: {empty}", nameof(rows));
        }

        PeopleRow Row(string what) => rows.Single(r => r.What == what);
        var (today, fifteen, eighteen, newWay, coarse) = (Row(Today), Row(Fifteen), Row(Eighteen), Row(NewWay), Row(Coarse));

        var drift = Math.Abs(Row(TodayAgain).AverageMs - today.AverageMs);
        if (Shown(drift) > MostDriftMs)
        {
            return (PeopleAnswer.Again, $"RUN IT AGAIN\nThe same twelve people were measured first and last, and the two differ by {Ms(drift)}. The most is {Ms(MostDriftMs)}.\n{CloseAndPress}");
        }

        // More to draw is never that much faster: either the row was not drawn, as when its window is covered, or the one before it was disturbed.
        foreach (var (less, more) in new[] { (Row(Alone), today), (today, fifteen), (fifteen, eighteen), (eighteen, newWay) })
        {
            var faster = less.AverageMs - more.AverageMs;
            if (Shown(faster) > MostDriftMs)
            {
                return (PeopleAnswer.Again, $"RUN IT AGAIN\n\"{more.What}\" was {Ms(faster)} faster than \"{less.What}\", which has less to draw. The most is {Ms(MostDriftMs)}.\nLeave this window in front for the whole test. {CloseAndPress}");
            }
        }

        if (IsHeldBack(Row(Alone), today, [today, fifteen, eighteen, newWay]))
        {
            return (PeopleAnswer.Again, $"RUN IT AGAIN\nThe computer seems to hold the pictures back: with the twelve a new picture came only every {Ms(today.AverageMs)}, and it was not for the work with them.\nTurn power saving off, and any limit of the pictures a second in the graphics card's settings (\"max frame rate\", \"vertical sync\"). If it is a laptop, plug in the charger.\n{CloseAndPress}");
        }

        var mostUnlike = Math.Max(MostUnlikeMs, (today.AverageMs - Row(Alone).AverageMs) * MostUnlike);
        var unlike = Math.Abs(coarse.AverageMs - today.AverageMs);
        if (Shown(unlike) > Shown(mostUnlike))
        {
            return (PeopleAnswer.NotFair, $"NOT FAIR\nThe test's own clothes do not cost what real ones do: they differ by {Ms(unlike)} at the same number of triangles. The most is {Ms(mostUnlike)}.\n{NoAnswer}");
        }

        // How many times each is drawn, for the picture and for the shadows, is the same in all rows, so the two rises are to each other as the triangles added.
        var (first, second) = (fifteen.Triangles - today.Triangles, eighteen.Triangles - fifteen.Triangles);
        var expected = first * SecondRise / FirstRise;
        if (first <= 0 || Math.Abs(second - expected) > expected * MostMiscounted)
        {
            return (PeopleAnswer.NotFair, string.Create(CultureInfo.InvariantCulture, $"NOT FAIR\nThe triangles drawn did not rise as they should: by {first} and then by {second}.\n{NoAnswer}"));
        }

        if (Math.Abs(newWay.Triangles - eighteen.Triangles) > eighteen.Triangles * MostMiscounted)
        {
            return (PeopleAnswer.NotFair, string.Create(CultureInfo.InvariantCulture, $"NOT FAIR\nThe two rows with 18 000 triangles for each person were not drawn alike: {eighteen.Triangles} triangles and {newWay.Triangles}.\n{NoAnswer}"));
        }

        // What the new way costs; that it was measured as less than nothing is chance, and is not counted as a gain.
        var fifteenNewWay = fifteen with
        {
            AverageMs = fifteen.AverageMs + Math.Max(0, newWay.AverageMs - eighteen.AverageMs),
            NineteenOfTwentyMs = fifteen.NineteenOfTwentyMs + Math.Max(0, newWay.NineteenOfTwentyMs - eighteen.NineteenOfTwentyMs),
        };
        var (bearsEighteen, bearsFifteen) = (Passes(newWay), Passes(fifteenNewWay));
        if (!Passes(today))
        {
            return bearsEighteen || bearsFifteen
                ? (PeopleAnswer.Again, "RUN IT AGAIN\nToday's people were too slow, but people with more triangles were not. Both cannot be true.\n" + CloseAndPress)
                : Passes(Row(Alone))
                    ? (PeopleAnswer.NotTwelve, $"NO, AND NOT TWELVE\nTwelve people near by are too much already as they are today, so it is not the new clothes' fault.\n{Told(today)}")
                    : (PeopleAnswer.NotTwelve, $"NO, AND NOT TWELVE\nEven you alone are too slow here, so it is neither the twelve people's fault nor the new clothes'.\nYou alone: {Told(Row(Alone))}");
        }

        if (bearsEighteen)
        {
            return (PeopleAnswer.Yes, $"YES, 18 000\nYour computer can show twelve people near by with 18 000 triangles each, in clothes made the new way. That is in the look Middle, which was measured, and not in a richer one.\n{Told(newWay)}");
        }

        return bearsFifteen
            ? (PeopleAnswer.Between, $"BETWEEN, 15 000\n18 000 triangles for each person is too much, but 15 000 is not. That is in the look Middle, which was measured, and not in a richer one.\nAt 18 000: {Told(newWay)}\nAt 15 000, reckoned from three rows: {Told(fifteenNewWay, "one picture would take", "would take")}")
            : (PeopleAnswer.No, $"NO\nYour computer can show twelve people near by as they are today, but not with more triangles.\nAt 15 000, reckoned from three rows: {Told(fifteenNewWay, "one picture would take", "would take")}");
    }

    /// <summary>The answer when the people's forms did not become what they were to be: nothing may be read out of them.</summary>
    /// <param name="faults">What is wrong with them.</param>
    public static (PeopleAnswer Answer, string Words) NotMade(IReadOnlyList<string> faults) =>
        (PeopleAnswer.Again, $"RUN IT AGAIN\nThe test's own people were not made as they should be, so they were not measured. It is the test's fault and not your computer's.\nWhat is wrong: {string.Join("; ", faults.Distinct())}.\n{CloseAndPress}");

    /// <summary>
    /// Whether something else than the work decides how often a picture comes: a power saver, a limit, or the screen. Then twelve people cost nothing, at one of the steps or where it would be a no; or each sits on one of the steps although neither card nor
    /// processor is busy. A computer that lies near a step by itself is busy the whole time, and one person costs it less than twelve. How much the pictures differ is not asked: one that is held can miss now and then, and a calm one hardly differs.
    /// </summary>
    private static bool IsHeldBack(PeopleRow alone, PeopleRow today, IReadOnlyList<PeopleRow> judged)
    {
        var costsNothing = IsSame(alone.AverageMs, today.AverageMs);
        return (costsNothing && (Step(today) is not null || !Passes(today)))
            || (judged.All(r => Step(r) is not null) && Math.Max(today.CardMs, today.ProcessorMs) < today.AverageMs * LeastBusy);
    }

    private static double? Step(PeopleRow row) => steps.Where(s => IsSame(row.AverageMs, s)).Cast<double?>().FirstOrDefault();

    private static bool IsSame(double ms, double other) => Shown(Math.Abs(ms - other)) <= MostAsideMs;

    private static bool Measured(double ms) => double.IsFinite(ms) && ms > 0;

    private static bool Passes(PeopleRow row) => Shown(row.AverageMs) <= MostAverageMs && Shown(row.NineteenOfTwentyMs) <= MostNineteenOfTwentyMs;

    private static string Told(PeopleRow row, string one = "One picture took", string nineteen = "took") =>
        $"{one} {Ms(row.AverageMs)} on average (the most is {Ms(MostAverageMs)}), and nineteen of twenty {nineteen} at most {Ms(row.NineteenOfTwentyMs)} (the most is {Ms(MostNineteenOfTwentyMs)}).";

    /// <summary>A time as it is shown, and as it is judged.</summary>
    public static string Ms(double ms) => Decimal(ms) + " ms";

    // Read back from the same text, so that what is judged and what is read are never rounded differently.
    private static double Shown(double ms) => double.Parse(Decimal(ms), CultureInfo.InvariantCulture);

    private static string Decimal(double ms) => ms.ToString("0.0", CultureInfo.InvariantCulture);
}
